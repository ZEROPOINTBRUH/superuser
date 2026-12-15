/// <summary>
/// The envelope of every Superuser file: {"kind":"ranks","schema":1,"generation":7,"data":{…}}. Reading refuses
/// another kind, a schema newer than this Superuser knows (unknown version), and anything malformed.
/// </summary>
public static class SuperuserDocumentFormat
{
	const string Fields = "kind,schema,generation,data";

	/// <summary>The file's text. Throws when it would be larger than the reader accepts, so nothing unreadable is saved.</summary>
	public static string Write( SuperuserDocument document )
	{
		var root = new JsonObject();
		root["kind"] = JsonValue.Create( document.Kind );
		root["schema"] = JsonValue.Create( document.Schema );
		root["generation"] = JsonValue.Create( document.Generation );
		root["data"] = document.Data.DeepClone();
		var text = root.ToJsonString();
		if ( text.Length > SuperuserJson.MaximumLength )
			throw new Exception( $"The {document.Kind} file would be {text.Length} characters, more than the {SuperuserJson.MaximumLength} it may hold." );
		return text;
	}

	/// <summary>
	/// Reads one file's text (null when the file doesn't exist) expecting <c>kind</c>, with schemas 1 to
	/// <c>currentSchema</c> understood. Never throws.
	/// </summary>
	public static SuperuserDocumentRead Read( string text, string kind, int currentSchema )
	{
		if ( text is null ) return new SuperuserDocumentRead( null, null, true, false );
		try
		{
			var root = SuperuserJson.Parse( text );
			SuperuserJson.Fields( root, Fields, "envelope" );
			var found = SuperuserJson.Text( root, "kind", SuperuserKey.MaximumLength, "envelope" );
			if ( found != kind ) return Damaged( $"It holds '{found}', not '{kind}'." );

			var schema = SuperuserJson.Long( root, "schema", "envelope" );
			if ( schema > currentSchema )
				return new SuperuserDocumentRead( null, $"It was written by a newer Superuser (schema {schema}; this one reads up to {currentSchema}).", false, true );
			if ( schema < 1 ) return Damaged( $"Schema {schema} doesn't exist." );

			var generation = SuperuserJson.Long( root, "generation", "envelope" );
			if ( generation < 0 ) return Damaged( "The generation is negative." );
			var data = SuperuserJson.Object( root, "data", "envelope" );
			return new SuperuserDocumentRead( new SuperuserDocument( kind, (int)schema, generation, (JsonObject)data.DeepClone() ), null, false, false );
		}
		catch ( Exception e )
		{
			return Damaged( e.Message );
		}
	}

	static SuperuserDocumentRead Damaged( string error ) => new SuperuserDocumentRead( null, error, false, false );
}
