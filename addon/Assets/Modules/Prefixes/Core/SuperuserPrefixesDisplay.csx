/// <summary>
/// What this machine was told to draw (<see cref="SuperuserPrefixesFormat.ReadDisplay"/>): the display settings, the
/// prefixes worn by players online and who wears which. <see cref="Version"/> goes up on every change. Engine-free.
/// </summary>
public sealed class SuperuserPrefixesDisplay
{
	public const int MostPlayers = 256;

	Dictionary<string, SuperuserPrefix> _prefixes = new Dictionary<string, SuperuserPrefix>();
	Dictionary<string, string> _players = new Dictionary<string, string>();

	public SuperuserPrefixesSettings Settings { get; private set; } = new SuperuserPrefixesSettings();

	/// <summary>The first prefix left out because it couldn't be read, or "".</summary>
	public string Problem { get; private set; } = "";

	public int Version { get; private set; }

	public void Take( SuperuserPrefixesSettings settings, Dictionary<string, SuperuserPrefix> prefixes, Dictionary<string, string> players, string problem )
	{
		Settings = settings;
		_prefixes = prefixes;
		_players = players;
		Problem = problem ?? "";
		Version++;
	}

	/// <summary>The prefix the player with this Steam ID wears, or null.</summary>
	public SuperuserPrefix Of( string steamId )
	{
		if ( steamId is null || !_players.ContainsKey( steamId ) ) return null;
		var id = _players[steamId];
		return _prefixes.ContainsKey( id ) ? _prefixes[id] : null;
	}

	/// <summary>The Steam IDs of players who wear a prefix (a copy).</summary>
	public List<string> Wearers() => _players.Keys.ToList();
}
