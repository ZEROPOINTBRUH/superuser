/// <summary>
/// The proof a player's machine puts on a heartbeat answer: a short hash of the host's challenge and what the answer
/// reports (the camera's position, whole units), so an answer can't be lifted onto another challenge or have its
/// report changed on the way. The same code runs on the host and the player's machine; it proves the answer came from
/// CAnticheat's own code path, not that the machine is honest.
/// </summary>
public static class CAnticheatProof
{
	public const int Length = 16;
	const int MostText = 256;

	/// <summary>16 lowercase hex digits for a challenge and a reported position (rounded to whole units).</summary>
	public static string Of( string nonce, double x, double y, double z )
	{
		var text = (nonce ?? "") + "|" + Whole( x ) + "|" + Whole( y ) + "|" + Whole( z );
		if ( text.Length > MostText ) text = text.Substring( 0, MostText );
		return Hash( text, 2166136261L ).ToString( "x8" ) + Hash( text, 3735928559L ).ToString( "x8" );
	}

	// A finite whole number as text (anything else is "0", so a NaN can't break the hash)
	static string Whole( double value ) => double.IsFinite( value ) && Math.Abs( value ) < 1e9 ? ((long)Math.Round( value )).ToString() : "0";

	// FNV-1a over UTF-16 units, 32 bits kept in a long so nothing overflows
	static long Hash( string text, long seed )
	{
		var hash = seed & 0xffffffffL;
		for ( int i = 0; i < text.Length; i++ )
		{
			hash ^= text[i];
			hash = (hash * 16777619L) & 0xffffffffL;
		}

		return hash;
	}
}
