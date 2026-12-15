/// <summary>
/// One setting a module declared (Superuser.Setting in its Start): its key (&lt;module id&gt;.&lt;name&gt;), kind, default,
/// limits and how the settings page shows it. Values are text in a canonical form (<see cref="Canonical"/>): "true" or
/// "false", plain decimals, a declared choice, trimmed text, or a comma-separated list. A bad declaration throws: it
/// is the module author's mistake, not user input.
/// </summary>
public sealed class SuperuserSettingDefinition
{
	public const string Bool = "bool";
	public const string Number = "number";
	public const string Integer = "integer";
	public const string Choice = "choice";
	public const string Text = "text";
	public const string List = "list";

	/// <summary>The section of the shared settings page; a module's own section is its id.</summary>
	public const string SharedSection = "settings";

	public const int MaximumTextLength = 256;
	public const int MaximumListItems = 64;
	public const int MaximumItemLength = 64;
	const int MaximumBlocklistItemLength = 256;
	public const int MaximumChoices = 64;
	public const int MaximumGroupLength = 64;
	public const int MaximumTitleLength = 128;
	public const int MaximumDescriptionLength = 512;

	/// <summary>The longest canonical value of any kind (a full list).</summary>
	public const int MaximumValueLength = MaximumListItems * (MaximumItemLength + 1);

	/// <summary>These lists hold asset paths or tool names, with case-insensitive matching.</summary>
	public static bool IsBlocklist( string key ) => key == "propprotection.blocked_models"
		|| key == "propprotection.blocked_entities" || key == "propprotection.blocked_tools";

	/// <summary>Maximum characters in one list entry; the total stored value still has the same cap.</summary>
	public static int ItemLimit( string key ) => IsBlocklist( key ) ? MaximumBlocklistItemLength : MaximumItemLength;

	const int MaximumNumberLength = 32;
	const double Steps = 100;

	List<string> _choices = new List<string>();

	public string Key { get; private set; }
	public string Module { get; private set; }

	/// <summary>bool, number, integer, choice, text or list.</summary>
	public string Kind { get; private set; }

	/// <summary>The default, canonical.</summary>
	public string Default { get; private set; }

	/// <summary>Inclusive bounds of a number or integer (0 for other kinds).</summary>
	public double Minimum { get; private set; }
	public double Maximum { get; private set; }

	public string Group { get; private set; }

	/// <summary>"settings" (the shared page) or the module's id (its own section).</summary>
	public string Section { get; private set; }

	public string Title { get; private set; }
	public string Description { get; private set; }

	/// <summary>Folded on the settings page until opened.</summary>
	public bool Advanced { get; private set; }

	/// <summary>Only owners may change it, whatever settings permissions others hold (Superuser's own settings such as audit retention).</summary>
	public bool OwnersOnly { get; private set; }

	/// <summary>Marks it as one only owners may change.</summary>
	public SuperuserSettingDefinition ForOwners()
	{
		OwnersOnly = true;
		return this;
	}

	/// <summary>The declared choices of a choice setting, in order (a copy).</summary>
	public List<string> Choices => _choices.ToList();

	/// <summary><c>choices</c>: comma-separated single words for a choice setting, "" otherwise. Throws when the declaration is wrong.</summary>
	public SuperuserSettingDefinition( string module, string key, string kind, string defaultValue, double minimum, double maximum, string choices,
		string group, string section, string title, string description, bool advanced )
	{
		if ( !SuperuserKey.IsValid( module ) || !SuperuserKey.IsValid( key ) || !key.StartsWith( module + "." ) )
			throw new Exception( $"Setting '{key}' must be a lowercase key starting with '{module}.'." );
		Key = key;
		Module = module;
		Kind = KindOf( kind );
		if ( Kind == Number || Kind == Integer )
		{
			var limit = SuperuserArgumentParser.MaximumMagnitude;
			if ( !double.IsFinite( minimum ) || !double.IsFinite( maximum ) || minimum > maximum || Math.Abs( minimum ) > limit || Math.Abs( maximum ) > limit )
				throw new Exception( $"Setting '{key}': its bounds must be in order and within ±{SuperuserArgumentParser.Format( limit )}." );
			Minimum = minimum;
			Maximum = maximum;
		}

		if ( Kind == Choice ) DeclareChoices( choices ?? "" );
		else if ( !string.IsNullOrEmpty( choices ) ) throw new Exception( $"Setting '{key}': only a choice setting has choices." );
		Group = Label( group, MaximumGroupLength, "group", false );
		Title = Label( title, MaximumTitleLength, "title", true );
		Description = Label( description, MaximumDescriptionLength, "description", false );
		var place = section ?? "";
		if ( place != "" && place != SharedSection && place != module ) throw new Exception( $"Setting '{key}': its section is \"\" (the module's own) or \"{SharedSection}\"." );
		Section = place == "" ? module : place;
		Advanced = advanced;
		var refused = Refusal( defaultValue );
		if ( refused is not null ) throw new Exception( $"Setting '{key}': its default doesn't fit: {refused}" );
		Default = Canonical( defaultValue );
	}

