/// <summary>
/// What a command is: its name, the exact permission it needs, help text, whether it changes state, and its arguments
/// in order. Build it with `.Argument( … )` and `.Alias( … )`; a bad declaration throws.
/// </summary>
public sealed class SuperuserCommandDescriptor
{
	public const int MaximumArguments = 32;
	public const int MaximumAliases = 16;

	/// <summary>The key typed after / or ! (e.g. `ban`), independent of the prefix.</summary>
	public string Name { get; private set; }

	/// <summary>The exact permission key needed to run it.</summary>
	public string Permission { get; private set; }

	/// <summary>
	/// A narrower key that also lets the caller run it ("" for none), e.g. admin.players.unban.own for /unban: the
	/// handler then limits what it does (only the caller's own bans).
	/// </summary>
	public string NarrowPermission { get; private set; } = "";

	public string Description { get; private set; }
	public SuperuserExecutionPolicy ExecutionPolicy { get; private set; }
	/// <summary>The arguments in order (a copy; add with <see cref="Argument"/>).</summary>
	public List<SuperuserArgumentDescriptor> Arguments => _arguments.ToList();
	/// <summary>Other names it answers to (a copy; add with <see cref="Alias"/>).</summary>
	public List<string> Aliases => _aliases.ToList();

	List<SuperuserArgumentDescriptor> _arguments = new List<SuperuserArgumentDescriptor>();
	List<string> _aliases = new List<string>();

	public SuperuserCommandDescriptor( string name, string permission, string description, SuperuserExecutionPolicy executionPolicy )
	{
		if ( !SuperuserKey.IsValid( name ) ) throw new Exception( $"Command name '{name}' must be a lowercase key." );
		if ( !SuperuserKey.IsValid( permission ) ) throw new Exception( $"Command '{name}': permission '{permission}' must be a lowercase key." );
		if ( string.IsNullOrWhiteSpace( description ) || description.Length > SuperuserArgumentDescriptor.MaximumDescriptionLength )
			throw new Exception( $"Command '{name}' needs a description of 1-{SuperuserArgumentDescriptor.MaximumDescriptionLength} characters." );

		Name = name;
		Permission = permission;
		Description = description;
		ExecutionPolicy = executionPolicy;
	}

	/// <summary>Adds the next argument. Required ones can't follow optional ones; nothing can follow a remainder.</summary>
	public SuperuserCommandDescriptor Argument( SuperuserArgumentDescriptor argument )
	{
		if ( argument is null ) throw new Exception( $"Command '{Name}': argument is missing." );
		if ( _arguments.Count >= MaximumArguments ) throw new Exception( $"Command '{Name}' has more than {MaximumArguments} arguments." );
		foreach ( var existing in _arguments )
			if ( existing.Name == argument.Name ) throw new Exception( $"Command '{Name}' declares argument '{argument.Name}' twice." );

		if ( _arguments.Count > 0 )
		{
			var last = _arguments[_arguments.Count - 1];
			if ( last.IsRemainder ) throw new Exception( $"Command '{Name}': '{last.Name}' takes the rest of the line, so it must be last." );
			if ( last.IsOptional && !argument.IsOptional )
				throw new Exception( $"Command '{Name}': required '{argument.Name}' can't follow optional '{last.Name}'." );
		}

		_arguments.Add( argument );
		return this;
	}

	/// <summary>Adds another name the command answers to.</summary>
	public SuperuserCommandDescriptor Alias( string alias )
	{
		if ( !SuperuserKey.IsValid( alias ) ) throw new Exception( $"Command '{Name}': alias '{alias}' must be a lowercase key." );
		if ( alias == Name || _aliases.Contains( alias ) ) throw new Exception( $"Command '{Name}' declares alias '{alias}' twice." );
		if ( _aliases.Count >= MaximumAliases ) throw new Exception( $"Command '{Name}' has more than {MaximumAliases} aliases." );
		_aliases.Add( alias );
		return this;
	}

	/// <summary>Lets holders of a narrower key run it too (see <see cref="NarrowPermission"/>); the handler enforces the narrowing.</summary>
	public SuperuserCommandDescriptor OrNarrow( string permission )
	{
		if ( !SuperuserKey.IsValid( permission ) || permission == Permission ) throw new Exception( $"Command '{Name}': narrow permission '{permission}' must be another lowercase key." );
		NarrowPermission = permission;
		return this;
	}

	/// <summary>The key that lets <c>actor</c> run it: <see cref="Permission"/> when held, else the narrow one when held, else <see cref="Permission"/> (denied).</summary>
	public string PermissionFor( SuperuserRankResolver resolver, string actor )
	{
		if ( NarrowPermission == "" || resolver.Explain( actor, Permission ).IsAllowed ) return Permission;
		return resolver.Explain( actor, NarrowPermission ).IsAllowed ? NarrowPermission : Permission;
	}

	/// <summary>Whether <c>name</c> is this command's name or one of its aliases (no copy, for lookups).</summary>
	public bool Answers( string name ) => name == Name || _aliases.Contains( name );

	/// <summary>Usage line without the prefix: `ban <target> <length> [reason...]`.</summary>
	public string Syntax()
	{
		var text = new StringBuilder();
		text.Append( Name );
		foreach ( var argument in _arguments )
		{
			var label = argument.IsRemainder ? argument.Name + "..." : argument.Name;
			text.Append( argument.IsOptional ? " [" + label + "]" : " <" + label + ">" );
		}

		return text.ToString();
	}

	/// <summary>One help line per argument: `length: How long. (a duration like 30m, 2h, 7d, or perm)`.</summary>
	public List<string> ArgumentHelp()
	{
		var lines = new List<string>();
		foreach ( var argument in _arguments )
			lines.Add( argument.Name + ": " + argument.Description + " (" + SuperuserArgumentParser.Expected( argument ) + ")" );
		return lines;
	}
}
