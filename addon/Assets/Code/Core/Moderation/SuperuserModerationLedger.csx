/// <summary>
/// Every ban, gag, warning, note and kick on the server, oldest first. A player has at most one active
/// restriction of each kind. Active restrictions may fill all but <see cref="Headroom"/> places, so warnings, notes and
/// kicks always find room. Every method that changes it returns null on success or the reason it refused, in plain words.
/// When full, a record makes room: first the oldest that nothing counts any more (see <see cref="UseWindows"/>), else
/// the oldest inactive one, whose part in ladders and warning points stays behind as a tally (<see cref="Tallies"/>,
/// saved with the ledger). Either way the record waits in <see cref="PendingPruned"/> until the store confirms it is
/// archived, so no history is lost: write the pending records to a new archive file
/// (<see cref="SuperuserStoragePaths.ModerationArchive"/>), then save the ledger, then call <see cref="ConfirmArchived"/>.
/// </summary>
public sealed class SuperuserModerationLedger
{
	public const int MaximumRecords = 5000;
	public const int PageSize = 20;

	/// <summary>Characters of a punishment ID that find it (the ban screen shows <see cref="SuperuserModerationRecord.ShortIdLength"/>).</summary>
	public const int MinimumPrefix = 6;

	/// <summary>Places kept free of active restrictions, for warnings, notes and kicks.</summary>
	public const int Headroom = 500;

	/// <summary>Pruned records waiting to be archived; past this, changes are refused until the store confirms some.</summary>
	public const int MaximumPruned = 1000;

	/// <summary>Tallies of pruned records kept; past this, the oldest that no longer counts goes first, else the oldest.</summary>
	public const int MaximumTallies = 5000;

	List<SuperuserModerationRecord> _records = new List<SuperuserModerationRecord>();
	Dictionary<string, SuperuserModerationRecord> _byId = new Dictionary<string, SuperuserModerationRecord>();

	// Newest restriction per player, one table per restriction kind (Ban, VoiceGag): lookups don't allocate
	List<Dictionary<string, SuperuserModerationRecord>> _latest = new List<Dictionary<string, SuperuserModerationRecord>>
	{
		new Dictionary<string, SuperuserModerationRecord>(),
		new Dictionary<string, SuperuserModerationRecord>(),
	};

	List<SuperuserModerationRecord> _pruned = new List<SuperuserModerationRecord>();
	List<SuperuserModerationTally> _tallies = new List<SuperuserModerationTally>();
	HashSet<string> _tallyIds = new HashSet<string>();

	// IP bans (records with an address hash), oldest first; few, so lookups walk them
	List<SuperuserModerationRecord> _ipBans = new List<SuperuserModerationRecord>();
	// Every player's warning points counted forever, made in one pass when first asked after a change (null: stale);
	// the menu reads it for every player row
	Dictionary<string, int> _points;

	// Count windows from the punishment settings: until set, warnings and every template count forever
	int _warningDays;
	Dictionary<string, int> _forgetDays = new Dictionary<string, int>();

	public int Count => _records.Count;

	/// <summary>
	/// Takes the count windows from the punishment settings (warning expiry, each template's forget window), so pruning
	/// drops what nothing counts first. Call after loading and whenever the settings change. A template the settings
	/// don't name counts forever.
	/// </summary>
	public void UseWindows( SuperuserPunishmentSettings settings )
	{
		if ( settings is null ) throw new Exception( "The punishment settings are required." );
		_warningDays = settings.Warnings.ExpireAfterDays;
		_forgetDays.Clear();
		foreach ( var template in settings.Templates() ) _forgetDays[template.Id] = template.ForgetAfterDays;
	}

	/// <summary>The records pruned to make room and not yet confirmed archived, oldest first (a copy).</summary>
	public List<SuperuserModerationRecord> PendingPruned() => _pruned.ToList();

	/// <summary>
	/// The first <c>count</c> pending records are safely archived and the ledger that dropped them is saved: forget them.
	/// Null when done, else why not.
	/// </summary>
	public string ConfirmArchived( int count )
	{
		if ( count < 0 || count > _pruned.Count ) return $"Only {_pruned.Count} pruned records are waiting.";
		_pruned.RemoveRange( 0, count );
		return null;
	}

