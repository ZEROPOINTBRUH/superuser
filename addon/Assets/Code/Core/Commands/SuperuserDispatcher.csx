/// <summary>
/// Every command Superuser and its modules registered, and the checks before one runs: the command exists, the caller
/// holds its permission, the arguments parse, and the caller may act on every player it names (rank, immunity, owners,
/// themself). Open commands (claiming ownership) skip the permission check only.
/// </summary>
public sealed class SuperuserDispatcher
{
	public const int MaximumCommands = 512;
	public const string SuperuserOwner = "superuser";

	List<SuperuserCommandDescriptor> _commands = new List<SuperuserCommandDescriptor>();
	List<string> _owners = new List<string>();
	List<bool> _open = new List<bool>();
	Dictionary<string, int> _names = new Dictionary<string, int>();

	public int Count => _commands.Count;

	/// <summary>Adds a command for <c>owner</c> ("superuser" or a module id). Null when added, else why not.</summary>
	public string Register( SuperuserCommandDescriptor command, string owner, bool open )
	{
		if ( command is null || !SuperuserKey.IsValid( owner ) ) return "A command and its owner are required.";
		if ( _commands.Count >= MaximumCommands ) return $"At most {MaximumCommands} commands.";
		if ( _names.ContainsKey( command.Name ) ) return $"/{command.Name} is already taken by {_owners[_names[command.Name]]}.";
		foreach ( var alias in command.Aliases )
			if ( _names.ContainsKey( alias ) ) return $"/{command.Name}: the alias /{alias} is already taken by {_owners[_names[alias]]}.";

		_commands.Add( command );
		_owners.Add( owner );
		_open.Add( open );
		Reindex();
		return null;
	}

	/// <summary>Removes every command of an owner (a module that stopped).</summary>
	public void Unregister( string owner )
	{
		for ( var i = _commands.Count - 1; i >= 0; i-- )
		{
			if ( _owners[i] != owner ) continue;
			_commands.RemoveAt( i );
			_owners.RemoveAt( i );
			_open.RemoveAt( i );
		}

		Reindex();
	}

	/// <summary>A command by name or alias (lowercase), or null.</summary>
	public SuperuserCommandDescriptor Find( string name ) => name is not null && _names.ContainsKey( name ) ? _commands[_names[name]] : null;

	/// <summary>Who registered a command ("superuser", a module id); "" for an unknown name.</summary>
	public string OwnerOf( string name ) => name is not null && _names.ContainsKey( name ) ? _owners[_names[name]] : "";

	/// <summary>The names of an owner's commands, in the order registered.</summary>
	public List<string> Names( string owner )
	{
		var names = new List<string>();
		for ( var i = 0; i < _commands.Count; i++ )
			if ( _owners[i] == owner ) names.Add( _commands[i].Name );
		return names;
	}

	/// <summary>The commands this actor may run, in the order registered.</summary>
	public List<SuperuserCommandDescriptor> Catalog( SuperuserRankResolver resolver, string actor )
	{
		var allowed = new List<SuperuserCommandDescriptor>();
		for ( var i = 0; i < _commands.Count; i++ )
		{
			if ( _commands[i].Name == "storage" && !resolver.MayEditRanks( actor ).IsAllowed ) continue;
			if ( _open[i] || resolver.Explain( actor, _commands[i].PermissionFor( resolver, actor ) ).IsAllowed ) allowed.Add( _commands[i] );
		}
		return allowed;
	}

	/// <summary>Checks a command line (with or without its / or !) for <c>actor</c>, a Steam ID or the console.</summary>
	public SuperuserDispatch Prepare( string actor, string line, SuperuserRankResolver resolver, List<SuperuserPlayerCandidate> online )
	{
		var text = line ?? "";
		if ( text.StartsWith( "/" ) || text.StartsWith( "!" ) ) text = text.Substring( 1 );
		var tokenized = SuperuserTokenizer.Tokenize( text );
		if ( !tokenized.IsSuccess ) return SuperuserDispatch.Refused( null, "invalid", tokenized.Error, null );
		return PrepareTokens( actor, tokenized.Tokens, resolver, online );
	}

	/// <summary>
	/// Checks a command already split into tokens (its name first), the way <see cref="Prepare"/> checks a typed line:
	/// for callers that hold each argument apart (a reason with quotes in it stays one argument).
	/// </summary>
	public SuperuserDispatch PrepareTokens( string actor, List<string> tokens, SuperuserRankResolver resolver, List<SuperuserPlayerCandidate> online )
	{
		var invalid = SuperuserTokenizer.Validate( tokens );
		if ( invalid is not null ) return SuperuserDispatch.Refused( null, "invalid", invalid, null );
		if ( tokens.Count == 0 ) return SuperuserDispatch.Refused( null, "invalid", "Type a command, such as /help.", null );

		var name = tokens[0].ToLowerInvariant();
		if ( !_names.ContainsKey( name ) ) return SuperuserDispatch.Refused( null, "notfound", $"There is no /{Shorten( name )} command. Type /help for yours.", null );
		var index = _names[name];
		var command = _commands[index];
		if ( !_open[index] )
		{
			var decision = resolver.Explain( actor, command.PermissionFor( resolver, actor ) );
			if ( !decision.IsAllowed ) return SuperuserDispatch.Refused( command, "denied", $"You can't use /{command.Name}: {decision.Reason}", null );
		}

		var parsed = SuperuserArgumentParser.Parse( command, tokens.Skip( 1 ).ToList(), online );
		if ( !parsed.IsSuccess ) return SuperuserDispatch.Refused( command, "invalid", parsed.Error, parsed.PlayerChoices );
		return CheckTargets( actor, command, _owners[index], parsed.Arguments, resolver );
	}

	// Every player argument: the actor may act on punitive targets; the others are only listed
	static SuperuserDispatch CheckTargets( string actor, SuperuserCommandDescriptor command, string owner, SuperuserArguments arguments, SuperuserRankResolver resolver )
	{
		var targets = new List<string>();
		foreach ( var argument in command.Arguments )
		{
			if ( argument.Kind != SuperuserArgumentKind.Player || !arguments.Has( argument.Name ) ) continue;
			var target = arguments.Player( argument.Name );
			targets.Add( target );
			var punitive = argument.TargetPolicy == SuperuserTargetPolicy.PunitiveOnlinePlayer || argument.TargetPolicy == SuperuserTargetPolicy.PunitiveAnyPlayer;
			if ( !punitive ) continue;
			var decision = resolver.MayAct( actor, command.PermissionFor( resolver, actor ), target );
			if ( !decision.IsAllowed ) return SuperuserDispatch.Refused( command, "denied", decision.Reason, null );
		}

		return SuperuserDispatch.Ready( command, owner, arguments, targets );
	}

	void Reindex()
	{
		_names.Clear();
		for ( var i = 0; i < _commands.Count; i++ )
		{
			_names[_commands[i].Name] = i;
			foreach ( var alias in _commands[i].Aliases ) _names[alias] = i;
		}
	}

	static string Shorten( string name ) => name.Length > 32 ? name.Substring( 0, 32 ) + "…" : name;
}
