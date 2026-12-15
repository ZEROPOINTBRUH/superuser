/// <summary>
/// Setting a player's rank: a group below the caller's own rank, "player" (no group), or "owner" (owners only), as the
/// resolver's rank rule decides; for good, or for a length of time after which the player goes back to the groups
/// held before (<see cref="SuperuserRankExpiry"/> ends it, also across restarts and while the player is offline).
/// <see cref="Describe"/> answers /rankof.
/// </summary>
public static class SuperuserRankActions
{
	public static SuperuserCommandResult Rank( SuperuserHostState state, SuperuserHost host, string actor, SuperuserArguments arguments )
	{
		var target = arguments.Player( "target" );
		var rank = arguments.Text( "rank" ).ToLowerInvariant();
		var data = state.Data;
		var decision = state.Resolver.MayChangeRank( actor, target, rank );
		if ( !decision.IsAllowed )
		{
			var unknown = rank != SuperuserGroup.OwnerId && data.Ranks.Group( rank ) is null;
			return SuperuserCommandResult.Refused( unknown ? "invalid" : "denied", unknown ? $"There is no rank '{rank}'. Ranks: {RankList( data.Ranks )}." : decision.Reason );
		}

		// A temporary rank's return groups are the target's too: changing it decides them, so the caller must be able to give them
		var stored = data.Ranks.User( target );
		if ( stored is not null && stored.IsTemporary )
			foreach ( var groupId in stored.Restore() )
			{
				var back = state.Resolver.MayChangeRank( actor, target, groupId );
				if ( !back.IsAllowed )
					return SuperuserCommandResult.Refused( "denied", $"{state.Who( target )} goes back to {groupId} at {SuperuserUtc.Text( stored.Until )}; {back.Reason}" );
			}

		var length = arguments.Has( "length" ) ? arguments.Duration( "length" ) : null;
		var now = SuperuserHostState.Now();
		var undo = UndoLine( state, target, now, rank == SuperuserGroup.OwnerId );
		if ( length is not null && !length.IsPermanent ) return Temporary( state, host, actor, target, rank, length, arguments, now, undo );
		if ( arguments.Has( "back" ) || arguments.Has( "until" ) ) return SuperuserCommandResult.Refused( "invalid", "back and until need a length." );
		if ( rank == SuperuserGroup.OwnerId ) return MakeOwner( state, host, target, actor == SuperuserRankResolver.Console ? undo : "" );
		// Journaled before it takes effect: the new group alone, for good, and no longer an owner
		var refused = state.Commit( SuperuserJournalChange.Rank( target, rank ) );
		if ( refused is not null ) return refused;
		state.Rebuild( host );
		state.Notify( host, state.FindPlayer( target ), $"Your rank is now {rank}." );
		return SuperuserCommandResult.Undoable( $"{state.Who( target )} is now {rank}.", undo );
	}

	// Until now + length, then back to the rank held before (see SuperuserRankUser.ReturnTo)
	static SuperuserCommandResult Temporary( SuperuserHostState state, SuperuserHost host, string actor, string target, string rank, SuperuserDuration length,
		SuperuserArguments arguments, long now, string undo )
	{
		if ( rank == SuperuserGroup.OwnerId ) return SuperuserCommandResult.Refused( "invalid", "Owner can't be given for a time; leave out the length." );
		if ( length.Seconds > SuperuserUtc.MaximumSeconds - now ) return SuperuserCommandResult.Refused( "invalid", "That length is too long; use perm for good." );
		// Saved owners, the listen server's host and the game's admins are owners whatever rank they hold
		if ( state.Data.Owners.Contains( target ) )
			return SuperuserCommandResult.Refused( "invalid", $"{state.Who( target )} is an owner; give them a rank for good first, then a temporary one." );
		if ( state.Resolver.RankGroup( target ) == SuperuserGroup.OwnerId )
			return SuperuserCommandResult.Refused( "invalid", $"{state.Who( target )} is an owner while connected (the host, or a game admin); a temporary rank would change nothing." );
		var restore = SuperuserRankUser.ReturnTo( state.Data.Ranks.User( target ) );
		if ( arguments.Has( "back" ) )
		{
			var problem = Back( state, actor, target, arguments.Text( "back" ), restore );
			if ( problem is not null ) return problem;
		}

		// until (Undo's exact end) may have passed: the expiry then ends it within a second, back to restore
		var until = arguments.Has( "until" ) ? arguments.Integer( "until" ) : now + length.Seconds;
		var refused = state.Commit( SuperuserJournalChange.TemporaryRank( target, rank, until, restore ) );
		if ( refused is not null ) return refused;
		state.Rebuild( host );
		var then = Names( restore );
		var when = $"for {length.Text()} (until {SuperuserUtc.Text( until )})";
		state.Notify( host, state.FindPlayer( target ), $"Your rank is now {rank} {when}; then {then} again." );
		return SuperuserCommandResult.Undoable( $"{state.Who( target )} is now {rank} {when}, then {then} again.", undo );
	}

