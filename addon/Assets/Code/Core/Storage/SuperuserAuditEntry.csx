/// <summary>
/// One line of the audit log: who ran which command with what, against whom, and (for the outcome stage) how it ended.
/// Arguments are the safe summary the command gives, never free text it didn't mean to log.
/// </summary>
public sealed class SuperuserAuditEntry
{
	public const int MaximumArgumentsLength = 512;
	public const int MaximumNameLength = 64;
	public const int MaximumTargets = 64;

	/// <summary>
	/// Refusals (throttled, logged for anyone) keep their arguments and reply this short and name this many targets, so
	/// a day holds about 100,000 of them whatever they hold (see <see cref="SuperuserAuditFormat.MaximumPartsPerDay"/>).
	/// </summary>
	public const int MaximumRefusalText = 128;
	public const int MaximumRefusalTargets = 4;
	public const string Outcomes = "success,nochange,invalid,denied,notfound,unsupported,cancelled,failed,conflict,storage";

	public string Id { get; private set; }
	public SuperuserAuditStage Stage { get; private set; }
	public long Time { get; private set; }
	public string Actor { get; private set; }
	public string ActorName { get; private set; }
	public string Command { get; private set; }
	public string Arguments { get; private set; }

	/// <summary>The players acted on (a copy).</summary>
	public List<string> Targets => _targets.ToList();

	/// <summary>One of <see cref="Outcomes"/> for the outcome stage; empty for the intent.</summary>
	public string Outcome { get; private set; }

	/// <summary>The reply the caller got (outcome stage); may be empty.</summary>
	public string Message { get; private set; }

	List<string> _targets;

	// Every entry is valid: made by Create (caller text fitted) or Restore (stored text checked)
	SuperuserAuditEntry( string id, SuperuserAuditStage stage, long time, string actor, string actorName, string command,
		string arguments, List<string> targets, string outcome, string message )
	{
		Id = id;
		Stage = stage;
		Time = time;
		Actor = actor;
		ActorName = actorName ?? "";
		Command = command;
		Arguments = arguments ?? "";
		_targets = targets is null ? new List<string>() : targets.ToList();
		Outcome = outcome ?? "";
		Message = message ?? "";
	}

	/// <summary>
	/// A new entry. Free text (actor name, arguments, the reply) is made to fit: control characters become spaces and
	/// overlong text is cut with "…". Targets that aren't Steam IDs are left out. Throws when the id, time, actor or
	/// command is invalid: those come from Superuser itself, not from players.
	/// </summary>
	public static SuperuserAuditEntry Create( string id, SuperuserAuditStage stage, long time, string actor, string actorName, string command,
		string arguments, List<string> targets, string outcome, string message )
	{
		var valid = new List<string>();
		if ( targets is not null )
			foreach ( var target in targets )
				if ( SuperuserSteamId.IsValid( target ) && !valid.Contains( target ) && valid.Count < MaximumTargets ) valid.Add( target );
		return Checked( new SuperuserAuditEntry( id, stage, time, actor, Fit( actorName, MaximumNameLength ), command,
			Fit( arguments, MaximumArgumentsLength ), valid, outcome, Fit( message, SuperuserModerationRecord.MaximumReasonLength ) ) );
	}

	/// <summary>An entry exactly as stored; throws when anything in it is invalid.</summary>
	public static SuperuserAuditEntry Restore( string id, SuperuserAuditStage stage, long time, string actor, string actorName, string command,
		string arguments, List<string> targets, string outcome, string message )
		=> Checked( new SuperuserAuditEntry( id, stage, time, actor, actorName, command, arguments, targets, outcome, message ) );

	static SuperuserAuditEntry Checked( SuperuserAuditEntry entry )
	{
		var problem = entry.Problem();
		if ( problem is not null ) throw new Exception( problem );
		return entry;
	}

	/// <summary>Null when well formed, else what is wrong.</summary>
	public string Problem()
	{
		if ( !SuperuserModerationRecord.IsId( Id ) ) return "The entry id is missing or malformed.";
		if ( Time <= 0 || Time > SuperuserUtc.MaximumSeconds ) return "The time is out of range.";
		if ( Actor != SuperuserRankResolver.Console && !SuperuserSteamId.IsValid( Actor ) ) return "The actor isn't a valid Steam ID.";
		if ( !IsText( ActorName, MaximumNameLength ) ) return "The actor name is too long or has control characters.";
		if ( !SuperuserKey.IsValid( Command ) ) return "The command isn't a lowercase key.";
		if ( !IsText( Arguments, MaximumArgumentsLength ) ) return "The arguments are too long or have control characters.";
		if ( _targets.Count > MaximumTargets ) return $"More than {MaximumTargets} targets.";
		foreach ( var target in _targets )
			if ( !SuperuserSteamId.IsValid( target ) ) return $"Target '{target}' isn't a valid Steam ID.";
		if ( Stage == SuperuserAuditStage.Intent && Outcome != "" ) return "An intent has no outcome yet.";
		if ( Stage == SuperuserAuditStage.Outcome && (Outcome == "" || !Outcomes.Split( ',' ).Contains( Outcome )) ) return $"Unknown outcome '{Outcome}'.";
		return IsText( Message, SuperuserModerationRecord.MaximumReasonLength ) ? null : "The message is too long or has control characters.";
	}

	/// <summary>Free text fitted to <c>maximumLength</c> as <see cref="Create"/> fits it (for refusals, shorter than an entry allows).</summary>
	public static string Brief( string text, int maximumLength ) => Fit( text, maximumLength );

	// Control characters become spaces; past the limit the text is cut and ends with "…"
	static string Fit( string text, int maximumLength )
	{
		if ( string.IsNullOrEmpty( text ) ) return "";
		var fitted = new StringBuilder();
		var length = Math.Min( text.Length, maximumLength );
		for ( var i = 0; i < length; i++ ) fitted.Append( char.IsControl( text[i] ) ? ' ' : text[i] );
		if ( text.Length <= maximumLength ) return fitted.ToString();
		return fitted.ToString().Substring( 0, maximumLength - 1 ) + "…";
	}

	static bool IsText( string text, int maximumLength )
	{
		if ( text.Length > maximumLength ) return false;
		foreach ( var character in text )
			if ( char.IsControl( character ) ) return false;
		return true;
	}
}
