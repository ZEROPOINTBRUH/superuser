/// <summary>
/// Identifiers for ban-evasion matching that never store an address: an IP address or its subnet (IPv4 /24, IPv6
/// /48) is hashed with SHA-256 together with the server's own salt (<see cref="SuperuserEvasionIdentities.Salt"/>), so
/// the hashes mean nothing on another server. Hashes, salts and client tokens are 32 lowercase hex digits.
/// </summary>
public static class SuperuserNetworkHash
{
	public const int HexLength = 32;
	const int MaximumAddressLength = 64;

	/// <summary>A new random salt (made once per server) or client token (made once per client machine).</summary>
	public static string NewRandom() => Guid.NewGuid().ToString( "N" );

	/// <summary>Is this a salt, token or hash: exactly 32 lowercase hex digits?</summary>
	public static bool IsHex( string text )
	{
		if ( text is null || text.Length != HexLength ) return false;
		foreach ( var character in text )
			if ( !((character >= '0' && character <= '9') || (character >= 'a' && character <= 'f')) ) return false;
		return true;
	}

	/// <summary>The salted hash of an address or subnet text; empty when either is missing.</summary>
	public static string Hash( string salt, string text )
	{
		if ( !IsHex( salt ) || string.IsNullOrEmpty( text ) ) return "";
		return SuperuserSha256.Hex( salt + "|" + text ).Substring( 0, HexLength );
	}

	/// <summary>
	/// The address in one canonical form ("1.2.3.4"; IPv6 as eight lowercase hextets, an IPv4-mapped one as IPv4), from
	/// what the connection reports, with or without a port ("1.2.3.4:27015", "[2001:db8::1]:27015"). Empty when it
	/// isn't an IP address (a Steam relay, a local game).
	/// </summary>
	public static string Address( string text )
	{
		if ( string.IsNullOrEmpty( text ) || text.Length > MaximumAddressLength ) return "";
		var host = text;
		if ( host.StartsWith( "[" ) )
		{
			var end = host.IndexOf( ']' );
			if ( end < 0 ) return "";
			host = host.Substring( 1, end - 1 );
		}
		else if ( host.IndexOf( ':' ) >= 0 && host.IndexOf( ':' ) == host.LastIndexOf( ':' ) ) host = host.Substring( 0, host.IndexOf( ':' ) );

		if ( host.IndexOf( ':' ) < 0 ) return Ipv4( host );
		var words = Ipv6( host );
		if ( words is null ) return "";
		if ( IsMapped( words ) ) return $"{words[6] >> 8}.{words[6] & 255}.{words[7] >> 8}.{words[7] & 255}";
		var parts = new List<string>();
		foreach ( var word in words ) parts.Add( word.ToString( "x" ) );
		return string.Join( ":", parts );
	}

	/// <summary>
	/// Whether a canonical address (<see cref="Address"/>) can tell players apart: false for loopback, private
	/// (10/8, 172.16/12, 192.168/16), link-local (169.254/16, fe80::/10), carrier-grade NAT (100.64/10), "this network"
	/// (0/8), unique-local (fc00::/7) and the unspecified address, which many unrelated players share.
	/// </summary>
	public static bool IsPublic( string address )
	{
		if ( string.IsNullOrEmpty( address ) ) return false;
		if ( address.IndexOf( ':' ) < 0 )
		{
			var bytes = address.Split( '.' );
			if ( bytes.Length != 4 ) return false;
			var a = Number( bytes[0], 10, 3 );
			var b = Number( bytes[1], 10, 3 );
			if ( a < 0 || b < 0 || a > 255 || b > 255 ) return false;
			if ( a == 0 || a == 10 || a == 127 ) return false;
			if ( (a == 172 && b >= 16 && b <= 31) || (a == 192 && b == 168) || (a == 169 && b == 254) || (a == 100 && b >= 64 && b <= 127) ) return false;
			return true;
		}

		var first = Number( address.Substring( 0, address.IndexOf( ':' ) ), 16, 4 );
		if ( first < 0 ) return false;
		if ( address == "0:0:0:0:0:0:0:0" || address == "0:0:0:0:0:0:0:1" ) return false;
		return (first & 0xfe00) != 0xfc00 && (first & 0xffc0) != 0xfe80;
	}

	/// <summary>The network a canonical address is in: "1.2.3.0/24", or the first three IPv6 hextets "2001:db8:0::/48".</summary>
	public static string Subnet( string address )
	{
		if ( string.IsNullOrEmpty( address ) ) return "";
		if ( address.IndexOf( ':' ) < 0 ) return address.Substring( 0, address.LastIndexOf( '.' ) ) + ".0/24";
		var parts = address.Split( ':' );
		return $"{parts[0]}:{parts[1]}:{parts[2]}::/48";
	}

	static string Ipv4( string host )
	{
		var parts = host.Split( '.' );
		if ( parts.Length != 4 ) return "";
		var numbers = new List<string>();
		foreach ( var part in parts )
		{
			var value = Number( part, 10, 3 );
			if ( value < 0 || value > 255 ) return "";
			numbers.Add( value.ToString() );
		}

		return string.Join( ".", numbers );
	}

	// Eight 16-bit words, with "::" expanded and an IPv4 tail read as two words; null when malformed
	static int[] Ipv6( string host )
	{
		var tail = host.LastIndexOf( ':' );
		if ( host.IndexOf( '.' ) > tail )
		{
			var v4 = Ipv4( host.Substring( tail + 1 ) );
			if ( v4 == "" ) return null;
			var bytes = v4.Split( '.' );
			var high = Number( bytes[0], 10, 3 ) * 256 + Number( bytes[1], 10, 3 );
			var low = Number( bytes[2], 10, 3 ) * 256 + Number( bytes[3], 10, 3 );
			host = host.Substring( 0, tail + 1 ) + high.ToString( "x" ) + ":" + low.ToString( "x" );
		}

		var gap = host.IndexOf( "::" );
		if ( gap >= 0 && host.LastIndexOf( "::" ) != gap ) return null;
		var head = gap < 0 ? host : host.Substring( 0, gap );
		var rest = gap < 0 ? "" : host.Substring( gap + 2 );
		var front = head == "" ? new string[0] : head.Split( ':' );
		var back = rest == "" ? new string[0] : rest.Split( ':' );
		if ( front.Length + back.Length > (gap < 0 ? 8 : 7) || (gap < 0 && front.Length != 8) ) return null;

		var words = new int[8];
		for ( var i = 0; i < front.Length; i++ ) words[i] = Number( front[i], 16, 4 );
		for ( var i = 0; i < back.Length; i++ ) words[8 - back.Length + i] = Number( back[i], 16, 4 );
		foreach ( var word in words )
			if ( word < 0 ) return null;
		return words;
	}

	static bool IsMapped( int[] words ) => words[0] == 0 && words[1] == 0 && words[2] == 0 && words[3] == 0 && words[4] == 0 && words[5] == 0xffff;

	// A number of 1 to `digits` digits in this base; -1 when it isn't one
	static int Number( string text, int numberBase, int digits )
	{
		if ( text.Length == 0 || text.Length > digits ) return -1;
		var value = 0;
		foreach ( var raw in text )
		{
			var character = char.ToLowerInvariant( raw );
			var digit = character >= '0' && character <= '9' ? character - '0' : character >= 'a' && character <= 'f' ? character - 'a' + 10 : 99;
			if ( digit >= numberBase ) return -1;
			value = value * numberBase + digit;
		}

		return value;
	}
}
