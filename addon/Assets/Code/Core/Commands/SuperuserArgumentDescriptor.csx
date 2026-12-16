/// <summary>
/// One argument of a command: its name, help, shape and limits. Made with the static helpers
/// (`SuperuserArgumentDescriptor.Player( "target", "Who to ban.", SuperuserTargetPolicy.PunitiveAnyPlayer )`), then
/// `.Optional()` / `.Between( min, max )`. A bad declaration throws: it is a module author's mistake, not user input.
/// </summary>
public sealed class SuperuserArgumentDescriptor
{
	public const int MaximumChoices = 256;
	public const int MaximumDescriptionLength = 2048;

	public string Name { get; private set; }
	public string Description { get; private set; }
	public SuperuserArgumentKind Kind { get; private set; }
	public SuperuserTargetPolicy TargetPolicy { get; private set; }

	/// <summary>May be left out; only trailing arguments can be optional.</summary>
	public bool IsOptional { get; private set; }

	/// <summary>Takes the rest of the line (the last text argument only).</summary>
	public bool IsRemainder { get; private set; }

	/// <summary>Whether <see cref="Minimum"/> and <see cref="Maximum"/> (inclusive) apply.</summary>
	public bool HasBounds { get; private set; }
	public double Minimum { get; private set; }
	public double Maximum { get; private set; }

	/// <summary>Accepted values for a choice, or non-binding suggestions for text (a copy).</summary>
	public List<string> Choices => _choices.ToList();

	List<string> _choices = new List<string>();

	SuperuserArgumentDescriptor( string name, string description, SuperuserArgumentKind kind, SuperuserTargetPolicy policy )
	{
		if ( !SuperuserKey.IsValid( name ) ) throw new Exception( $"Argument name '{name}' must be a lowercase key." );
		if ( string.IsNullOrWhiteSpace( description ) || description.Length > MaximumDescriptionLength )
			throw new Exception( $"Argument '{name}' needs a description of 1-{MaximumDescriptionLength} characters." );
		if ( (kind == SuperuserArgumentKind.Player) != (policy != SuperuserTargetPolicy.None) )
			throw new Exception( $"Argument '{name}': player arguments need a target policy, other arguments can't have one." );

		Name = name;
		Description = description;
		Kind = kind;
		TargetPolicy = policy;
	}

	public static SuperuserArgumentDescriptor Text( string name, string description )
		=> new SuperuserArgumentDescriptor( name, description, SuperuserArgumentKind.Text, SuperuserTargetPolicy.None );

	/// <summary>A text argument that takes the rest of the line, such as a reason.</summary>
	public static SuperuserArgumentDescriptor Remainder( string name, string description )
	{
		var argument = Text( name, description );
		argument.IsRemainder = true;
		return argument;
	}

	public static SuperuserArgumentDescriptor Integer( string name, string description )
		=> new SuperuserArgumentDescriptor( name, description, SuperuserArgumentKind.Integer, SuperuserTargetPolicy.None );

	public static SuperuserArgumentDescriptor Number( string name, string description )
		=> new SuperuserArgumentDescriptor( name, description, SuperuserArgumentKind.Number, SuperuserTargetPolicy.None );

	public static SuperuserArgumentDescriptor Boolean( string name, string description )
		=> new SuperuserArgumentDescriptor( name, description, SuperuserArgumentKind.Boolean, SuperuserTargetPolicy.None );

	public static SuperuserArgumentDescriptor Duration( string name, string description )
		=> new SuperuserArgumentDescriptor( name, description, SuperuserArgumentKind.Duration, SuperuserTargetPolicy.None );

	public static SuperuserArgumentDescriptor Player( string name, string description, SuperuserTargetPolicy policy )
		=> new SuperuserArgumentDescriptor( name, description, SuperuserArgumentKind.Player, policy );

	/// <summary>One of a fixed set of single-word values, unique without case.</summary>
	public static SuperuserArgumentDescriptor Choice( string name, string description, List<string> choices )
	{
		var argument = new SuperuserArgumentDescriptor( name, description, SuperuserArgumentKind.Choice, SuperuserTargetPolicy.None );
		if ( choices is null || choices.Count == 0 || choices.Count > MaximumChoices )
			throw new Exception( $"Argument '{name}' needs 1-{MaximumChoices} choices." );

		var seen = new HashSet<string>();
		foreach ( var choice in choices )
		{
			if ( string.IsNullOrWhiteSpace( choice ) || choice.Length > SuperuserKey.MaximumLength || HasWhiteSpace( choice ) || !seen.Add( choice.ToLowerInvariant() ) )
				throw new Exception( $"Argument '{name}': choices must be unique single words." );
			argument.AddChoice( choice );
		}

		return argument;
	}

	/// <summary>Offer these single-word values without restricting what the player can type.</summary>
	public void SuggestText( List<string> values )
	{
		if ( Kind != SuperuserArgumentKind.Text ) throw new Exception( "Only text arguments take suggestions." );
		_choices.Clear();
		foreach ( var value in values )
		{
			if ( _choices.Count >= MaximumChoices ) break;
			if ( SuperuserKey.IsValid( value ) ) _choices.Add( value );
		}
	}

	/// <summary>Marks the argument as optional.</summary>
	public SuperuserArgumentDescriptor Optional()
	{
		IsOptional = true;
		return this;
	}

	/// <summary>Inclusive bounds for an integer or number argument.</summary>
	public SuperuserArgumentDescriptor Between( double minimum, double maximum )
	{
		if ( Kind != SuperuserArgumentKind.Integer && Kind != SuperuserArgumentKind.Number )
			throw new Exception( $"Argument '{Name}': only numbers have bounds." );
		if ( !double.IsFinite( minimum ) || !double.IsFinite( maximum ) || minimum > maximum )
			throw new Exception( $"Argument '{Name}': bounds must be finite and in order." );

		HasBounds = true;
		Minimum = minimum;
		Maximum = maximum;
		return this;
	}

	void AddChoice( string choice ) => _choices.Add( choice );

	static bool HasWhiteSpace( string text )
	{
		foreach ( var character in text )
			if ( char.IsWhiteSpace( character ) ) return true;
		return false;
	}
}