	/// <summary>The tallies of pruned records that still count, oldest first (a copy, for saving).</summary>
	public List<SuperuserModerationTally> Tallies() => _tallies.ToList();

	/// <summary>Adds a tally read from storage. Null when added, else why not.</summary>
	public string RestoreTally( SuperuserModerationTally tally )
	{
		if ( tally is null ) return "The tally is missing.";
		var problem = tally.Problem();
		if ( problem is not null ) return "Tally: " + problem;
		if ( _tallies.Count >= MaximumTallies ) return $"More than {MaximumTallies} tallies.";
		if ( !_tallyIds.Add( tally.Id ) ) return $"Tally {tally.Id} appears twice.";
		_tallies.Add( tally );
		_points = null;
		return null;
	}

	/// <summary>
	/// Bans or gags a player from <c>now</c> for <c>duration</c> (or permanently). <c>template</c> is the
	/// punishment template it came from, or empty.
	/// </summary>
	public string Restrict( string id, SuperuserModerationKind kind, string target, string actor, string reason, string template,
		SuperuserDuration duration, long now )
	{
		try
		{
			return Admit( DraftRestriction( id, kind, target, actor, reason, template, duration, now ), now );
		}
		catch ( Exception e )
		{
			return e.Message;
		}
	}

	/// <summary>Records a warning (with its points), a staff note or a kick (points 0).</summary>
	public string Log( string id, SuperuserModerationKind kind, string target, string actor, string reason, string template, int points, long now )
	{
		try
		{
			return Admit( DraftLog( id, kind, target, actor, reason, template, points, now ), now );
		}
		catch ( Exception e )
		{
			return e.Message;
		}
	}

	/// <summary>
	/// The ban or gag <see cref="Restrict"/> would add, checked against the ledger as it is now; nothing changes until
	/// <see cref="Admit"/>. Throws with the reason it would be refused.
	/// </summary>
	public SuperuserModerationRecord DraftRestriction( string id, SuperuserModerationKind kind, string target, string actor, string reason,
		string template, SuperuserDuration duration, long now )
	{
		if ( !SuperuserModerationRecord.IsRestrictionKind( kind ) ) throw new Exception( "Only bans and gags take a duration." );
		if ( duration is null ) throw new Exception( "A duration is required." );
		var expires = duration.IsPermanent ? 0 : now + duration.Seconds;
		if ( !duration.IsPermanent && (duration.Seconds > SuperuserUtc.MaximumSeconds || expires > SuperuserUtc.MaximumSeconds) )
			throw new Exception( "That duration is too long; use perm." );

		var current = Active( target, kind, now );
		if ( current is not null ) throw new Exception( $"{target} is already {Verb( kind )} {Until( current )}." );
		var active = ActiveCount( now );
		if ( active >= MaximumRecords - Headroom )
			throw new Exception( $"{active} bans and gags are in force, the most the history keeps; lift some or let them expire." );
		return Draft( new SuperuserModerationRecord( id, kind, target, actor, reason, now, expires ), template, 0, now );
	}

	/// <summary>The warning, note or kick <see cref="Log"/> would add, checked as <see cref="DraftRestriction"/> is.</summary>
	public SuperuserModerationRecord DraftLog( string id, SuperuserModerationKind kind, string target, string actor, string reason, string template,
		int points, long now )
	{
		if ( SuperuserModerationRecord.IsRestrictionKind( kind ) ) throw new Exception( "Bans and gags need a duration." );
		return Draft( new SuperuserModerationRecord( id, kind, target, actor, reason, now, 0 ), template, points, now );
	}

	/// <summary>
	/// Adds a drafted record (or one read back from the journal), pruning the oldest inactive one when full. Null when
	/// added, else why not.
	/// </summary>
	public string Admit( SuperuserModerationRecord record, long now )
	{
		var problem = record.Problem() ?? Admissible( record.Id, now );
		if ( problem is not null ) return problem;
		if ( _records.Count >= MaximumRecords && !DropOldestInactive( now ) )
			return $"The moderation history is full: {MaximumRecords} active restrictions.";
		Add( record );
		return null;
	}

	/// <summary>Whether a record with this id is in the ledger.</summary>
	public bool Contains( string id ) => id is not null && _byId.ContainsKey( id );

