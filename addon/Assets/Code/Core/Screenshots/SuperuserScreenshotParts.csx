/// <summary>
/// An image arriving as base64 text in numbered parts (a player's machine to the host, the host to a staff member),
/// checked part by part: the request's key (a nonce the host made, or the screenshot's id), the same part count every
/// time, parts strictly in order, each full but the last, the total within <see cref="SuperuserScreenshotLimits"/>,
/// and no character that could break out of the JSON string it is decoded from. The decode itself checks the rest.
/// </summary>
public sealed class SuperuserScreenshotParts
{
	List<string> _parts = new List<string>();

	public SuperuserScreenshotParts( string key, double started )
	{
		if ( string.IsNullOrEmpty( key ) ) throw new Exception( "Screenshot parts need a key." );
		Key = key;
		Started = started;
	}

	/// <summary>The nonce or id every part must carry.</summary>
	public string Key { get; private set; }

	/// <summary>When the request was made (seconds, the caller's clock).</summary>
	public double Started { get; private set; }

	/// <summary>How many parts the sender announced; 0 until the first arrives.</summary>
	public int Expected { get; private set; }

	public int Received => _parts.Count;

	public int Characters { get; private set; }

	public bool IsComplete => Expected > 0 && _parts.Count == Expected;

	/// <summary>Takes part <c>index</c> of <c>count</c>. Null when accepted; else what was wrong (nothing kept).</summary>
	public string Accept( string key, int index, int count, string text )
	{
		if ( key != Key ) return "a part for another request";
		if ( IsComplete ) return "a part after the last";
		if ( count < 1 || count > SuperuserScreenshotLimits.MaximumParts ) return $"{count} parts (1-{SuperuserScreenshotLimits.MaximumParts} allowed)";
		if ( Expected != 0 && count != Expected ) return $"{count} parts after {Expected} were announced";
		if ( index != _parts.Count ) return $"part {index + 1} when part {_parts.Count + 1} was due";
		if ( text is null || text.Length == 0 || text.Length > SuperuserScreenshotLimits.PartCharacters ) return "a part of the wrong size";
		if ( index < count - 1 && text.Length != SuperuserScreenshotLimits.PartCharacters ) return "a short part before the last";
		if ( Characters + text.Length > SuperuserScreenshotLimits.MaximumCharacters ) return $"more than {SuperuserScreenshotLimits.MaximumCharacters} characters";
		if ( text.IndexOf( '"' ) >= 0 || text.IndexOf( '\\' ) >= 0 ) return "characters that aren't base64";
		Expected = count;
		_parts.Add( text );
		Characters += text.Length;
		return null;
	}

	/// <summary>Whether the sender ran out of time at <c>now</c> (same clock as <see cref="Started"/>).</summary>
	public bool Expired( double now, double seconds ) => now - Started > seconds;

	/// <summary>The whole text (only once complete).</summary>
	public string Text()
	{
		if ( !IsComplete ) throw new Exception( "The screenshot hasn't fully arrived." );
		return string.Concat( _parts );
	}

	/// <summary>Cuts base64 text into the parts it travels in; empty for text that is empty or too long.</summary>
	public static List<string> Split( string text )
	{
		var parts = new List<string>();
		if ( string.IsNullOrEmpty( text ) || text.Length > SuperuserScreenshotLimits.MaximumCharacters ) return parts;
		for ( var at = 0; at < text.Length && parts.Count < SuperuserScreenshotLimits.MaximumParts; at += SuperuserScreenshotLimits.PartCharacters )
			parts.Add( text.Substring( at, Math.Min( SuperuserScreenshotLimits.PartCharacters, text.Length - at ) ) );
		return parts;
	}
}
