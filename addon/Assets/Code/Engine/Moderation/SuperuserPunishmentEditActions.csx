/// <summary>
/// Punishments already made, on the host: /record shows one by its punishment ID (the one on the ban screen) with its
/// changes; /amend changes its length or reason (kept in its history; the caller needs the kind's own key, their rank
/// limits apply to a new length, and admin.players.amend.own changes only their own); /banip bans a player and the
/// address they joined from; /rollback undoes one staff member's moderation over a period (a preview first, then the
/// same line with "confirm"). Every change is journaled before it applies.
/// </summary>
public static class SuperuserPunishmentEditActions
{
	public static SuperuserCommandResult Show( SuperuserHostState state, string actor, SuperuserArguments arguments )
	{
		var ledger = state.Data.Ledger;
		var record = ledger.Find( arguments.Text( "id" ) );
		if ( record is null ) return SuperuserCommandResult.Refused( "notfound", ledger.LookupProblem( arguments.Text( "id" ) ) );
		var now = SuperuserHostState.Now();
		var lines = new List<string>
		{
			$"{Title( record )} {record.ShortId} on {state.WhoFor( record.Target, actor )} by {Who( state, record.Actor, actor )}, {SuperuserUtc.Text( record.Created )}: {record.Reason}",
			Status( state, actor, record, now ),
		};
		if ( record.Ip != "" ) lines.Add( $"Bans the network address the player joined from too: it keeps out players below immunity {record.IpRank} (its author's rank then), never owners." );
		if ( record.Policy ) lines.Add( $"Made by the warning policy, triggered by {Who( state, record.Actor, actor )}'s warning." );
		if ( record.Template != "" ) lines.Add( $"Template: {record.Template}" );
		if ( record.Points > 0 ) lines.Add( $"Warning points: {record.Points}" );
		foreach ( var edit in record.Edits() ) lines.Add( Change( state, actor, edit ) );
		lines.Add( $"Full ID: {record.Id}" );
		return SuperuserCommandResult.Success( string.Join( "\n", lines ) );
	}

	/// <summary>A punishment's new length (from when it was made) or reason; the old one stays in its history, with Undo.</summary>
	public static SuperuserCommandResult Amend( SuperuserHostState state, string actor, SuperuserArguments arguments )
	{
		var ledger = state.Data.Ledger;
		var record = ledger.Find( arguments.Text( "id" ) );
		if ( record is null ) return SuperuserCommandResult.Refused( "notfound", ledger.LookupProblem( arguments.Text( "id" ) ) );
		var refused = MayAmend( state, actor, record );
		if ( refused is not null ) return refused;
		var length = arguments.Text( "what" ) == "length";
		var field = length ? "length" : "reason";
		var value = arguments.Text( "value" ).Trim();
		if ( length && record.IsRestriction )
		{
			var duration = SuperuserDuration.Parse( value );
			if ( duration is null ) return SuperuserCommandResult.Refused( "invalid", "A length is like 30m, 2h, 7d or perm, counted from when it was made." );
			var limit = state.Data.Punishment.Limits.Check( state.Resolver, actor, SuperuserPunishmentStep.Restrict( record.Kind, duration ) );
			if ( !limit.IsAllowed ) return SuperuserCommandResult.Refused( "denied", limit.Reason );
		}

		var was = length ? LengthText( record ) : record.Reason;
		var now = SuperuserHostState.Now();
		SuperuserModerationEdit edit;
		try
		{
			edit = ledger.DraftAmend( record.Id, Guid.NewGuid().ToString(), actor, length ? SuperuserModerationEdit.ExpiresField : SuperuserModerationEdit.ReasonField, value, now );
		}
		catch ( Exception e )
		{
			return SuperuserCommandResult.Refused( "nochange", e.Message );
		}

		var unsaved = state.Commit( SuperuserJournalChange.Moderation( SuperuserModerationChanges.Amend( record.Id, edit ) ) );
		if ( unsaved is not null ) return unsaved;
		var what = length ? $"length {was} → {LengthText( record )} ({Ends( record )})" : $"reason \"{was}\" → \"{record.Reason}\"";
		return SuperuserCommandResult.Undoable( $"Changed {Title( record ).ToLowerInvariant()} {record.ShortId} on {state.WhoFor( record.Target, actor )}: {what}.",
			$"amend {record.ShortId} {field} {was}" );
	}

	// Own punishments only without admin.players.amend; the kind's own key; never above the caller's rank
	static SuperuserCommandResult MayAmend( SuperuserHostState state, string actor, SuperuserModerationRecord record )
	{
		var any = state.Has( actor, SuperuserPermissions.Amend );
		if ( !any && (record.Actor != actor || record.Policy) )
			return SuperuserCommandResult.Refused( "denied", record.Policy
				? $"{record.ShortId} was made by the warning policy, not by you ({SuperuserPermissions.Amend} changes it)."
				: $"You can only change punishments you made; {record.ShortId} is by {Who( state, record.Actor, actor )} ({SuperuserPermissions.Amend} changes any)." );
		var permission = KindPermission( record.Kind );
		if ( !state.Has( actor, permission ) ) return SuperuserCommandResult.Refused( "denied", $"Changing a {Title( record ).ToLowerInvariant()} needs {permission} too." );
		var decision = state.Resolver.MayAct( actor, any ? SuperuserPermissions.Amend : SuperuserPermissions.AmendOwn, record.Target );
		return decision.IsAllowed ? null : SuperuserCommandResult.Refused( "denied", decision.Reason );
	}