	// "moderator,builder" or "player" into restore, each a group the caller may give (null when fine)
	static SuperuserCommandResult Back( SuperuserHostState state, string actor, string target, string text, List<string> restore )
	{
		restore.Clear();
		foreach ( var part in text.ToLowerInvariant().Split( ',' ) )
		{
			var groupId = part.Trim();
			if ( groupId == SuperuserRanks.PlayerGroup || groupId == "" ) continue;
			if ( groupId == SuperuserGroup.OwnerId || state.Data.Ranks.Group( groupId ) is null )
				return SuperuserCommandResult.Refused( "invalid", $"There is no rank '{groupId}' to go back to. Ranks: {RankList( state.Data.Ranks )}." );
			var decision = state.Resolver.MayChangeRank( actor, target, groupId );
			if ( !decision.IsAllowed ) return SuperuserCommandResult.Refused( "denied", decision.Reason );
			if ( restore.Count >= SuperuserRankUser.MaximumGroups ) return SuperuserCommandResult.Refused( "invalid", $"At most {SuperuserRankUser.MaximumGroups} ranks to go back to." );
			if ( !restore.Contains( groupId ) ) restore.Add( groupId );
		}

		return null;
	}

	static SuperuserCommandResult MakeOwner( SuperuserHostState state, SuperuserHost host, string target, string undo )
	{
		if ( state.Data.Owners.Contains( target ) ) return SuperuserCommandResult.Refused( "nochange", $"{state.Who( target )} is already an owner." );
		var refused = state.Commit( SuperuserJournalChange.Rank( target, SuperuserGroup.OwnerId ) );
		if ( refused is not null ) return refused;
		state.Claim.Close( state );
		state.Rebuild( host );
		state.Notify( host, state.FindPlayer( target ), "You are now an owner of this server." );
		// Only the console may act on an owner, so only its Undo can work
		var text = $"{state.Who( target )} is now an owner.";
		return undo == "" ? SuperuserCommandResult.Success( text ) : SuperuserCommandResult.Undoable( text, undo );
	}

	/// <summary>"Ralph (…) is admin for 1h 20m more (until 2026-12-06 16:00 UTC), then moderator again." or "… is moderator."</summary>
	public static string Describe( SuperuserHostState state, string target, long now )
	{
		var who = state.Who( target );
		if ( state.Data.Owners.Contains( target ) ) return $"{who} is an owner.";
		// The listen server's host and the game's admins are owners while connected
		if ( state.Resolver.RankGroup( target ) == SuperuserGroup.OwnerId ) return $"{who} is an owner while connected.";
		var user = state.Data.Ranks.User( target );
		var rank = Names( user is null ? new List<string>() : user.Groups() );
		if ( user is null || !user.IsTemporary ) return $"{who} is {rank}.";
		return $"{who} is {rank} for {SuperuserDuration.Span( user.Until - now )} more (until {SuperuserUtc.Text( user.Until )}), then {Names( user.Restore() )} again.";
	}

	// The commands that put the player's rank back exactly as it is now: a temporary one with its own end and return
	// ranks (one that ran out but hasn't ended yet: its return ranks), and for a new owner the owner line removed first
	static string UndoLine( SuperuserHostState state, string target, long now, bool toOwner )
	{
		if ( state.Data.Owners.Contains( target ) ) return $"rank {target} {SuperuserGroup.OwnerId}";
		var user = state.Data.Ranks.User( target );
		var rank = user is null ? SuperuserRanks.PlayerGroup : Top( state.Data.Ranks, user.Groups() );
		if ( user is null || !user.IsTemporary ) return $"rank {target} {rank}";
		var back = user.Restore();
		if ( user.Until <= now ) return $"rank {target} {Top( state.Data.Ranks, back )}";
		// The length only reads well in the audit ("45m"); until keeps the original end
		var left = (user.Until - now + SuperuserDuration.Minute - 1) / SuperuserDuration.Minute * SuperuserDuration.Minute;
		var temporary = $"rank {target} {rank} {SuperuserDuration.OfSeconds( left ).Text()} {(back.Count == 0 ? SuperuserRanks.PlayerGroup : string.Join( ",", back ))} {user.Until}";
		// Undoing "owner" first takes owner away (a temporary rank is refused for an owner)
		return toOwner ? $"rank {target} {rank}\n{temporary}" : temporary;
	}

	// The group with the highest immunity (first on a tie); "player" for none
	static string Top( SuperuserRanks ranks, List<string> groups )
	{
		var top = SuperuserRanks.PlayerGroup;
		var level = -1;
		foreach ( var id in groups )
		{
			var group = ranks.Group( id );
			if ( group is null || group.Immunity <= level ) continue;
			top = id;
			level = group.Immunity;
		}

		return top;
	}

	/// <summary>Groups as people read them: "moderator", "moderator, builder", or "player" for none.</summary>
	public static string Names( List<string> groups ) => groups.Count == 0 ? SuperuserRanks.PlayerGroup : string.Join( ", ", groups );

	static string RankList( SuperuserRanks ranks )
	{
		var names = new List<string> { SuperuserGroup.OwnerId };
		foreach ( var group in ranks.Groups() ) names.Add( group.Id );
		return string.Join( ", ", names );
	}
}
