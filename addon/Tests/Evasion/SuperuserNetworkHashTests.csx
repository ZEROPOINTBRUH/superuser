/// <summary>Addresses hash the same however the connection writes them, differ per server salt, and SHA-256 is right.</summary>
public static class SuperuserNetworkHashTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		Check( failures, "SHA-256 test vectors", SuperuserSha256.Hex( "abc" ) == "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad"
			&& SuperuserSha256.Hex( "" ) == "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855"
			&& SuperuserSha256.Hex( "abcdbcdecdefdefgefghfghighijhijkijkljklmklmnlmnomnopnopq" ) == "248d6a61d20638b8e5c026930c3e6039a33ce45964ff2167f6ecedd419db06c1" );

		Check( failures, "IPv4 with or without a port, and IPv4-mapped IPv6, are one address",
			SuperuserNetworkHash.Address( "1.2.3.4:27015" ) == "1.2.3.4" && SuperuserNetworkHash.Address( "[::ffff:1.2.3.4]:27015" ) == "1.2.3.4"
			&& SuperuserNetworkHash.Address( "::FFFF:0102:0304" ) == "1.2.3.4" );
		Check( failures, "IPv6 in one form", SuperuserNetworkHash.Address( "[2001:DB8::1]:27015" ) == "2001:db8:0:0:0:0:0:1"
			&& SuperuserNetworkHash.Address( "2001:0db8:0:0:0:0:0:1" ) == "2001:db8:0:0:0:0:0:1" );
		Check( failures, "shared private and local ranges aren't matched", !SuperuserNetworkHash.IsPublic( "127.0.0.1" ) && !SuperuserNetworkHash.IsPublic( "10.1.2.3" )
			&& !SuperuserNetworkHash.IsPublic( "172.31.0.1" ) && SuperuserNetworkHash.IsPublic( "172.32.0.1" ) && !SuperuserNetworkHash.IsPublic( "192.168.1.5" )
			&& !SuperuserNetworkHash.IsPublic( "169.254.0.1" ) && !SuperuserNetworkHash.IsPublic( "100.64.0.1" ) && SuperuserNetworkHash.IsPublic( "100.128.0.1" )
			&& !SuperuserNetworkHash.IsPublic( SuperuserNetworkHash.Address( "::1" ) ) && !SuperuserNetworkHash.IsPublic( SuperuserNetworkHash.Address( "fd00::1" ) )
			&& !SuperuserNetworkHash.IsPublic( SuperuserNetworkHash.Address( "fe80::1" ) ) && SuperuserNetworkHash.IsPublic( SuperuserNetworkHash.Address( "2001:db8::1" ) )
			&& SuperuserNetworkHash.IsPublic( "8.8.8.8" ) );
		Check( failures, "anything else is no address", SuperuserNetworkHash.Address( "steamid:76561199000000001" ) == ""
			&& SuperuserNetworkHash.Address( "256.1.1.1" ) == "" && SuperuserNetworkHash.Address( "1::2::3" ) == "" && SuperuserNetworkHash.Address( "1.2.3" ) == "" );
		Check( failures, "IsPublic rejects malformed and non-IP strings", !SuperuserNetworkHash.IsPublic( "steamid:76561199000000001" )
			&& !SuperuserNetworkHash.IsPublic( "1.2" ) && !SuperuserNetworkHash.IsPublic( "999.1.1.1" ) && !SuperuserNetworkHash.IsPublic( "not:an:ip" )
			&& SuperuserNetworkHash.IsPublic( "203.0.113.7" ) && SuperuserNetworkHash.IsPublic( "2001:db8:0:0:0:0:0:1" ) );
		Check( failures, "subnets", SuperuserNetworkHash.Subnet( "1.2.3.4" ) == "1.2.3.0/24" && SuperuserNetworkHash.Subnet( "2001:db8:0:0:0:0:0:1" ) == "2001:db8:0::/48" );

		var salt = SuperuserNetworkHash.NewRandom();
		var other = SuperuserNetworkHash.NewRandom();
		var hash = SuperuserNetworkHash.Hash( salt, "1.2.3.4" );
		Check( failures, "salted hashes match on one server only", SuperuserNetworkHash.IsHex( hash ) && hash == SuperuserNetworkHash.Hash( salt, "1.2.3.4" )
			&& hash != SuperuserNetworkHash.Hash( other, "1.2.3.4" ) && SuperuserNetworkHash.Hash( salt, "" ) == "" );
		return failures;
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "NetworkHash: " + what );
	}
}