	/// <summary>How many times the player was punished from this template after <c>since</c>; lifted ones don't count.</summary>
	public int Offences( string target, string template, long since )
	{
		var count = 0;
		foreach ( var record in _records )
			if ( record.Target == target && record.Template == template && record.Created > since && !record.IsRevoked ) count++;
		foreach ( var tally in _tallies )
			if ( tally.Target == target && tally.Template == template && tally.Created > since ) count++;
		return count;
	}

	/// <summary>The player's warning points from warnings made after <c>since</c>; lifted warnings don't count.</summary>
	public int WarningPoints( string target, long since )
	{
		if ( since <= 0 )
		{
			var all = AllPoints();
			return target is not null && all.ContainsKey( target ) ? all[target] : 0;
		}
		var points = 0;
		foreach ( var record in _records )
			if ( record.Target == target && record.Kind == SuperuserModerationKind.Warn && record.Created > since && !record.IsRevoked ) points += record.Points;
		foreach ( var tally in _tallies )
			if ( tally.Target == target && tally.Created > since ) points += tally.Points;
		return points;
	}

	Dictionary<string, int> AllPoints()
	{
		if ( _points is not null ) return _points;
		var points = new Dictionary<string, int>();
		foreach ( var record in _records )
			if ( record.Kind == SuperuserModerationKind.Warn && record.Created > 0 && !record.IsRevoked ) AddPoints( points, record.Target, record.Points );
		foreach ( var tally in _tallies )
			if ( tally.Created > 0 ) AddPoints( points, tally.Target, tally.Points );
		_points = points;
		return points;
	}

	static void AddPoints( Dictionary<string, int> points, string target, int add )
	{
		points[target] = points.ContainsKey( target ) ? points[target] + add : add;
	}

	/// <summary>Lifts a player's active restriction of this kind; the record stays in their history.</summary>
	public string Lift( string target, SuperuserModerationKind kind, string actor, string reason, long now )
	{
		var problem = CheckLift( target, kind, actor, reason, now );
		if ( problem is not null ) return problem;
		Active( target, kind, now ).Revoke( actor, reason, now );
		return null;
	}

	/// <summary>Why <see cref="Lift"/> would refuse now, or null; changes nothing.</summary>
	public string CheckLift( string target, SuperuserModerationKind kind, string actor, string reason, long now )
	{
		if ( Active( target, kind, now ) is null ) return $"{target} isn't {Verb( kind )}.";
		if ( actor != SuperuserRankResolver.Console && !SuperuserSteamId.IsValid( actor ) ) return "The actor isn't a valid Steam ID.";
		if ( !SuperuserModerationRecord.IsReason( reason ) ) return $"A reason of 1-{SuperuserModerationRecord.MaximumReasonLength} printable characters is required.";
		return null;
	}

	/// <summary>Removes one of the player's warnings (its points stop counting); the record stays in their history.</summary>
	public string Unwarn( string target, string id, string actor, string reason, long now )
	{
		var problem = CheckUnwarn( target, id, actor, reason );
		if ( problem is not null ) return problem;
		Warning( target, id ).Revoke( actor, reason, now );
		_points = null;
		return null;
	}

	/// <summary>Why <see cref="Unwarn"/> would refuse now, or null; changes nothing.</summary>
	public string CheckUnwarn( string target, string id, string actor, string reason )
	{
		var warning = Warning( target, id );
		if ( warning is null ) return $"{target} has no warning {id}.";
		if ( warning.IsRevoked ) return $"Warning {id} was already removed.";
		if ( actor != SuperuserRankResolver.Console && !SuperuserSteamId.IsValid( actor ) ) return "The actor isn't a valid Steam ID.";
		if ( !SuperuserModerationRecord.IsReason( reason ) ) return $"A reason of 1-{SuperuserModerationRecord.MaximumReasonLength} printable characters is required.";
		return null;
	}

	/// <summary>The player's warning with this id, removed or not; null when there is none.</summary>
	public SuperuserModerationRecord Warning( string target, string id )
	{
		var record = target is null || id is null ? null : ById( id );
		return record is not null && record.Target == target && record.Kind == SuperuserModerationKind.Warn ? record : null;
	}

