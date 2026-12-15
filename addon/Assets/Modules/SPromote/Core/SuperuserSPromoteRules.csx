/// <summary>
/// sPromote's rules: a rank to give once a player's total playtime reaches its threshold (minutes), one rule a rank,
/// kept smallest threshold first. Saved as {"schema":1,"rules":[{"rank","minutes"}]}. Engine-free.
/// </summary>
public sealed class SuperuserSPromoteRules
{
	public const int Schema = 1;
	public const int MostRules = 20;
	public const long LeastMinutes = 1L;
	public const long MostMinutes = 6000000L;
	const int MostRankLength = 64;

	List<string> _ranks = new List<string>();
	List<long> _minutes = new List<long>();

	public int Count => _ranks.Count;

	public string Rank( int index ) => _ranks[index];

	public long Minutes( int index ) => _minutes[index];

	/// <summary>The rule's index for a rank, or -1.</summary>
	public int IndexOf( string rank ) => _ranks.IndexOf( rank ?? "" );

	/// <summary>Adds or moves the rule for <paramref name="rank"/>; null when done, else why not.</summary>
	public string Set( string rank, long minutes )
	{
		if ( (rank ?? "") == "" || rank.Length > MostRankLength ) return "Name a rank.";
		if ( minutes < LeastMinutes || minutes > MostMinutes ) return "The time must be between 1 minute and 100,000 hours.";
		var at = IndexOf( rank );
		if ( at < 0 && _ranks.Count >= MostRules ) return $"At most {MostRules} rules.";
		for ( var i = 0; i < _ranks.Count; i++ )
			if ( i != at && _minutes[i] == minutes ) return $"{_ranks[i]} already has that time.";
		if ( at >= 0 )
		{
			_ranks.RemoveAt( at );
			_minutes.RemoveAt( at );
		}

		var place = 0;
		while ( place < _minutes.Count && _minutes[place] < minutes ) place++;
		_ranks.Insert( place, rank );
		_minutes.Insert( place, minutes );
		return null;
	}

	public bool Remove( string rank )
	{
		var at = IndexOf( rank );
		if ( at < 0 ) return false;
		_ranks.RemoveAt( at );
		_minutes.RemoveAt( at );
		return true;
	}

	/// <summary>The rule with the highest threshold at or under <paramref name="minutes"/>, or -1 when none is reached.</summary>
	public int Reached( long minutes )
	{
		var best = -1;
		for ( var i = 0; i < _minutes.Count && i < MostRules; i++ )
			if ( _minutes[i] <= minutes ) best = i;
		return best;
	}

	public string Write()
	{
		var rules = new JsonArray();
		for ( var i = 0; i < _ranks.Count; i++ )
		{
			var rule = new JsonObject();
			rule["rank"] = JsonValue.Create( _ranks[i] );
			rule["minutes"] = JsonValue.Create( _minutes[i] );
			rules.Add( rule );
		}

		var root = new JsonObject();
		root["schema"] = JsonValue.Create( Schema );
		root["rules"] = rules;
		return root.ToJsonString();
	}

	/// <summary>The rules from their saved text; throws on a wrong shape.</summary>
	public static SuperuserSPromoteRules Read( string text )
	{
		var where = "sPromote rules";
		var root = SuperuserJson.Parse( text );
		SuperuserJson.Fields( root, "schema,rules", where );
		if ( SuperuserJson.Long( root, "schema", where ) != (long)Schema ) throw new Exception( $"{where}: unknown schema." );
		var rules = new SuperuserSPromoteRules();
		var list = SuperuserJson.Array( root, "rules", MostRules, where );
		for ( var i = 0; i < list.Count; i++ )
		{
			var item = SuperuserJson.Item( list, i, where );
			SuperuserJson.Fields( item, "rank,minutes", where );
			var problem = rules.Set( SuperuserJson.Text( item, "rank", MostRankLength, where ), SuperuserJson.Long( item, "minutes", where ) );
			if ( problem is not null ) throw new Exception( $"{where}: {problem}" );
		}

		return rules;
	}

	/// <summary>"10h", "1h 30m", "45m": a threshold in words.</summary>
	public static string Words( long minutes )
	{
		if ( minutes < 60L ) return minutes + "m";
		var rest = minutes % 60L;
		return rest == 0L ? (minutes / 60L) + "h" : (minutes / 60L) + "h " + rest + "m";
	}
}
