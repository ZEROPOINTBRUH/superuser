/// <summary>Steam IDs as Superuser keeps them: canonical decimal text (SteamId can't become a number in scripts).</summary>
public static class SuperuserSteamId
{
	const string Largest = "18446744073709551615";

	/// <summary>True for a nonzero 64-bit decimal with no sign, spaces or leading zero.</summary>
	public static bool IsValid( string text )
	{
		if ( string.IsNullOrEmpty( text ) || text.Length > Largest.Length || text[0] == '0' ) return false;
		if ( !IsDigits( text ) ) return false;
		return text.Length < Largest.Length || string.CompareOrdinal( text, Largest ) <= 0;
	}

	/// <summary>True when every character is 0-9 (and there is at least one).</summary>
	public static bool IsDigits( string text )
	{
		if ( string.IsNullOrEmpty( text ) ) return false;
		foreach ( var character in text )
			if ( character < '0' || character > '9' ) return false;
		return true;
	}
}
