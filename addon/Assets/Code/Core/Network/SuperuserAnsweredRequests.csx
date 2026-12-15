/// <summary>
/// The answers each connection's latest requests got, so a request sent again under its id (a client retrying after a
/// lost answer) runs once and gets the same answer, and another line under a used id is refused. Bounded per
/// connection and overall; forget a connection when it leaves.
/// </summary>
public sealed class SuperuserAnsweredRequests
{
	/// <summary>Requests remembered per connection, oldest forgotten first.</summary>
	public const int KeptPerConnection = 16;

	/// <summary>Connections remembered; past it everything is forgotten (a replay then runs again, nothing worse).</summary>
	public const int MaximumConnections = 1024;

	Dictionary<string, List<string>> _ids = new Dictionary<string, List<string>>();
	Dictionary<string, List<string>> _lines = new Dictionary<string, List<string>>();
	Dictionary<string, List<string>> _answers = new Dictionary<string, List<string>>();

	/// <summary>Whether the connection <c>key</c> already sent a request with this id.</summary>
	public bool Seen( string key, string id ) => _ids.ContainsKey( key ) && _ids[key].Contains( id );

	/// <summary>The answer the request with this id got, when it carried the same line; null when the line differs.</summary>
	public string AnswerFor( string key, string id, string line )
	{
		if ( !Seen( key, id ) ) return null;
		var index = _ids[key].IndexOf( id );
		return _lines[key][index] == line ? _answers[key][index] : null;
	}

	public void Remember( string key, string id, string line, string answer )
	{
		if ( !_ids.ContainsKey( key ) )
		{
			if ( _ids.Count >= MaximumConnections ) Clear();
			_ids[key] = new List<string>();
			_lines[key] = new List<string>();
			_answers[key] = new List<string>();
		}

		_ids[key].Add( id );
		_lines[key].Add( line );
		_answers[key].Add( answer );
		if ( _ids[key].Count <= KeptPerConnection ) return;
		_ids[key].RemoveAt( 0 );
		_lines[key].RemoveAt( 0 );
		_answers[key].RemoveAt( 0 );
	}

	public void Forget( string key )
	{
		_ids.Remove( key );
		_lines.Remove( key );
		_answers.Remove( key );
	}

	void Clear()
	{
		_ids.Clear();
		_lines.Clear();
		_answers.Clear();
	}
}
