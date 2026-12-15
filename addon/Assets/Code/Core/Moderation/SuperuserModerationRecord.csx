/// <summary>
/// One moderation action against a player. Times are UTC Unix seconds; a restriction's expiry is fixed when it is made,
/// so it survives restarts unchanged, and changes only by an edit (<see cref="Amend"/>), which the record keeps in its
/// history. Expires 0 means permanent (restrictions) or not applicable (warn, note, kick). A lifted (revoked) record
/// stays in history, apart from one that ran out (expired): see <see cref="Status"/>.
/// </summary>
public sealed class SuperuserModerationRecord
{
	public const int MaximumReasonLength = 256;
	public const int MaximumIdLength = 64;
	public const int MaximumPoints = 10;

	/// <summary>Changes kept per record; past this an edit is refused (make a new punishment instead).</summary>
	public const int MaximumEdits = 8;

	/// <summary>Characters of the id shown to players and staff (the punishment ID on the ban screen).</summary>
	public const int ShortIdLength = 8;

	public const string ActiveStatus = "active";
	public const string ExpiredStatus = "expired";
	public const string RevokedStatus = "revoked";
	public const string RecordedStatus = "recorded";

	public string Id { get; private set; }
	public SuperuserModerationKind Kind { get; private set; }
	public string Target { get; private set; }

	/// <summary>A Steam ID, or <see cref="SuperuserRankResolver.Console"/>.</summary>
	public string Actor { get; private set; }

	public string Reason { get; private set; }
	public long Created { get; private set; }
	public long Expires { get; private set; }
	public long Revoked { get; private set; }
	public string RevokedBy { get; private set; }
	public string RevokeReason { get; private set; }

	/// <summary>The punishment template it was made from (counts toward that template's offences); empty when typed by hand.</summary>
	public string Template { get; private set; }

	/// <summary>Warning points (warnings only, 1-10); 0 for every other kind.</summary>
	public int Points { get; private set; }

	/// <summary>An IP ban: the salted hash of the address it also bans (see <see cref="SuperuserNetworkHash"/>); "" for none.</summary>
	public string Ip { get; private set; }

	/// <summary>
	/// An IP ban: its author's immunity when it was made (the console's for the console). The address part keeps out
	/// only players below it, so a later rank change of the author doesn't widen or narrow it. 0 without an address.
	/// </summary>
	public int IpRank { get; private set; }

	/// <summary>Made by the server's warning policy (an escalation), triggered by <see cref="Actor"/>'s warning: not theirs to lift or change alone.</summary>
	public bool Policy { get; private set; }

	/// <summary>Goes up whenever the record changes in place (lift, edit), so a save writes it again.</summary>
	public long Changes { get; private set; }

	List<SuperuserModerationEdit> _edits = new List<SuperuserModerationEdit>();
	bool _classified;

	public SuperuserModerationRecord( string id, SuperuserModerationKind kind, string target, string actor, string reason, long created, long expires )
	{
		Id = id;
		Kind = kind;
		Target = target;
		Actor = actor;
		Reason = reason;
		Created = created;
		Expires = expires;
		RevokedBy = "";
		RevokeReason = "";
		Template = "";
		Ip = "";
	}

	public bool IsRestriction => IsRestrictionKind( Kind );
	public bool IsPermanent => IsRestriction && Expires == 0;
	public bool IsRevoked => Revoked != 0;

	/// <summary>The first characters of the id: the punishment ID players quote in an appeal.</summary>
	public string ShortId => Id.Length > ShortIdLength ? Id.Substring( 0, ShortIdLength ) : Id;

	/// <summary>A restriction that wasn't lifted and hasn't expired at <c>now</c>.</summary>
	public bool IsActive( long now ) => IsRestriction && !IsRevoked && (Expires == 0 || Expires > now);

	/// <summary>A restriction that ran its length (never lifted) by <c>now</c>.</summary>
	public bool IsExpired( long now ) => IsRestriction && !IsRevoked && Expires != 0 && Expires <= now;

	/// <summary>"active", "expired" (ran out), "revoked" (lifted by staff, or a struck warning or note), or "recorded" (a warning, note or kick).</summary>
	public string Status( long now )
	{
		if ( IsRevoked ) return RevokedStatus;
		if ( !IsRestriction ) return RecordedStatus;
		return IsActive( now ) ? ActiveStatus : ExpiredStatus;
	}

	/// <summary>Bans, gags, warnings and notes can be lifted (a lifted warning stops counting); a kick can't.</summary>
	public bool IsRevocable => Kind != SuperuserModerationKind.Kick;

	public static bool IsRestrictionKind( SuperuserModerationKind kind )
		=> kind == SuperuserModerationKind.Ban || kind == SuperuserModerationKind.VoiceGag;

