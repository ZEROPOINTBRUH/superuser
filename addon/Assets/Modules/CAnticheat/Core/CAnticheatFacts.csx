/// <summary>
/// The figures behind a flag, in the order they were added, for its evidence: a list of [label, value] pairs
/// ("origin off by (units)", 412). Built only when a check flags; at most <see cref="MostFacts"/>.
/// </summary>
public sealed class CAnticheatFacts
{
	public const int MostFacts = 16;
	const int MostLabel = 64;
	const int MostText = 128;

	JsonArray _pairs = new JsonArray();

	public CAnticheatFacts Add( string label, double value )
	{
		if ( _pairs.Count >= MostFacts ) return this;
		var pair = new JsonArray();
		pair.Add( JsonValue.Create( Cut( label, MostLabel ) ) );
		pair.Add( JsonValue.Create( double.IsFinite( value ) ? Math.Round( value * 10000.0 ) / 10000.0 : 0.0 ) );
		_pairs.Add( pair );
		return this;
	}

	public CAnticheatFacts Text( string label, string value )
	{
		if ( _pairs.Count >= MostFacts ) return this;
		var pair = new JsonArray();
		pair.Add( JsonValue.Create( Cut( label, MostLabel ) ) );
		pair.Add( JsonValue.Create( Cut( value, MostText ) ) );
		_pairs.Add( pair );
		return this;
	}

	/// <summary>The pairs as JSON text, for <c>FlagWith</c>.</summary>
	public string Json() => _pairs.ToJsonString();

	/// <summary>Reads pairs from a flag's evidence (bad entries are skipped): "label value · label value".</summary>
	public static string Line( JsonArray pairs )
	{
		if ( pairs is null ) return "";
		var parts = new List<string>();
		for ( int i = 0; i < pairs.Count && i < MostFacts; i++ )
		{
			var pair = pairs[i] as JsonArray;
			if ( pair is null || pair.Count != 2 || pair[0] is null || pair[1] is null ) continue;
			parts.Add( pair[0].ToString() + " " + pair[1].ToString() );
		}

		return string.Join( "  ·  ", parts );
	}

	/// <summary>Parses pairs given as JSON text (from a check); an empty list when it isn't one.</summary>
	public static JsonArray Parse( string text )
	{
		if ( string.IsNullOrEmpty( text ) ) return new JsonArray();
		try
		{
			var pairs = JsonNode.Parse( text ) as JsonArray;
			if ( pairs is null ) return new JsonArray();
			var kept = new JsonArray();
			for ( int i = 0; i < pairs.Count && i < MostFacts; i++ )
			{
				var pair = pairs[i] as JsonArray;
				if ( pair is null || pair.Count != 2 || pair[0] is not JsonValue || pair[1] is not JsonValue ) continue;
				var copy = new JsonArray();
				copy.Add( JsonValue.Create( Cut( pair[0].ToString(), MostLabel ) ) );
				copy.Add( JsonNode.Parse( pair[1].ToJsonString() ) );
				kept.Add( copy );
			}

			return kept;
		}
		catch ( Exception )
		{
			return new JsonArray();
		}
	}

	static string Cut( string text, int most )
	{
		text = text ?? "";
		return text.Length > most ? text.Substring( 0, most ) : text;
	}
}
