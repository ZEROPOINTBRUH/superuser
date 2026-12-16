/// <summary>
/// A module command being run: who asked, its parsed arguments, the replies the module gives, whether it refused
/// (with an audit outcome other than success) and the command lines that would undo it.
/// </summary>
public sealed class SuperuserInvocation
{
	public const int MaximumReplies = 40;
	public const int MaximumUndoLines = 8;
	public const int MaximumUndoLength = 512;
	public const int MaximumTargets = 8;

	/// <summary>The player who ran it; null for the server console.</summary>
	public Connection Caller { get; private set; }

	public SuperuserArguments Arguments { get; private set; }

	/// <summary>Optional private listing for the caller's UI, alongside the plain console reply.</summary>
	public JsonObject Listing { get; set; }

	/// <summary>"" while it hasn't refused; else an audit outcome other than success (nochange, invalid, failed, ...).</summary>
	public string Refusal { get; private set; } = "";

	/// <summary>Why it refused, in plain words; "" while it hasn't.</summary>
	public string Reason { get; private set; } = "";

	List<string> _replies = new List<string>();
	List<string> _undo = new List<string>();
	List<string> _targets;

	public SuperuserInvocation( Connection caller, SuperuserArguments arguments, List<string> targets )
	{
		Caller = caller;
		Arguments = arguments;
		_targets = targets;
	}

	/// <summary>
	/// A player the command acted on that no player argument names (e.g. a Steam ID read from a text argument): the
	/// outcome's audit entry lists them, so the player's history shows it. Invalid Steam IDs and repeats are ignored.
	/// </summary>
	public void Target( string steamId )
	{
		if ( _targets is null || !SuperuserSteamId.IsValid( steamId ) || _targets.Contains( steamId ) || _targets.Count >= MaximumTargets ) return;
		_targets.Add( steamId );
	}

	public void Reply( string text )
	{
		if ( text is not null && _replies.Count < MaximumReplies ) _replies.Add( text );
	}

	/// <summary>
	/// The command didn't do what was asked: <c>outcome</c> is one of the audit outcomes other than success (anything
	/// else counts as failed, logged), <c>text</c> says why. The first refusal counts.
	/// </summary>
	public void Refuse( string outcome, string text )
	{
		var known = outcome is not null && outcome != "success" && SuperuserAuditEntry.Outcomes.Split( ',' ).Contains( outcome );
		if ( !known ) Log.Warning( $"Superuser: a module refused with the outcome '{outcome}', which isn't one; recorded as failed." );
		if ( Refusal != "" ) return;
		Refusal = known ? outcome : "failed";
		Reason = string.IsNullOrWhiteSpace( text ) ? "Command failed." : text;
	}

	/// <summary>
	/// A command line that undoes what the command did (without its / prefix). Lines that are empty, too long, more than
	/// one line, past the limit, or that the command line reader refuses are logged and dropped.
	/// </summary>
	public void Undo( string line )
	{
		var text = (line ?? "").Trim();
		var problem = text == "" || text.Length > MaximumUndoLength || text.Contains( "\n" ) || _undo.Count >= MaximumUndoLines
			? $"empty, over {MaximumUndoLength} characters, several lines, or more than {MaximumUndoLines}"
			: SuperuserTokenizer.Tokenize( text ).Error;
		if ( problem is not null )
		{
			Log.Warning( $"Superuser: an undo line was dropped ({problem})." );
			return;
		}

		_undo.Add( text );
	}

	/// <summary>The answer's text: the replies, then the refusal's reason (never cut by the reply limit).</summary>
	public string Replies()
	{
		var text = string.Join( "\n", _replies );
		if ( Reason == "" ) return text;
		return text == "" ? Reason : text + "\n" + Reason;
	}

	/// <summary>The undo lines, '\n' between them; "" for none (always none once it refused).</summary>
	public string UndoLines() => Refusal != "" ? "" : string.Join( "\n", _undo );
}