	/// <summary>
	/// Bans a player and the network address they joined from (the one they are connected from when online, else the
	/// last one they joined from): anyone the caller outranks joining from it is kept out too, and such players online
	/// on it are kicked. The reply lists the other accounts seen on that address; when staff would be kept out, the
	/// same /banip again within five minutes confirms it. Needs an address that tells players apart, which only a
	/// dedicated server sees.
	/// </summary>
	public static SuperuserCommandResult BanIp( SuperuserHostState state, SuperuserHost host, string actor, SuperuserArguments arguments )
	{
		if ( !state.Has( actor, SuperuserPermissions.Ban ) ) return SuperuserCommandResult.Refused( "denied", $"An IP ban is a ban: it needs {SuperuserPermissions.Ban} too." );
		var target = arguments.Player( "target" );
		var step = SuperuserPunishmentStep.Restrict( SuperuserModerationKind.Ban, arguments.Duration( "length" ) );
		var limit = state.Data.Punishment.Limits.Check( state.Resolver, actor, step );
		if ( !limit.IsAllowed ) return SuperuserCommandResult.Refused( "denied", limit.Reason );
		var connection = state.FindPlayer( target );
		var identity = state.Data.Identities.Find( target );
		var ip = connection is not null ? SuperuserEvasionHost.IpHash( state, connection ) : LastIp( identity );
		if ( ip == "" )
			return SuperuserCommandResult.Refused( "unsupported", $"No public network address is known for {state.WhoFor( target, actor )}: IP bans work on dedicated servers, for players who joined it. Use /ban." );

		var now = SuperuserHostState.Now();
		var stale = state.Data.UseCurrentSalt( now );
		if ( stale is not null ) return SuperuserCommandResult.Refused( "conflict", stale );
		var rank = state.Resolver.Immunity( actor );
		var sharers = Sharers( state, target, ip );
		var staff = Staff( state, actor, rank, sharers );
		var key = $"{target}|{ip}|{step.Duration.Text()}";
		if ( staff.Count > 0 && !state.Confirmations.Take( actor, key, now ) )
		{
			state.Confirmations.Ask( actor, key, now );
			return SuperuserCommandResult.Refused( "nochange", $"Staff seen on that address would be kept out too: {Names( state, actor, staff )}. "
				+ $"Nothing changed; type the same /banip again within {SuperuserConfirmations.KeptSeconds / 60} minutes to ban anyway." );
		}

		var reason = arguments.Has( "reason" ) && arguments.Text( "reason" ).Trim() != "" ? Fit( arguments.Text( "reason" ).Trim() ) : "No reason given.";
		SuperuserModerationRecord drafted;
		try
		{
			drafted = state.Data.Ledger.DraftRestriction( Guid.NewGuid().ToString(), SuperuserModerationKind.Ban, target, actor, reason, "", step.Duration, now );
			drafted.BanAddress( ip, rank );
		}
		catch ( Exception e )
		{
			return SuperuserCommandResult.Refused( "conflict", e.Message );
		}

		var unsaved = state.Commit( SuperuserJournalChange.Record( drafted ) );
		if ( unsaved is not null ) return unsaved;
		var kicked = KickBanned( state, host );
		var which = connection is not null ? "the address they are connected from" : $"the address they last joined from (last seen {SuperuserUtc.Text( identity.LastSeen )})";
		var lines = new List<string> { $"Banned {state.WhoFor( target, actor )} and {which} {SuperuserHostState.Until( drafted )}: {reason} (ID {drafted.ShortId})." };
		lines.AddRange( SharerLines( state, actor, drafted, sharers ) );
		if ( kicked > 0 ) lines.Add( $"{kicked} player(s) online were kicked." );
		return SuperuserCommandResult.Undoable( string.Join( "\n", lines ), $"unban {target} Undo of /banip" );
	}

	// Other accounts seen joining from the address (any of the last few each kept), up to the identities' cap
	static List<string> Sharers( SuperuserHostState state, string target, string ip )
	{
		var found = new List<string>();
		foreach ( var identity in state.Data.Identities.All() )
			if ( identity.SteamId != target && identity.HasIp( ip ) ) found.Add( identity.SteamId );
		return found;
	}

	// The sharers the ban would keep out who hold a staff rank (above the player rank)
	static List<string> Staff( SuperuserHostState state, string actor, int rank, List<string> sharers )
	{
		var staff = new List<string>();
		foreach ( var id in sharers )
			if ( state.Keeps( actor, rank, id ) && state.Resolver.Immunity( id ) > 0 ) staff.Add( id );
		return staff;
	}

