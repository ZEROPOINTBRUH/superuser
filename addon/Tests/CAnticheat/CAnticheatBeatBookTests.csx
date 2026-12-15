/// <summary>Heartbeat answers: in time, late, forged, replayed, made up, cross-player, or from an earlier run.</summary>
public static class CAnticheatBeatBookTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var book = new CAnticheatBeatBook( "aaaa1111" );
		var nonce = book.Ask( "p1", 100, 112, "0badf00d" );
		var proof = CAnticheatProof.Of( nonce, 10.2, -5, 64 );
		Check( failures, "a proof binds the reported position", proof != CAnticheatProof.Of( nonce, 400, -5, 64 ) && proof.Length == CAnticheatProof.Length );
		Check( failures, "an answer with a wrong proof is forged", book.Answer( "p1", nonce, "0000000000000000", proof, 101 ) == CAnticheatBeatBook.Forged );
		Check( failures, "an answer in time with its proof is ok", book.Answer( "p1", nonce, proof, proof, 101 ) == CAnticheatBeatBook.Ok );
		Check( failures, "the same answer again is a replay", book.Answer( "p1", nonce, proof, proof, 102 ) == CAnticheatBeatBook.Replayed );
		Check( failures, "an earlier run's answer is ignored", book.Answer( "p1", "bbbb2222-1-0badf00d", proof, proof, 102 ) == CAnticheatBeatBook.Ignored );
		Check( failures, "a challenge number never given out is made up", book.Answer( "p1", "aaaa1111-99-0badf00d", proof, proof, 102 ) == CAnticheatBeatBook.Unknown );

		// Cross-player and forged nonces on a player who already has state are never silently Late
		var p2Nonce = book.Ask( "p2", 105, 117, "cafe0001" );
		var p2Proof = CAnticheatProof.Of( p2Nonce, 0, 0, 0 );
		Check( failures, "cross-player nonce with forged proof is forged, not late", book.Answer( "p2", nonce, "0000000000000000", proof, 106 ) == CAnticheatBeatBook.Forged );
		Check( failures, "cross-player nonce with valid proof is unknown, not late", book.Answer( "p2", nonce, proof, proof, 106 ) == CAnticheatBeatBook.Unknown );
		Check( failures, "p2 still answers its own challenge ok", book.Answer( "p2", p2Nonce, p2Proof, p2Proof, 107 ) == CAnticheatBeatBook.Ok );

		// Three challenges run out: three misses; the second answered after its time is late and stays a miss
		var late = "";
		var first = "";
		for ( int i = 0; i < 3; i++ )
		{
			var asked = book.Ask( "p1", 200 + i, 212 + i, "1234abcd" );
			if ( i == 0 ) first = asked;
			if ( i == 1 ) late = asked;
		}

		Check( failures, "nothing is missed before its time", book.Expire( "p1", 211 ) == 0 );
		Check( failures, "challenges past due are misses", book.Expire( "p1", 215 ) == 3 );
		var lateProof = CAnticheatProof.Of( late, 0, 0, 0 );
		Check( failures, "an answer after its time is late", book.Answer( "p1", late, lateProof, lateProof, 216 ) == CAnticheatBeatBook.Late && book.Misses( "p1" ) == 3 && book.Lates( "p1" ) == 1 );
		Check( failures, "another random part on a real number is made up", book.Answer( "p1", first.Substring( 0, first.LastIndexOf( '-' ) + 1 ) + "ffffffff", lateProof, lateProof, 216 ) == CAnticheatBeatBook.Unknown );
		var next = book.Ask( "p1", 220, 232, "00000001" );
		var nextProof = CAnticheatProof.Of( next, 0, 0, 0 );
		Check( failures, "an answer in time clears the misses", book.Answer( "p1", next, nextProof, nextProof, 221 ) == CAnticheatBeatBook.Ok && book.Misses( "p1" ) == 0 );
		Check( failures, "a challenge sent to another player isn't theirs to answer in time", book.Answer( "p3", next, nextProof, nextProof, 221 ) == CAnticheatBeatBook.Unknown );

		// Overflowing p1's Expired list allows a genuine old late answer for p1 with valid proof, still rejects forged proof and other players
		var overflow = new CAnticheatBeatBook( "cccc3333" );
		var oldest = overflow.Ask( "p1", 1, 10, "1111aaaa" );
		for ( int i = 0; i < CAnticheatBeatBook.MostKept + 2; i++ ) overflow.Ask( "p1", 2 + i, 11 + i, "2222bbbb" );
		overflow.Expire( "p1", 100 );
		overflow.Ask( "p2", 1, 10, "3333cccc" );
		var oldestProof = CAnticheatProof.Of( oldest, 1, 2, 3 );
		Check( failures, "evicted expired nonce with forged proof is forged", overflow.Answer( "p1", oldest, "deadbeefdeadbeef", oldestProof, 101 ) == CAnticheatBeatBook.Forged );
		Check( failures, "evicted expired nonce with valid proof is late for its owner", overflow.Answer( "p1", oldest, oldestProof, oldestProof, 101 ) == CAnticheatBeatBook.Late );
		Check( failures, "p1's evicted expired nonce is unknown for p2", overflow.Answer( "p2", oldest, oldestProof, oldestProof, 101 ) == CAnticheatBeatBook.Unknown );
		return failures;
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "CAnticheatBeatBook: " + what );
	}
}