	/// <summary>Adds a record read from storage, as it was (no "already active" check; the newest one counts).</summary>
	public string Restore( SuperuserModerationRecord record )
	{
		if ( record is null ) return "The record is missing.";
		var problem = record.Problem();
		if ( problem is not null ) return $"Record {record.Id}: {problem}";
		if ( _byId.ContainsKey( record.Id ) ) return $"Record {record.Id} appears twice.";
		if ( _records.Count >= MaximumRecords ) return $"More than {MaximumRecords} moderation records.";
		Add( record );
		return null;
	}

	/// <summary>The player's restriction of this kind in force at <c>now</c>, or null. Doesn't allocate.</summary>
	public SuperuserModerationRecord Active( string target, SuperuserModerationKind kind, long now )
	{
		if ( target is null || !SuperuserModerationRecord.IsRestrictionKind( kind ) ) return null;
		var table = _latest[(int)kind];
		if ( !table.ContainsKey( target ) ) return null;
		var record = table[target];
		return record.IsActive( now ) ? record : null;
	}

	/// <summary>A player's history, newest first, <see cref="PageSize"/> per page.</summary>
	public SuperuserModerationPage History( string target, int page )
	{
		var matches = new List<SuperuserModerationRecord>();
		for ( var i = _records.Count - 1; i >= 0; i-- )
			if ( _records[i].Target == target ) matches.Add( _records[i] );
		return Paged( matches, page );
	}

	/// <summary>Restrictions of one kind in force at <c>now</c> (the Bans list), newest first.</summary>
	public SuperuserModerationPage ActiveList( SuperuserModerationKind kind, long now, int page )
	{
		var matches = new List<SuperuserModerationRecord>();
		for ( var i = _records.Count - 1; i >= 0; i-- )
			if ( _records[i].Kind == kind && _records[i].IsActive( now ) ) matches.Add( _records[i] );
		return Paged( matches, page );
	}

	/// <summary>Every record, oldest first (a copy, for saving).</summary>
	public List<SuperuserModerationRecord> All() => _records.ToList();

	/// <summary>
	/// The record with this id, or the only one whose id starts with it (at least <see cref="MinimumPrefix"/>
	/// characters, as players quote the punishment ID); null when none or several match (see <see cref="LookupProblem"/>).
	/// </summary>
	public SuperuserModerationRecord Find( string text )
	{
		var key = (text ?? "").Trim().ToLowerInvariant();
		if ( _byId.ContainsKey( key ) ) return _byId[key];
		if ( key.Length < MinimumPrefix || !SuperuserModerationRecord.IsId( key ) ) return null;
		SuperuserModerationRecord found = null;
		foreach ( var record in _records )
		{
			if ( !record.Id.StartsWith( key ) ) continue;
			if ( found is not null ) return null;
			found = record;
		}

		return found;
	}

	/// <summary>Why <see cref="Find"/> found nothing for this text, in plain words; null when it finds a record.</summary>
	public string LookupProblem( string text )
	{
		if ( Find( text ) is not null ) return null;
		var key = (text ?? "").Trim().ToLowerInvariant();
		if ( !SuperuserModerationRecord.IsId( key ) ) return "A punishment ID is hex digits, like 3f2a9c1d.";
		if ( key.Length < MinimumPrefix ) return $"Type at least {MinimumPrefix} characters of the punishment ID.";
		foreach ( var record in _records )
			if ( record.Id.StartsWith( key ) ) return $"Several punishments start with {key}; type more of the ID.";
		return $"No punishment in the history has the ID {key}.";
	}

	/// <summary>Whether this is the player's newest restriction of its kind (the one enforced).</summary>
	public bool IsLatest( SuperuserModerationRecord record )
	{
		if ( record is null || !record.IsRestriction ) return false;
		var table = _latest[(int)record.Kind];
		return table.ContainsKey( record.Target ) && table[record.Target].Id == record.Id;
	}