	static List<string> SharerLines( SuperuserHostState state, string actor, SuperuserModerationRecord ban, List<string> sharers )
	{
		var held = new List<string>();
		var free = new List<string>();
		foreach ( var id in sharers )
		{
			if ( state.HoldsBack( ban, id ) ) held.Add( id );
			else free.Add( id );
		}

		var lines = new List<string>();
		if ( held.Count > 0 ) lines.Add( $"Also kept out from that address: {Names( state, actor, held )}." );
		if ( free.Count > 0 ) lines.Add( $"Not kept out (they outrank you, or are you): {Names( state, actor, free )}." );
		return lines;
	}

	// Up to 8 accounts by name or Steam ID, then how many more
	static string Names( SuperuserHostState state, string actor, List<string> ids )
	{
		var shown = new List<string>();
		for ( var i = 0; i < ids.Count && i < 8; i++ ) shown.Add( state.WhoFor( ids[i], actor ) );
		return ids.Count > 8 ? $"{string.Join( ", ", shown )} and {ids.Count - 8} more" : string.Join( ", ", shown );
	}

	/// <summary>Kicks every online player (not the host) a ban now keeps out, with the ban screen's text; how many.</summary>
	public static int KickBanned( SuperuserHostState state, SuperuserHost host )
	{
		var kicked = 0;
		var adapter = host is null ? null : host.Adapter;
		foreach ( var connection in state.Players() )
		{
			var id = SuperuserHostState.PlayerId( connection );
			var ban = connection.IsHost ? null : state.BanFor( adapter, connection, id );
			if ( ban is null ) continue;
			connection.Kick( state.BanText( ban, ban.Target != id ) );
			kicked++;
		}

		return kicked;
	}

	// The newest address the account joined from (re-seen addresses move to the end), or ""
	static string LastIp( SuperuserEvasionIdentity identity )
	{
		if ( identity is null ) return "";
		var ips = identity.Ips();
		return ips.Count == 0 ? "" : ips[ips.Count - 1];
	}

	static string Status( SuperuserHostState state, string actor, SuperuserModerationRecord record, long now )
	{
		var status = record.Status( now );
		if ( status == SuperuserModerationRecord.RevokedStatus )
			return $"Lifted {SuperuserUtc.Text( record.Revoked )} by {Who( state, record.RevokedBy, actor )}: {record.RevokeReason}";
		if ( status == SuperuserModerationRecord.ActiveStatus ) return $"In force {SuperuserHostState.Until( record )} (length {LengthText( record )}).";
		if ( status == SuperuserModerationRecord.ExpiredStatus ) return $"Expired {SuperuserUtc.Text( record.Expires )} (length {LengthText( record )}).";
		return "Recorded.";
	}

	static string Change( SuperuserHostState state, string actor, SuperuserModerationEdit edit )
	{
		var what = edit.IsExpires ? $"end {EndText( edit.FromTime )} → {EndText( edit.ToTime )}" : $"reason \"{edit.From}\" → \"{edit.To}\"";
		return $"Changed {SuperuserUtc.Text( edit.Time )} by {Who( state, edit.Actor, actor )}: {what}";
	}

	static string EndText( long time ) => time == 0 ? "permanent" : SuperuserUtc.Text( time );

	static string Ends( SuperuserModerationRecord record ) => record.Expires == 0 ? "permanent now" : "now ends " + SuperuserUtc.Text( record.Expires );

	/// <summary>The length as /ban takes it, from when it was made: 7d, perm.</summary>
	static string LengthText( SuperuserModerationRecord record )
		=> record.Expires == 0 ? "perm" : SuperuserDuration.OfSeconds( record.Expires - record.Created ).Text();

	static string Title( SuperuserModerationRecord record )
	{
		switch ( record.Kind )
		{
			case SuperuserModerationKind.Ban: return "Ban";
			case SuperuserModerationKind.VoiceGag: return "Gag";
			case SuperuserModerationKind.Warn: return "Warning";
			case SuperuserModerationKind.Note: return "Note";
		}

		return "Kick";
	}

	static string KindPermission( SuperuserModerationKind kind )
	{
		switch ( kind )
		{
			case SuperuserModerationKind.Ban: return SuperuserPermissions.Ban;
			case SuperuserModerationKind.VoiceGag: return SuperuserPermissions.Gag;
			case SuperuserModerationKind.Warn: return SuperuserPermissions.Warn;
			case SuperuserModerationKind.Note: return SuperuserPermissions.Note;
		}

		return SuperuserPermissions.Kick;
	}

	static string Who( SuperuserHostState state, string who, string viewer ) => who == SuperuserRankResolver.Console ? "the console" : state.WhoFor( who, viewer );

	static string Fit( string text ) => text.Length > SuperuserModerationRecord.MaximumReasonLength ? text.Substring( 0, SuperuserModerationRecord.MaximumReasonLength ) : text;
}
