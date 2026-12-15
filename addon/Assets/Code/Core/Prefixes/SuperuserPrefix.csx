/// <summary>
/// One prefix: its tag text, how the tag and the player's name are styled, the palette their effects read and the
/// line template. Staff create and assign prefixes; players never edit their own. Every field is checked here, so a
/// prefix that exists is valid.
/// </summary>
public sealed class SuperuserPrefix
{
	public const int MaximumIdLength = 32;
	public const int MaximumNameLength = 48;
	public const int MaximumTagLength = 32;

	/// <summary>A lowercase key such as "vip".</summary>
	public string Id { get; private set; }

	/// <summary>The display name, such as "VIP".</summary>
	public string Name { get; private set; }

	/// <summary>The tag text, such as "[VIP]".</summary>
	public string Tag { get; private set; }

	/// <summary>Where the tag and the name go, such as "%prefix% %name%".</summary>
	public string Template { get; private set; }

	public SuperuserPrefixStyle TagStyle { get; private set; }
	public SuperuserPrefixStyle NameStyle { get; private set; }
	public SuperuserPrefixPalette Palette { get; private set; }

	/// <summary>Builds a prefix or throws with what's wrong. A blank name becomes the id; null styles draw plain; null palette is WaW's.</summary>
	public SuperuserPrefix( string id, string name, string tag, string template, SuperuserPrefixStyle tagStyle, SuperuserPrefixStyle nameStyle, List<string> palette )
	{
		if ( !SuperuserKey.IsValid( id ) || id.Length > MaximumIdLength || id.Contains( '.' ) )
			throw new Exception( $"Prefix ids are lowercase letters, digits, - or _, at most {MaximumIdLength} characters." );
		name = string.IsNullOrWhiteSpace( name ) ? id : name.Trim();
		if ( name.Length > MaximumNameLength || SuperuserPrefixTemplate.HasControl( name ) )
			throw new Exception( $"Prefix names are one line of at most {MaximumNameLength} characters." );
		tag ??= "";
		if ( tag.Length > MaximumTagLength || SuperuserPrefixTemplate.HasControl( tag ) )
			throw new Exception( $"Tags are one line of at most {MaximumTagLength} characters." );
		Template = SuperuserPrefixTemplate.Validate( template );
		Palette = new SuperuserPrefixPalette( palette );
		Id = id;
		Name = name;
		Tag = tag;
		TagStyle = tagStyle ?? SuperuserPrefixStyle.Plain();
		NameStyle = nameStyle ?? SuperuserPrefixStyle.Plain();
	}

	/// <summary>The line in plain text, such as "[VIP] Alice".</summary>
	public string Format( string playerName ) => SuperuserPrefixTemplate.Format( Template, Tag, playerName ?? "" );
}
