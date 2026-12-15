/// <summary>
/// One adjustable part of the message of the day's look (the title bar's line, the close button's corners, …): where
/// the editor shows it, what it takes (a number in a range, a colour, or one of a few words), its default, and the
/// Sass it becomes (<see cref="SuperuserMotdLooks"/>). Engine-free.
/// </summary>
public sealed class SuperuserMotdLook
{
	public const string Number = "number";
	public const string Colour = "colour";
	public const string Choice = "choice";

	public string Key { get; private set; }
	public string Group { get; private set; }
	public string Title { get; private set; }
	public string Kind { get; private set; }
	public int Least { get; private set; }
	public int Most { get; private set; }
	/// <summary>The value when it was never changed; a colour's "" means the window's accent (or text) colour.</summary>
	public string Default { get; private set; }
	/// <summary>A choice's words, comma-separated.</summary>
	public string Choices { get; private set; }
	public string Selector { get; private set; }
	public string Property { get; private set; }
	/// <summary>Turns the value into the property's: "px", "%" (a number out of 100), or "" (as it is).</summary>
	public string Unit { get; private set; }

	public SuperuserMotdLook( string key, string group, string title, string kind, string selector, string property, string defaultValue )
	{
		Key = key;
		Group = group;
		Title = title;
		Kind = kind;
		Selector = selector;
		Property = property;
		Default = defaultValue;
		Choices = "";
		Unit = "";
	}

	public SuperuserMotdLook Range( int least, int most, string unit )
	{
		Least = least;
		Most = most;
		Unit = unit;
		return this;
	}

	public SuperuserMotdLook Words( string choices )
	{
		Choices = choices;
		return this;
	}

	/// <summary>Whether <paramref name="value"/> is one it takes.</summary>
	public bool Takes( string value )
	{
		if ( value is null ) return false;
		if ( Kind == Colour ) return value == "" || SuperuserMotdDocument.IsColour( value );
		if ( Kind == Choice ) return Choices.Split( ',' ).Contains( value );
		if ( value.Length == 0 || value.Length > 4 ) return false;
		for ( var i = 0; i < value.Length; i++ )
			if ( value[i] < '0' || value[i] > '9' ) return false;
		var number = int.Parse( value );
		return number >= Least && number <= Most;
	}
}
