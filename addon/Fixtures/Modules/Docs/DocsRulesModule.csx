/// <summary>
/// Module files, refusals and Undo: the server's rules, kept in the module's own file. /rules lists them for anyone,
/// /addrule and /removerule change them for admins, and each change answers with the line that undoes it.
/// </summary>
public sealed class DocsRulesModule : SuperuserModule
{
	const string File = "rules.list";
	const int MostRules = 20;

	List<string> _rules = new List<string>();

	public override string Id() => "rules";
	public override string Title() => "Rules";
	public override string Description() => "The server's rules: /rules shows them, admins change them.";
	public override string Author() => "chomnr";
	public override string Version() => "1.0";

	public override void Start()
	{
		Superuser.Permission( "rules.read", "Read the rules", "Run /rules.", "player" );
		Superuser.Permission( "rules.edit", "Change the rules", "Run /addrule and /removerule.", "admin" );
		Superuser.Command( new SuperuserCommandDescriptor( "rules", "rules.read", "List the server's rules.", SuperuserExecutionPolicy.ReadOnly ) );
		Superuser.Command( new SuperuserCommandDescriptor( "addrule", "rules.edit", "Add a rule at the end of the list.", SuperuserExecutionPolicy.ChangesState )
			.Argument( SuperuserArgumentDescriptor.Remainder( "text", "The rule." ) ) );
		Superuser.Command( new SuperuserCommandDescriptor( "removerule", "rules.edit", "Remove a rule by its number.", SuperuserExecutionPolicy.ChangesState )
			.Argument( SuperuserArgumentDescriptor.Integer( "number", "Its number in /rules." ).Between( 1, MostRules ) ) );
		_rules = Load();
	}

	public override void OnCommand( string command, Connection caller )
	{
		if ( command == "rules" ) List();
		else if ( command == "addrule" ) Add( Superuser.ArgText( "text" ).Trim() );
		else Remove( (int)Superuser.ArgInteger( "number" ) );
	}

	public override void OnJoin( Connection player )
	{
		if ( _rules.Count > 0 ) Superuser.Notify( player, $"This server has {_rules.Count} rules: open the command bar and type /rules." );
	}

	void List()
	{
		if ( _rules.Count == 0 )
		{
			Superuser.Reply( "This server has no rules yet." );
			return;
		}

		for ( int i = 0; i < _rules.Count; i++ ) Superuser.Reply( $"{i + 1}. {_rules[i]}" );
	}

	void Add( string text )
	{
		if ( text == "" )
		{
			Superuser.Refuse( "invalid", "A rule needs some text." );
			return;
		}

		if ( _rules.Count >= MostRules )
		{
			Superuser.Refuse( "conflict", $"There are already {MostRules} rules; remove one first." );
			return;
		}

		_rules.Add( text );
		var problem = Save();
		if ( problem is not null )
		{
			// Nothing changed if it wasn't saved: say so instead of pretending it worked
			_rules.RemoveAt( _rules.Count - 1 );
			Superuser.Refuse( "storage", "Not saved: " + problem );
			return;
		}

		Superuser.Reply( $"Added rule {_rules.Count}." );
		Superuser.Undo( "removerule " + _rules.Count );
	}

	void Remove( int number )
	{
		if ( number > _rules.Count )
		{
			Superuser.Refuse( "notfound", $"There is no rule {number}; /rules lists them." );
			return;
		}

		var text = _rules[number - 1];
		_rules.RemoveAt( number - 1 );
		var problem = Save();
		if ( problem is not null )
		{
			_rules.Insert( number - 1, text );
			Superuser.Refuse( "storage", "Not saved: " + problem );
			return;
		}

		Superuser.Reply( $"Removed rule {number}: {text}" );
		// The undo adds it again (at the end of the list)
		Superuser.Undo( "addrule " + text );
	}

	// The file is a JSON object: {"rules":["…","…"]}. A missing file is no rules; a bad one is logged and ignored.
	List<string> Load()
	{
		var rules = new List<string>();
		try
		{
			var text = Superuser.ModuleRead( File );
			if ( text is null ) return rules;
			var array = JsonNode.Parse( text )["rules"].AsArray();
			for ( int i = 0; i < array.Count && i < MostRules; i++ ) rules.Add( array[i].GetValue<string>() );
		}
		catch ( Exception e )
		{
			Log.Warning( "Rules: the saved rules couldn't be read: " + e.Message );
		}

		return rules;
	}

	// Null when saved, else why not
	string Save()
	{
		var array = new JsonArray();
		foreach ( var rule in _rules ) array.Add( JsonValue.Create( rule ) );
		var root = new JsonObject();
		root["rules"] = array;
		return Superuser.ModuleWrite( File, root.ToJsonString() );
	}
}
