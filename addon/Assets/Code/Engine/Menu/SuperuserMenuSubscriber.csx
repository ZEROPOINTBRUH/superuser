/// <summary>
/// One staff member the host feeds: their connection, and what was last sent to them of each pushed part (access,
/// server, problems, activity, commands, modules, logs, versions), so only changes go out. A part counts as sent only
/// once its message went (<see cref="Commit"/>).
/// </summary>
public sealed class SuperuserMenuSubscriber
{
	const float ResetSeconds = 5f;

	public Connection Connection { get; private set; }
	public string Key { get; private set; }
	public string SteamId { get; private set; }

	Dictionary<string, string> _sent = new Dictionary<string, string>();
	List<string> _pendingParts = new List<string>();
	List<string> _pendingTexts = new List<string>();
	float _resetAt = -100f;
	bool _resetWanted;

	public SuperuserMenuSubscriber( Connection connection, string steamId )
	{
		Connection = connection;
		Key = connection.Id.ToString();
		SteamId = steamId;
	}

	/// <summary>Whether <paramref name="json"/> differs from what this subscriber last got for <paramref name="part"/>; kept pending until <see cref="Commit"/>.</summary>
	public bool Differs( string part, string json )
	{
		if ( _sent.ContainsKey( part ) && _sent[part] == json ) return false;
		_pendingParts.Add( part );
		_pendingTexts.Add( json );
		return true;
	}

	/// <summary>The message with the pending parts went out.</summary>
	public void Commit()
	{
		for ( var i = 0; i < _pendingParts.Count; i++ ) _sent[_pendingParts[i]] = _pendingTexts[i];
		Discard();
	}

	/// <summary>How many parts wait for <see cref="Commit"/> or <see cref="Discard"/>.</summary>
	public int PendingCount => _pendingParts.Count;

	/// <summary>Pending part <paramref name="index"/>'s name.</summary>
	public string PendingPart( int index ) => _pendingParts[index];

	/// <summary>Pending part <paramref name="index"/> as a message of its own ({"op":"state","part":…}).</summary>
	public string PendingMessage( int index ) => "{\"op\":\"state\",\"" + _pendingParts[index] + "\":" + _pendingTexts[index] + "}";

	/// <summary>Pending part <paramref name="index"/> went out on its own.</summary>
	public void CommitPending( int index )
	{
		_sent[_pendingParts[index]] = _pendingTexts[index];
	}

	/// <summary>The message didn't go: its parts stay unsent.</summary>
	public void Discard()
	{
		_pendingParts.Clear();
		_pendingTexts.Clear();
	}

	/// <summary>Everything goes out again (the client's menu was made again), at most once every few seconds: one asked for sooner waits until then.</summary>
	public void Reset()
	{
		_resetWanted = true;
	}

	/// <summary>Whether an asked-for reset may now be applied.</summary>
	public bool ResetDue( float now ) => _resetWanted && now - _resetAt >= ResetSeconds;

	/// <summary>Applies an asked-for reset once its time has come.</summary>
	public void ApplyReset( float now )
	{
		if ( !ResetDue( now ) ) return;
		_resetWanted = false;
		_resetAt = now;
		_sent.Clear();
	}
}