	/// <summary>The changes made to it, oldest first (a copy).</summary>
	public List<SuperuserModerationEdit> Edits() => _edits.ToList();

	public int EditCount => _edits.Count;

	/// <summary>Whether a change with this id was made to it.</summary>
	public bool HasEdit( string id )
	{
		foreach ( var edit in _edits )
			if ( edit.Id == id ) return true;
		return false;
	}

	/// <summary>Null when the record is well formed, else what is wrong (used for new records and for loaded ones).</summary>
	public string Problem()
	{
		if ( !IsId( Id ) ) return "The record id is missing or malformed.";
		if ( !SuperuserSteamId.IsValid( Target ) ) return "The target isn't a valid Steam ID.";
		if ( Actor != SuperuserRankResolver.Console && !SuperuserSteamId.IsValid( Actor ) ) return "The actor isn't a valid Steam ID.";
		if ( !IsReason( Reason ) ) return $"A reason of 1-{MaximumReasonLength} printable characters is required.";
		if ( Template != "" && !SuperuserKey.IsValid( Template ) ) return "The template isn't a lowercase key.";
		if ( Kind == SuperuserModerationKind.Warn ? Points < 1 || Points > MaximumPoints : Points != 0 )
			return $"Warnings carry 1-{MaximumPoints} points; other records none.";
		if ( Created <= 0 || Created > SuperuserUtc.MaximumSeconds ) return "The creation time is out of range.";
		if ( Expires != 0 && (!IsRestriction || Expires <= Created || Expires > SuperuserUtc.MaximumSeconds) )
			return "Only bans and gags expire, after they are made and before the year 10000.";
		if ( Ip != "" && (Kind != SuperuserModerationKind.Ban || !SuperuserNetworkHash.IsHex( Ip )) ) return "Only a ban bans an address, by its 32-digit hash.";
		if ( IpRank < 0 || IpRank > SuperuserRankResolver.ConsoleImmunity || (Ip == "" && IpRank != 0) ) return "An address ban's rank is out of range.";
		if ( Policy && !IsRestriction ) return "Only bans and gags are made by the warning policy.";
		var edits = EditsProblem();
		if ( edits is not null ) return edits;
		if ( !IsRevoked ) return null;
		if ( !IsRevocable || Revoked < Created || Revoked > SuperuserUtc.MaximumSeconds ) return "Only bans, gags, warnings and notes are lifted, after they are made.";
		if ( RevokedBy != SuperuserRankResolver.Console && !SuperuserSteamId.IsValid( RevokedBy ) ) return "Whoever lifted it isn't a valid Steam ID.";
		return IsReason( RevokeReason ) ? null : $"A lift reason of 1-{MaximumReasonLength} printable characters is required.";
	}

	string EditsProblem()
	{
		if ( _edits.Count > MaximumEdits ) return $"At most {MaximumEdits} changes are kept on a record.";
		for ( var i = 0; i < _edits.Count; i++ )
		{
			var problem = _edits[i].Problem();
			if ( problem is not null ) return $"Change {i + 1}: {problem}";
			if ( _edits[i].IsExpires && !IsRestriction ) return $"Change {i + 1}: only bans and gags have an end to change.";
			for ( var j = 0; j < i; j++ )
				if ( _edits[j].Id == _edits[i].Id ) return $"Change {i + 1}: its id appears twice.";
		}

		return null;
	}

	/// <summary>
	/// Lifts the record (it stays in history): a restriction ends, a warning stops counting, a note is struck. A clock
	/// that stepped back can't put the lift before the record. Throws when it was already lifted, is a kick, or the
	/// actor or reason is invalid.
	/// </summary>
	public void Revoke( string actor, string reason, long now )
	{
		if ( IsRevoked ) throw new Exception( "This record was already lifted." );
		if ( !IsRevocable ) throw new Exception( "A kick can't be lifted." );
		if ( actor != SuperuserRankResolver.Console && !SuperuserSteamId.IsValid( actor ) ) throw new Exception( "Whoever lifts it must be a valid Steam ID or the console." );
		if ( !IsReason( reason ) ) throw new Exception( $"A lift reason of 1-{MaximumReasonLength} printable characters is required." );
		Revoked = Math.Max( now, Created );
		RevokedBy = actor;
		RevokeReason = reason;
		Changes++;
	}