	/// <summary>Why <c>text</c> can't be this setting's value, in plain words; null when it can.</summary>
	public string Refusal( string text )
	{
		var value = (text ?? "").Trim();
		string kind = Kind;
		switch ( kind )
		{
			case "bool": return BoolOf( value ) is null ? $"{Key} is on or off: true or false." : null;
			case "number":
				if ( value.Length > MaximumNumberLength || !SuperuserArgumentParser.IsNumber( value ) ) return $"{Key} takes a number, like 2 or 0.5.";
				return InRange( SuperuserArgumentParser.ReadNumber( value ) ) ? null : OutOfRange( value );
			case "integer":
				if ( !SuperuserArgumentParser.IsInteger( value ) ) return $"{Key} takes a whole number.";
				return InRange( SuperuserArgumentParser.ReadInteger( value ) ) ? null : OutOfRange( value );
			case "choice": return ChoiceOf( value ) is null ? $"{Key} is one of: {string.Join( ", ", _choices )}." : null;
			case "text":
				if ( value.Length > MaximumTextLength ) return $"{Key} holds at most {MaximumTextLength} characters.";
				return HasControl( value ) ? $"{Key} can't hold control characters." : null;
		}

		return ListRefusal( value );
	}

	/// <summary>The canonical form of a value <see cref="Refusal"/> accepts.</summary>
	public string Canonical( string text )
	{
		var value = (text ?? "").Trim();
		string kind = Kind;
		switch ( kind )
		{
			case "bool": return BoolOf( value );
			case "number": return SuperuserArgumentParser.Format( SuperuserArgumentParser.ReadNumber( value ) );
			case "integer": return SuperuserArgumentParser.Whole( SuperuserArgumentParser.ReadInteger( value ) );
			case "choice": return ChoiceOf( value );
			case "text": return value;
		}

		return string.Join( ",", Items( value ) );
	}

	/// <summary>A slider's step: 1 for integers, a hundredth of the range for numbers, 0 for other kinds.</summary>
	public double Step => Kind == Integer ? 1 : Kind == Number ? (Maximum - Minimum) / Steps : 0;

	/// <summary>A canonical value as a number: numbers and integers as they are, bool 1 or 0, anything else NaN.</summary>
	public static double NumberOf( string canonical )
	{
		if ( canonical == "true" ) return 1;
		if ( canonical == "false" ) return 0;
		return canonical is not null && canonical.Length <= MaximumNumberLength && SuperuserArgumentParser.IsNumber( canonical )
			? SuperuserArgumentParser.ReadNumber( canonical ) : double.NaN;
	}

	static string KindOf( string kind )
	{
		switch ( kind )
		{
			case "bool": return Bool;
			case "number": return Number;
			case "integer": return Integer;
			case "choice": return Choice;
			case "text": return Text;
			case "list": return List;
		}

		throw new Exception( $"Setting kind '{kind}' isn't one of bool, number, integer, choice, text, list." );
	}

	void DeclareChoices( string choices )
	{
		var seen = new HashSet<string>();
		foreach ( var part in choices.Split( ',' ) )
		{
			var choice = part.Trim();
			if ( choice == "" || choice.Length > MaximumItemLength || HasSpace( choice ) || !seen.Add( choice.ToLowerInvariant() ) || _choices.Count >= MaximumChoices )
				throw new Exception( $"Setting '{Key}': choices are 1-{MaximumChoices} unique single words, comma separated." );
			_choices.Add( choice );
		}
	}

	string Label( string text, int maximum, string what, bool required )
	{
		var value = (text ?? "").Trim();
		if ( (required && value == "") || value.Length > maximum || HasControl( value ) )
			throw new Exception( $"Setting '{Key}': its {what} must be {(required ? "1" : "0")}-{maximum} characters without control characters." );
		return value;
	}

	bool InRange( double value ) => value >= Minimum && value <= Maximum;

	string OutOfRange( string value )
		=> $"{Key} goes from {SuperuserArgumentParser.Format( Minimum )} to {SuperuserArgumentParser.Format( Maximum )}; {value} is out of range.";

	string ChoiceOf( string value )
	{
		var wanted = value.ToLowerInvariant();
		foreach ( var choice in _choices )
			if ( choice.ToLowerInvariant() == wanted ) return choice;
		return null;
	}

	string ListRefusal( string value )
	{
		if ( HasControl( value ) ) return $"{Key} can't hold control characters.";
		var items = value.Split( ',' );
		if ( items.Length > MaximumListItems * 2 ) return $"{Key} holds at most {MaximumListItems} items.";
		var unique = Items( value );
		if ( unique.Count > MaximumListItems ) return $"{Key} holds at most {MaximumListItems} items.";
		var limit = ItemLimit( Key );
		foreach ( var item in items )
			if ( item.Trim().Length > limit ) return $"Each item of {Key} is at most {limit} characters.";
		if ( value.Length > MaximumValueLength && string.Join( ",", unique ).Length > MaximumValueLength )
			return $"{Key} holds at most {MaximumValueLength} characters in total.";
		return null;
	}

	// Trimmed, without empty items or repeats, in order
	static List<string> Items( string value )
	{
		var items = new List<string>();
		foreach ( var part in value.Split( ',' ) )
		{
			var item = part.Trim();
			if ( item != "" && !items.Contains( item ) ) items.Add( item );
		}

		return items;
	}

	static string BoolOf( string value )
	{
		string lower = value.ToLowerInvariant();
		switch ( lower )
		{
			case "true": case "on": case "yes": case "1": return "true";
			case "false": case "off": case "no": case "0": return "false";
		}

		return null;
	}

	static bool HasControl( string text )
	{
		foreach ( var character in text )
			if ( char.IsControl( character ) ) return true;
		return false;
	}

	static bool HasSpace( string text )
	{
		foreach ( var character in text )
			if ( char.IsWhiteSpace( character ) || character == ',' ) return true;
		return false;
	}
}
