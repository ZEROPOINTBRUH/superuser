/// <summary>A/B copies: the newer good copy loads, saves go to the other, and unknown versions or lone damage stop everything.</summary>
public static class SuperuserDocumentFormatTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var gen4 = Read( Text( "ranks", 1, 4 ) );
		var gen5 = Read( Text( "ranks", 1, 5 ) );
		var missing = Read( null );
		var damaged = Read( Text( "ranks", 1, 6 ).Substring( 0, 20 ) );
		var newer = Read( Text( "ranks", 2, 1 ) );

		var choice = SuperuserDocumentCopies.Choose( "ranks", gen4, gen5 );
		Check( failures, "newer generation wins, save goes over the older", choice.Document.Generation == 5 && choice.WriteCopy == "a" && choice.NextGeneration == 6 );
		choice = SuperuserDocumentCopies.Choose( "ranks", gen4, damaged );
		Check( failures, "damaged copy skipped and overwritten", choice.Document.Generation == 4 && choice.WriteCopy == "b" && choice.CanWrite );
		choice = SuperuserDocumentCopies.Choose( "ranks", damaged, missing );
		Check( failures, "only a damaged copy: nothing loads or saves", choice.Document is null && !choice.CanWrite && choice.Error.StartsWith( "superuser/ranks.a.json: " ) );

		var newestText = SuperuserDocumentFormat.Write( new SuperuserDocument( "ranks", 1, 6, JsonNode.Parse( "{\"revision\":1,\"groups\":[],\"users\":[]}" ).AsObject() ) );
		var newest = Read( newestText );
		var reader = new SuperuserRanksReader( newest.Document.Data );
		for ( var frame = 0; frame < 10 && !reader.Step(); frame++ ) { }
		choice = SuperuserDocumentCopies.Choose( "ranks", gen5, reader.Error is null ? newest : newest.Damaged( reader.Error ) );
		Check( failures, "newest copy with bad data falls back to the older, with a notice", choice.Document.Generation == 5 && choice.WriteCopy == "b"
			&& choice.Warning.StartsWith( "superuser/ranks.b.json is damaged (ranks: The 'player' group is missing.); loaded superuser/ranks.a.json (generation 5)" ) );
		var next = choice.AfterWrite();
		Check( failures, "after a good save the next goes to the other copy", next.WriteCopy == "a" && next.NextGeneration == 7 );
		choice = SuperuserDocumentCopies.Choose( "ranks", gen5, newer );
		Check( failures, "a newer schema refuses even beside a good copy", newer.IsNewer && choice.Document is null && !choice.CanWrite
			&& choice.Error == "superuser/ranks.b.json: It was written by a newer Superuser (schema 2; this one reads up to 1). Refusing to load or overwrite it; update Superuser." );
		choice = SuperuserDocumentCopies.Choose( "ranks", missing, missing );
		Check( failures, "fresh server starts at A, generation 1", choice.Document is null && choice.CanWrite && choice.WriteCopy == "a" && choice.NextGeneration == 1 );
		Check( failures, "another kind is refused", SuperuserDocumentFormat.Read( Text( "moderation", 1, 1 ), "ranks", 1 ).Error == "It holds 'moderation', not 'ranks'." );
		return failures;
	}

	static string Text( string kind, int schema, long generation )
		=> SuperuserDocumentFormat.Write( new SuperuserDocument( kind, schema, generation, new JsonObject() ) );

	static SuperuserDocumentRead Read( string text ) => SuperuserDocumentFormat.Read( text, "ranks", 1 );

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "DocumentFormat: " + what );
	}
}