	/// <summary>
	/// Sets the template and warning points, once, right after the record is made or read. Throws when called again or
	/// when they don't fit the record (a malformed template, points on anything but a warning, a warning without points).
	/// </summary>
	public void Classify( string template, int points )
	{
		if ( _classified ) throw new Exception( $"Record {Id} already has its template and points." );
		var key = template ?? "";
		if ( key != "" && !SuperuserKey.IsValid( key ) ) throw new Exception( "The template isn't a lowercase key." );
		if ( Kind == SuperuserModerationKind.Warn ? points < 1 || points > MaximumPoints : points != 0 )
			throw new Exception( $"Warnings carry 1-{MaximumPoints} points; other records none." );
		Template = key;
		Points = points;
		_classified = true;
		Changes++;
	}

	/// <summary>
	/// Makes a ban an IP ban too, with its author's immunity (<see cref="IpRank"/>), once, before it is added or right
	/// after it is read. Throws when it doesn't fit.
	/// </summary>
	public void BanAddress( string ipHash, int rank )
	{
		if ( Ip != "" ) throw new Exception( $"Record {Id} already bans an address." );
		if ( Kind != SuperuserModerationKind.Ban ) throw new Exception( "Only a ban bans an address." );
		if ( !SuperuserNetworkHash.IsHex( ipHash ) ) throw new Exception( "The address hash must be 32 lowercase hex digits." );
		if ( rank < 0 || rank > SuperuserRankResolver.ConsoleImmunity ) throw new Exception( "The author's rank is out of range." );
		Ip = ipHash;
		IpRank = rank;
		Changes++;
	}

	/// <summary>Marks a ban or gag as the warning policy's, once, before it is added or right after it is read.</summary>
	public void MarkPolicy()
	{
		if ( !IsRestriction ) throw new Exception( "Only bans and gags are made by the warning policy." );
		Policy = true;
		Changes++;
	}

	/// <summary>
	/// Changes the reason or the end as <c>edit</c> says and keeps the edit in its history. The edit's "from" must be
	/// the value now (so a replayed or stale change can't overwrite a newer one). Throws with the reason it refused.
	/// </summary>
	public void Amend( SuperuserModerationEdit edit )
	{
		var problem = edit is null ? "The change is missing." : edit.Problem();
		if ( problem is not null ) throw new Exception( problem );
		if ( HasEdit( edit.Id ) ) throw new Exception( $"Change {edit.Id} was already made." );
		if ( _edits.Count >= MaximumEdits ) throw new Exception( $"This record was changed {MaximumEdits} times, the most kept; make a new punishment instead." );
		if ( edit.IsExpires )
		{
			if ( !IsRestriction ) throw new Exception( "Only bans and gags have an end to change." );
			if ( edit.FromTime != Expires ) throw new Exception( "Its end changed since; look again." );
			var to = edit.ToTime;
			if ( to != 0 && to <= Created ) throw new Exception( "The new end must come after it was made." );
			Expires = to;
		}
		else
		{
			if ( edit.From != Reason ) throw new Exception( "Its reason changed since; look again." );
			Reason = edit.To;
		}

		_edits.Add( edit );
		Changes++;
	}

	/// <summary>Adds an edit read from storage to the history as it was (the record's values already include it).</summary>
	public void RestoreEdit( SuperuserModerationEdit edit )
	{
		if ( edit is null ) throw new Exception( "The change is missing." );
		if ( _edits.Count >= MaximumEdits ) throw new Exception( $"More than {MaximumEdits} changes." );
		_edits.Add( edit );
		Changes++;
	}

	/// <summary>
	/// 1-256 visible characters: no control characters and no invisible formatting (zero-width spaces, right-to-left
	/// overrides), which would let a player's text look different to staff than what is stored.
	/// </summary>
	public static bool IsReason( string text )
	{
		if ( string.IsNullOrWhiteSpace( text ) || text.Length > MaximumReasonLength ) return false;
		foreach ( var character in text )
			if ( char.IsControl( character ) || IsInvisible( character ) ) return false;
		return true;
	}

	// Unicode format characters that change how text shows without being seen; most text leaves at the first test
	static bool IsInvisible( char character )
	{
		if ( character < '\u00AD' ) return false;
		if ( character == '\u00AD' || character == '\u061C' || character == '\uFEFF' ) return true;
		if ( character < '\u200B' || character > '\u2069' ) return false;
		return character <= '\u200F' || (character >= '\u202A' && character <= '\u202E') || character >= '\u2060';
	}

	/// <summary>Record and request ids: 1-64 lowercase hex digits and dashes, as Guid.NewGuid().ToString() gives.</summary>
	public static bool IsId( string id )
	{
		if ( string.IsNullOrEmpty( id ) || id.Length > MaximumIdLength ) return false;
		foreach ( var character in id )
			if ( !((character >= '0' && character <= '9') || (character >= 'a' && character <= 'f') || character == '-') ) return false;
		return true;
	}
}