	/// <summary>
	/// The change staff ask for, checked against the record as it is now: a new reason, or a ban's or gag's new length
	/// counted from when it was made (it must still be in force and end after now). Nothing changes until
	/// <see cref="Amend"/>. Throws with the reason it would be refused.
	/// </summary>
	public SuperuserModerationEdit DraftAmend( string recordId, string editId, string actor, string field, string value, long now )
	{
		var record = ById( recordId );
		if ( record is null ) throw new Exception( $"No punishment in the history has the ID {recordId}." );
		if ( record.EditCount >= SuperuserModerationRecord.MaximumEdits )
			throw new Exception( $"This punishment was changed {SuperuserModerationRecord.MaximumEdits} times, the most kept; make a new one instead." );
		if ( field == SuperuserModerationEdit.ReasonField )
		{
			var reason = (value ?? "").Trim();
			if ( !SuperuserModerationRecord.IsReason( reason ) ) throw new Exception( $"A reason of 1-{SuperuserModerationRecord.MaximumReasonLength} printable characters is required." );
			if ( reason == record.Reason ) throw new Exception( "That is its reason already." );
			return Checked( record, new SuperuserModerationEdit( editId, now, actor, field, record.Reason, reason ) );
		}

		if ( field != SuperuserModerationEdit.ExpiresField ) throw new Exception( "Change its length or its reason." );
		if ( !record.IsRestriction ) throw new Exception( "Only bans and gags have a length." );
		var active = Active( record.Target, record.Kind, now );
		if ( active is null || active.Id != record.Id )
			throw new Exception( $"This {Verb( record.Kind )} record isn't in force any more ({record.Status( now )}); only one in force can be changed." );
		var duration = SuperuserDuration.Parse( value );
		if ( duration is null ) throw new Exception( "A length is like 30m, 2h, 7d or perm." );
		var expires = duration.IsPermanent ? 0 : record.Created + duration.Seconds;
		if ( !duration.IsPermanent && (duration.Seconds > SuperuserUtc.MaximumSeconds || expires > SuperuserUtc.MaximumSeconds) ) throw new Exception( "That length is too long; use perm." );
		if ( expires == record.Expires ) throw new Exception( "That is its length already." );
		if ( expires != 0 && expires <= now ) throw new Exception( $"That length has already passed (it was made {SuperuserUtc.Text( record.Created )}); lift it instead." );
		return Checked( record, SuperuserModerationEdit.Expires( editId, now, actor, record.Expires, expires ) );
	}

	static SuperuserModerationEdit Checked( SuperuserModerationRecord record, SuperuserModerationEdit edit )
	{
		var problem = edit.Problem();
		if ( problem is not null ) throw new Exception( problem );
		if ( record.HasEdit( edit.Id ) ) throw new Exception( $"Change {edit.Id} was already made." );
		return edit;
	}

	/// <summary>
	/// Makes a change drafted by <see cref="DraftAmend"/> (or a rollback's revert, or one read back from the journal).
	/// Null when done, or already made, or the record is no longer in the history; else why not.
	/// </summary>
	public string Amend( string recordId, SuperuserModerationEdit edit )
	{
		var record = ById( recordId );
		if ( record is null || edit is null || record.HasEdit( edit.Id ) ) return null;
		try
		{
			record.Amend( edit );
			_points = null;
			return null;
		}
		catch ( Exception e )
		{
			return e.Message;
		}
	}

	/// <summary>Why <see cref="Revoke"/> would refuse now, or null; changes nothing.</summary>
	public string CheckRevoke( string recordId, string actor, string reason )
	{
		var record = ById( recordId );
		if ( record is null ) return $"No punishment in the history has the ID {recordId}.";
		if ( record.IsRevoked ) return $"{record.ShortId} was already lifted.";
		if ( !record.IsRevocable ) return "A kick can't be lifted.";
		if ( actor != SuperuserRankResolver.Console && !SuperuserSteamId.IsValid( actor ) ) return "The actor isn't a valid Steam ID.";
		return SuperuserModerationRecord.IsReason( reason ) ? null : $"A reason of 1-{SuperuserModerationRecord.MaximumReasonLength} printable characters is required.";
	}

	/// <summary>
	/// Lifts one record by its id: a ban or gag (in force or not), a warning (its points stop counting) or a note. Null
	/// when done, or it was already lifted or is no longer in the history (a replay); else why not.
	/// </summary>
	public string Revoke( string recordId, string actor, string reason, long now )
	{
		var record = ById( recordId );
		if ( record is null || record.IsRevoked ) return null;
		var problem = CheckRevoke( recordId, actor, reason );
		if ( problem is not null ) return problem;
		record.Revoke( actor, reason, now );
		_points = null;
		return null;
	}

