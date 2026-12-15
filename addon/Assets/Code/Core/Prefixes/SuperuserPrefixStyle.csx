/// <summary>How a part (the tag or the name) is styled: a shipped preset by id, or an effect script.</summary>
public sealed class SuperuserPrefixStyle
{
	public SuperuserPrefixStyleKind Kind { get; private set; }

	/// <summary>The preset id, or the script's text.</summary>
	public string Value { get; private set; }

	/// <summary>Validates and builds a style; throws with what's wrong. A script is stored as written (it may still have mistakes: see <see cref="Problem"/>).</summary>
	public SuperuserPrefixStyle( SuperuserPrefixStyleKind kind, string value )
	{
		value ??= "";
		if ( kind == SuperuserPrefixStyleKind.Preset && SuperuserPrefixEffectPresets.Find( value ) is null ) throw new Exception( $"There is no preset called '{value}'." );
		if ( kind == SuperuserPrefixStyleKind.Script && value.Length > SuperuserPrefixEffectProgram.MaximumSourceLength )
			throw new Exception( $"Effect scripts can be at most {SuperuserPrefixEffectProgram.MaximumSourceLength} characters." );
		Kind = kind;
		Value = kind == SuperuserPrefixStyleKind.Script ? value.Replace( "\r\n", "\n" ) : value;
	}

	/// <summary>Plain white text.</summary>
	public static SuperuserPrefixStyle Plain() => new SuperuserPrefixStyle( SuperuserPrefixStyleKind.Preset, "white" );

	/// <summary>"preset:rain" for a preset, anything else is a script; throws as the constructor does.</summary>
	public static SuperuserPrefixStyle Parse( string text )
	{
		text = (text ?? "").Trim();
		if ( SuperuserPrefixTemplate.Find( text, "preset:", 0 ) == 0 ) return new SuperuserPrefixStyle( SuperuserPrefixStyleKind.Preset, text.Substring( 7 ) );
		return new SuperuserPrefixStyle( SuperuserPrefixStyleKind.Script, text );
	}

	/// <summary>The text form <see cref="Parse"/> reads back.</summary>
	public string Text() => Kind == SuperuserPrefixStyleKind.Preset ? "preset:" + Value : Value;

	/// <summary>The script that draws this style.</summary>
	public string Source => Kind == SuperuserPrefixStyleKind.Script ? Value : SuperuserPrefixEffectPresets.Find( Value ).Source;

	/// <summary>The first mistake in the script as "line N: message", or null when it compiles.</summary>
	public string Problem()
	{
		var compilation = SuperuserPrefixEffectCompiler.Compile( Source );
		return compilation.Succeeded ? null : compilation.Diagnostics[0].Describe( compilation.Source );
	}
}
