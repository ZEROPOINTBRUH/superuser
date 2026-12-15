/// <summary>
/// Screenshot parts from a player's machine (a hostile one may send anything), the kept-screenshot caps and the
/// record file's schema check.
/// </summary>
public static class SuperuserScreenshotTests
{
	const string Player = "76561199000000004";
	const string Staff = "76561199000000003";

	public static List<string> Run()
	{
		var failures = new List<string>();
		Parts( failures );
		Shelf( failures );
		Records( failures );
		Jpeg( failures );
		Reasons( failures );
		return failures;
	}

	static void Parts( List<string> failures )
	{
		var full = new string( 'A', SuperuserScreenshotLimits.PartCharacters );
		var parts = new SuperuserScreenshotParts( "nonce", 10 );
		Check( failures, "another request's nonce is refused", parts.Accept( "other", 0, 2, full ) is not null && parts.Received == 0 );
		Check( failures, "parts arrive in order only", parts.Accept( "nonce", 1, 2, "AAAA" ) is not null );
		Check( failures, "a short part before the last is refused", parts.Accept( "nonce", 0, 2, "AAAA" ) is not null );
		Check( failures, "the first part is taken", parts.Accept( "nonce", 0, 2, full ) is null && !parts.IsComplete );
		Check( failures, "the count can't change", parts.Accept( "nonce", 1, 3, "AAAA" ) is not null );
		Check( failures, "a quote can't break out of the JSON string", parts.Accept( "nonce", 1, 2, "AA\"A" ) is not null );
		Check( failures, "the last part completes it", parts.Accept( "nonce", 1, 2, "AAAA" ) is null && parts.IsComplete
			&& parts.Text().Length == SuperuserScreenshotLimits.PartCharacters + 4 );
		Check( failures, "nothing after the last", parts.Accept( "nonce", 2, 2, "AAAA" ) is not null );
		Check( failures, "too many parts are refused", new SuperuserScreenshotParts( "n", 0 ).Accept( "n", 0, SuperuserScreenshotLimits.MaximumParts + 1, full ) is not null );
		Check( failures, "the answer time runs out", parts.Expired( 10 + SuperuserScreenshotLimits.AnswerSeconds + 1, SuperuserScreenshotLimits.AnswerSeconds )
			&& !parts.Expired( 11, SuperuserScreenshotLimits.AnswerSeconds ) );
		var split = SuperuserScreenshotParts.Split( new string( 'B', SuperuserScreenshotLimits.PartCharacters * 2 + 7 ) );
		var whole = new SuperuserScreenshotParts( "k", 0 );
		var accepted = true;
		for ( var i = 0; i < split.Count; i++ ) accepted &= whole.Accept( "k", i, split.Count, split[i] ) is null;
		Check( failures, "what Split cuts is accepted whole", split.Count == 3 && accepted && whole.IsComplete );
		Check( failures, "an image over the cap isn't split", SuperuserScreenshotParts.Split( new string( 'B', SuperuserScreenshotLimits.MaximumCharacters + 1 ) ).Count == 0 );
	}

	static void Shelf( List<string> failures )
	{
		var shelf = new SuperuserScreenshotShelf();
		var dropped = new List<string>();
		for ( var i = 0; i < SuperuserScreenshotLimits.MaximumKept + 3; i++ ) dropped.AddRange( shelf.Add( Ok( 1000 + i, "a" + i, 100 ) ) );
		Check( failures, "past the count cap the oldest go", shelf.Count == SuperuserScreenshotLimits.MaximumKept && dropped.Count == 3
			&& dropped[0] == "1000-a0" && dropped[2] == "1002-a2" );
		var big = new SuperuserScreenshotShelf();
		var large = (int)(SuperuserScreenshotLimits.MaximumKeptCharacters / 3) + 1;
		big.Add( Ok( 10, "x", Math.Min( large, SuperuserScreenshotLimits.MaximumCharacters ) ) );
		var gone = new List<string>();
		for ( var i = 0; i < 70; i++ ) gone.AddRange( big.Add( Ok( 20 + i, "y" + i, SuperuserScreenshotLimits.MaximumCharacters ) ) );
		Check( failures, "past the size cap the oldest go", big.Characters <= SuperuserScreenshotLimits.MaximumKeptCharacters && gone.Count > 0 && gone[0] == "10-x" );
		Check( failures, "a late record (an older time) is kept; the oldest other one goes", shelf.Add( Ok( 5, "old", 100 ) ).Count == 1 && shelf.Find( "5-old" ) is not null );
		var newest = shelf.Newest( "" );
		Check( failures, "listed newest first", newest.Count == SuperuserScreenshotLimits.MaximumKept && newest[0].Id == "1202-a202" );
	}

	static void Records( List<string> failures )
	{
		var record = SuperuserScreenshotRecord.Create( "1700000000-abc123", 1700000000, Player, "Maggie", SuperuserRankResolver.Console, "Module",
			"aim flag", SuperuserScreenshotRecord.NoAnswer, "", 0, 0, 0, 0, 0 );
		var back = SuperuserScreenshotRecord.Read( SuperuserJson.Parse( record.Write() ) );
		Check( failures, "a record reads back", back.Id == record.Id && back.Status == SuperuserScreenshotRecord.NoAnswer && back.Taker == SuperuserRankResolver.Console );
		Check( failures, "an unknown schema is refused", Throws( record.Write().Replace( "\"schema\":1", "\"schema\":2" ) ) );
		Check( failures, "ids are safe as file names", SuperuserScreenshotRecord.IsId( SuperuserScreenshotRecord.NewId( 1700000000, "AB-cd-12" ) )
			&& !SuperuserScreenshotRecord.IsId( "1700000000-../x" ) && !SuperuserScreenshotRecord.IsId( "x-1" ) );
	}