	/// <summary>
	/// The ban that keeps this player out at <c>now</c>: their own ban, else an IP ban in force on <c>ipHash</c> that
	/// holds them back (<see cref="SuperuserRankResolver.KeptByAddressBan"/>). Game admins (recognised through the
	/// game's admin list, not yet in the resolver before joining) skip the address check. Null when none.
	/// </summary>
	public SuperuserModerationRecord BanFor( SuperuserRankResolver resolver, string id, string ipHash, bool gameAdmin, long now )
	{
		var own = Active( id, SuperuserModerationKind.Ban, now );
		if ( own is not null || !HasIpBans || gameAdmin ) return own;
		foreach ( var ban in ActiveIpBans( ipHash, now ) )
			if ( resolver is not null && resolver.KeptByAddressBan( ban.Actor, ban.IpRank, id ) ) return ban;
		return null;
	}

	/// <summary>
	/// The IP bans in force at <c>now</c> on this address hash, newest first (empty when none). Who each one keeps out
	/// is the caller's decision (the author's rank decides, see the host's join check).
	/// </summary>
	public List<SuperuserModerationRecord> ActiveIpBans( string ipHash, long now )
	{
		var bans = new List<SuperuserModerationRecord>();
		if ( !SuperuserNetworkHash.IsHex( ipHash ) ) return bans;
		for ( var i = _ipBans.Count - 1; i >= 0; i-- )
			if ( _ipBans[i].Ip == ipHash && _ipBans[i].IsActive( now ) ) bans.Add( _ipBans[i] );
		return bans;
	}

	/// <summary>Whether any record bans an address (in force or not): a cheap test before address lookups.</summary>
	public bool HasIpBans => _ipBans.Count > 0;

	/// <summary>How many IP bans are in force at <c>now</c>.</summary>
	public int IpBansInForce( long now )
	{
		var count = 0;
		foreach ( var ban in _ipBans )
			if ( ban.IsActive( now ) ) count++;
		return count;
	}

	/// <summary>
	/// A short check of the address salt the IP bans were made with (<see cref="SaltCheckOf"/>), saved with the
	/// moderation; "" when not known yet. When the salt is lost and remade, stored IP bans no longer match: the check
	/// tells.
	/// </summary>
	public string SaltCheck { get; private set; } = "";

	/// <summary>Sets the salt check (read from the file, or taken from the current salt when nothing depends on the old one).</summary>
	public void UseSaltCheck( string check )
	{
		SaltCheck = IsSaltCheck( check ) ? check : "";
	}

	/// <summary>The check of a salt: 8 hex digits of its hash, which says nothing about the salt itself.</summary>
	public static string SaltCheckOf( string salt ) => SuperuserNetworkHash.IsHex( salt ) ? SuperuserSha256.Hex( salt + "|check" ).Substring( 0, 8 ) : "";

	public static bool IsSaltCheck( string text )
	{
		if ( text is null || text.Length != 8 ) return false;
		foreach ( var character in text )
			if ( !((character >= '0' && character <= '9') || (character >= 'a' && character <= 'f')) ) return false;
		return true;
	}

	/// <summary>The record with exactly this id, or null. Doesn't allocate.</summary>
	public SuperuserModerationRecord ById( string id ) => id is not null && _byId.ContainsKey( id ) ? _byId[id] : null;

	// A new record classified and checked against the ledger as it is; throws with the reason it would be refused
	SuperuserModerationRecord Draft( SuperuserModerationRecord record, string template, int points, long now )
	{
		record.Classify( template, points );
		var problem = record.Problem() ?? Admissible( record.Id, now );
		if ( problem is not null ) throw new Exception( problem );
		return record;
	}

	// Why a record with this id can't be added now, or null (when full, the oldest inactive record makes room)
	string Admissible( string id, long now )
	{
		if ( _byId.ContainsKey( id ) ) return $"Record {id} already exists.";
		if ( _records.Count < MaximumRecords ) return null;
		if ( _pruned.Count >= MaximumPruned ) return "The moderation history is full and its pruned records haven't been archived yet.";
		foreach ( var record in _records )
			if ( !record.IsActive( now ) ) return null;
		return $"The moderation history is full: {MaximumRecords} active restrictions.";
	}

