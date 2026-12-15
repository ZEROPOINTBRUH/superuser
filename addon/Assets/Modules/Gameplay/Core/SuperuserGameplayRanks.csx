/// <summary>
/// The online players' ranks as every machine hears them from the host ({"players":[{"steamId","rank","immunity"}]}),
/// read again only when the text changes. An unknown or unreadable player counts as immunity 0, rank "".
/// </summary>
public sealed class SuperuserGameplayRanks
{
	public const int MaximumPlayers = 256;
	const int MaximumIdLength = 32;
	const int MaximumRankLength = 64;

	string _source;
	Dictionary<string, int> _immunity = new Dictionary<string, int>();
	Dictionary<string, string> _rank = new Dictionary<string, string>();

	/// <summary>Takes the host's latest text; null when it was read (or unchanged), else why it couldn't be.</summary>
	public string Read( string json )
	{
		var text = json ?? "";
		if ( text == _source ) return null;
		_source = text;
		_immunity = new Dictionary<string, int>();
		_rank = new Dictionary<string, string>();
		if ( text == "" ) return null;
		try
		{
			var players = SuperuserJson.Array( SuperuserJson.Parse( text ), "players", MaximumPlayers, "ranks" );
			for ( var i = 0; i < players.Count; i++ )
			{
				var player = SuperuserJson.Item( players, i, "ranks" );
				var id = SuperuserJson.Text( player, "steamId", MaximumIdLength, "ranks" );
				_immunity[id] = (int)Math.Clamp( SuperuserJson.Long( player, "immunity", "ranks" ), 0, int.MaxValue );
				_rank[id] = SuperuserJson.Text( player, "rank", MaximumRankLength, "ranks" );
			}
		}
		catch ( Exception e )
		{
			_immunity = new Dictionary<string, int>();
			_rank = new Dictionary<string, string>();
			return e.Message;
		}

		return null;
	}

	public int Immunity( string steamId ) => steamId is not null && _immunity.ContainsKey( steamId ) ? _immunity[steamId] : 0;

	public string Rank( string steamId ) => steamId is not null && _rank.ContainsKey( steamId ) ? _rank[steamId] : "";
}
