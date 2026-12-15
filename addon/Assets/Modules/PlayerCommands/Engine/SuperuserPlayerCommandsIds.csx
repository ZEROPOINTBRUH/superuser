/// <summary>
/// Steam IDs as text, made once per connection and kept (the hold checks run ten times a second and spectating every
/// frame, and <c>SteamId.ToString()</c> allocates each time). One per World and one per machine.
/// </summary>
public sealed class SuperuserPlayerCommandsIds
{
	const int MaximumKept = 256;

	Dictionary<Guid, string> _ids = new Dictionary<Guid, string>();

	/// <summary>The connection's Steam ID as text ("" for none).</summary>
	public string Id( Connection connection )
	{
		if ( connection is null ) return "";
		if ( _ids.ContainsKey( connection.Id ) ) return _ids[connection.Id];
		if ( _ids.Count >= MaximumKept ) _ids.Clear();
		var id = connection.SteamId.ToString();
		_ids[connection.Id] = id;
		return id;
	}

	/// <summary>The online connection with this Steam ID, or null.</summary>
	public Connection Find( string steamId )
	{
		foreach ( var connection in Connection.All )
			if ( Id( connection ) == steamId ) return connection;
		return null;
	}
}