	// Records arrive in the order they were made (appends, and Restore in file order), so the newest is the latest
	// even when the clock stepped back between two of them
	void Add( SuperuserModerationRecord record )
	{
		_records.Add( record );
		_byId[record.Id] = record;
		_points = null;
		if ( record.IsRestriction ) _latest[(int)record.Kind][record.Target] = record;
		if ( record.Ip != "" ) _ipBans.Add( record );
	}

	// The oldest record nothing counts any more goes first; else the oldest inactive one, leaving its tally behind
	bool DropOldestInactive( long now )
	{
		var counted = -1;
		for ( var i = 0; i < _records.Count; i++ )
		{
			var record = _records[i];
			if ( record.IsActive( now ) ) continue;
			if ( !Counts( record.Template, record.IsRevoked, record.IsRevoked ? 0 : record.Points, record.Created, now ) )
			{
				Prune( i );
				return true;
			}

			if ( counted < 0 ) counted = i;
		}

		if ( counted < 0 ) return false;
		var kept = _records[counted];
		AddTally( new SuperuserModerationTally( TallyId( kept.Id ), kept.Target, kept.Template, kept.Points, kept.Created ), now );
		Prune( counted );
		return true;
	}

	void Prune( int index )
	{
		var record = _records[index];
		_records.RemoveAt( index );
		_byId.Remove( record.Id );
		_points = null;
		if ( record.IsRestriction && _latest[(int)record.Kind].ContainsKey( record.Target ) && _latest[(int)record.Kind][record.Target].Id == record.Id )
			_latest[(int)record.Kind].Remove( record.Target );
		if ( record.Ip != "" ) DropIpBan( record.Id );
		_pruned.Add( record );
	}

	void DropIpBan( string id )
	{
		for ( var i = 0; i < _ipBans.Count; i++ )
		{
			if ( _ipBans[i].Id != id ) continue;
			_ipBans.RemoveAt( i );
			return;
		}
	}

	void AddTally( SuperuserModerationTally tally, long now )
	{
		if ( _tallies.Count >= MaximumTallies )
		{
			var stale = 0;
			while ( stale < _tallies.Count && Counts( _tallies[stale].Template, false, _tallies[stale].Points, _tallies[stale].Created, now ) ) stale++;
			var index = stale < _tallies.Count ? stale : 0;
			_tallyIds.Remove( _tallies[index].Id );
			_tallies.RemoveAt( index );
		}

		_tallyIds.Add( tally.Id );
		_tallies.Add( tally );
		_points = null;
	}

	// The pruned record's id, made unique among the tallies (a record replayed after it was pruned can be pruned again)
	string TallyId( string recordId )
	{
		var stem = recordId.Length > 54 ? recordId.Substring( 0, 54 ) : recordId;
		var id = stem;
		for ( var n = 1; _tallyIds.Contains( id ) && n <= MaximumTallies; n++ ) id = stem + "-" + n.ToString( "x" );
		return id;
	}

	// Does a record still count toward warning points (points > 0, inside the expiry) or its template's ladder?
	bool Counts( string template, bool revoked, int points, long created, long now )
	{
		if ( points > 0 && (_warningDays == 0 || created > now - _warningDays * SuperuserDuration.Day) ) return true;
		if ( template == "" || revoked ) return false;
		if ( !_forgetDays.ContainsKey( template ) ) return true;
		var days = _forgetDays[template];
		return days == 0 || created > now - days * SuperuserDuration.Day;
	}

	int ActiveCount( long now )
	{
		var active = 0;
		foreach ( var record in _records )
			if ( record.IsActive( now ) ) active++;
		return active;
	}

	static SuperuserModerationPage Paged( List<SuperuserModerationRecord> matches, int page )
	{
		var pageCount = Math.Max( 1, (matches.Count + PageSize - 1) / PageSize );
		var index = Math.Clamp( page, 0, pageCount - 1 );
		var records = matches.Skip( index * PageSize ).Take( PageSize ).ToList();
		return new SuperuserModerationPage( records, index, pageCount, matches.Count );
	}

	static string Until( SuperuserModerationRecord record )
		=> record.Expires == 0 ? "permanently" : "until " + SuperuserUtc.Text( record.Expires );

	static string Verb( SuperuserModerationKind kind )
	{
		if ( kind == SuperuserModerationKind.Ban ) return "banned";
		return "gagged";
	}
}