	// A header refused before any decoder runs: forged sizes, cut-short files, other formats
	static void Jpeg( List<string> failures )
	{
		var forged = Forged( 16000, 16000, false );
		Check( failures, "the forged 296-byte 16000x16000 JPEG is refused", forged.Length == 296
			&& SuperuserScreenshotJpeg.Problem( forged, 1280, 720 ) is not null && SuperuserScreenshotJpeg.Problem( forged, 16000, 16000 ) is not null );
		Check( failures, "a cut-short JPEG of the announced size is refused", SuperuserScreenshotJpeg.Problem( Forged( 1280, 720, false ), 1280, 720 ) == "a JPEG cut short" );
		var whole = Forged( 1280, 720, true );
		Check( failures, "a whole baseline JPEG of the announced size passes", SuperuserScreenshotJpeg.Problem( whole, 1280, 720 ) is null
			&& SuperuserScreenshotJpeg.Problem( whole, 1280, 721 ) is not null );
		whole[90] = 0xC2;
		Check( failures, "a progressive JPEG is refused", SuperuserScreenshotJpeg.Problem( whole, 1280, 720 ) == "not a baseline JPEG" );
		var png = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0xFF, 0xD9 };
		Check( failures, "another format is refused", SuperuserScreenshotJpeg.Problem( png, 1280, 720 ) == "it isn't a JPEG" );
	}

	// SOI, JFIF, a quantisation table, SOF0 (width x height), a table segment, the scan header and 16 bytes of data: 296
	// bytes, as in the review's probe; with an end marker when whole
	static byte[] Forged( int width, int height, bool whole )
	{
		var bytes = new List<byte> { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46, 0x00, 0x01, 0x01, 0x00, 0x00, 0x01, 0x00, 0x01, 0x00, 0x00 };
		bytes.AddRange( new byte[] { 0xFF, 0xDB, 0x00, 0x43, 0x00 } );
		for ( var i = 0; i < 64; i++ ) bytes.Add( (byte)1 );
		bytes.AddRange( new byte[] { 0xFF, 0xC0, 0x00, 0x11, 0x08, (byte)(height >> 8), (byte)height, (byte)(width >> 8), (byte)width,
			0x03, 0x01, 0x22, 0x00, 0x02, 0x11, 0x01, 0x03, 0x11, 0x01 } );
		bytes.AddRange( new byte[] { 0xFF, 0xC4, 0x00, 0x9C } );
		for ( var i = 0; i < 154; i++ ) bytes.Add( (byte)0 );
		bytes.AddRange( new byte[] { 0xFF, 0xDA, 0x00, 0x0C, 0x03, 0x01, 0x00, 0x02, 0x11, 0x03, 0x11, 0x00, 0x3F, 0x00 } );
		for ( var i = 0; i < 16; i++ ) bytes.Add( (byte)0x55 );
		if ( whole ) bytes.AddRange( new byte[] { 0xFF, 0xD9 } );
		return bytes.ToArray();
	}

	// A reason is cut before it is sent so the request always fits the host's cap, escapes counted
	static void Reasons( List<string> failures )
	{
		var cyrillic = SuperuserScreenshotLimits.FitReason( new string( 'Ж', 400 ) );
		var plain = SuperuserScreenshotLimits.FitReason( new string( 'a', 400 ) );
		var emoji = SuperuserScreenshotLimits.FitReason( "a" + string.Concat( Enumerable.Repeat( "\U0001F600", 200 ) ) );
		var encoded = 0;
		foreach ( var c in cyrillic ) encoded += SuperuserScreenshotLimits.Encoded( c );
		Check( failures, "a long reason is cut in characters and escaped length", plain.Length == SuperuserScreenshotLimits.MaximumReason
			&& cyrillic.Length <= SuperuserScreenshotLimits.MaximumReason && encoded <= SuperuserScreenshotLimits.MaximumReasonEncoded
			&& encoded + 128 <= SuperuserScreenshotLimits.MaximumAsk );
		Check( failures, "a reason isn't cut inside a character", !char.IsHighSurrogate( emoji[emoji.Length - 1] ) && emoji.Length <= SuperuserScreenshotLimits.MaximumReason );
	}

	static SuperuserScreenshotRecord Ok( long time, string tail, int characters )
		=> SuperuserScreenshotRecord.Create( time + "-" + tail, time, Player, "Maggie", Staff, "Ralph", "", SuperuserScreenshotRecord.Ok, "", 640, 360, characters, 5, 9 );

	static bool Throws( string text )
	{
		try
		{
			SuperuserScreenshotRecord.Read( SuperuserJson.Parse( text ) );
			return false;
		}
		catch ( Exception )
		{
			return true;
		}
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "Screenshots: " + what );
	}
}
