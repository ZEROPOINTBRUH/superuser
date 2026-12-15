/// <summary>
/// A menu request from a client, read strictly; nothing in it is trusted further. {"op":"hello"} subscribes the
/// sender's menu; {"op":"page","id":7,"list":"players","key":"","search":"","page":0} asks for one page of a list;
/// {"op":"log","id":8,"kind":"audit","command":"","actor":"","target":"","outcome":"","page":0} for one page of a log.
/// </summary>
public sealed class SuperuserMenuRequest
{
	public const int MaximumLength = 1024;
	public const int MaximumText = 64;
	public const int MaximumPage = 100000;
	public const int MaximumId = 1000000000;

	public string Op { get; private set; } = "";
	public int Id { get; private set; }
	public string List { get; private set; } = "";
	public string Key { get; private set; } = "";
	public string Search { get; private set; } = "";
	public int Page { get; private set; }

	/// <summary>Log filters ("log" only): the command's key, the actor and target (a Steam ID or part of a name), the outcome group.</summary>
	public string Command { get; private set; } = "";
	public string Actor { get; private set; } = "";
	public string Target { get; private set; } = "";
	public string Outcome { get; private set; } = "";

	/// <summary>The request, or null when it is malformed in any way (it is then ignored).</summary>
	public static SuperuserMenuRequest Parse( string json )
	{
		if ( string.IsNullOrEmpty( json ) || json.Length > MaximumLength ) return null;
		try
		{
			var root = SuperuserJson.Parse( json );
			var request = new SuperuserMenuRequest();
			string op = SuperuserJson.Text( root, "op", 8, "request" );
			request.Op = op;
			switch ( op )
			{
				case "hello": SuperuserJson.Fields( root, "op", "request" ); return request;
				case "page": request.ReadPage( root ); return request;
				case "log": request.ReadLog( root ); return request;
			}
		}
		catch ( Exception )
		{
		}

		return null;
	}

	void ReadPage( JsonObject root )
	{
		SuperuserJson.Fields( root, "op,id,list,key,search,page", "request" );
		Common( root );
		List = Text( root, "list" );
		Key = Text( root, "key" );
		Search = Text( root, "search" );
		if ( List == "" ) throw new Exception( "A page needs a list." );
	}

	void ReadLog( JsonObject root )
	{
		SuperuserJson.Fields( root, "op,id,kind,command,actor,target,outcome,page", "request" );
		Common( root );
		List = Text( root, "kind" );
		Command = Text( root, "command" );
		Actor = Text( root, "actor" );
		Target = Text( root, "target" );
		Outcome = Text( root, "outcome" );
	}

	void Common( JsonObject root )
	{
		var id = SuperuserJson.Long( root, "id", "request" );
		var page = SuperuserJson.Long( root, "page", "request" );
		if ( id < 1 || id > MaximumId || page < 0 || page > MaximumPage ) throw new Exception( "The id or page is out of range." );
		Id = (int)id;
		Page = (int)page;
	}

	// Trimmed, without control characters
	static string Text( JsonObject root, string name )
	{
		var text = SuperuserJson.Text( root, name, MaximumText, "request" ).Trim();
		for ( var i = 0; i < text.Length; i++ )
			if ( char.IsControl( text[i] ) ) throw new Exception( $"'{name}' holds a control character." );
		return text;
	}
}
