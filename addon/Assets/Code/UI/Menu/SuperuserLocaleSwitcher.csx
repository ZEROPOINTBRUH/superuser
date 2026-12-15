/// <summary>
/// Compact language switcher placed above Search at the bottom of the left sidebar rail when Localization is enabled.
/// Shows a globe icon, the active language's native name, and a quiet uppercase code tag; clicking opens a raised
/// popover listing Server default plus all 8 languages.
/// </summary>
public sealed class SuperuserLocaleSwitcher : Sandbox.UI.Panel
{
	SuperuserPopover _popover;

	public SuperuserLocaleSwitcher()
	{
		AddClass( "rail-entry" );
		AddClass( "rail-language" );
		var active = SuperuserLocale.Code();
		var native = SuperuserLocale.NativeName( active );
		SuperuserIcons.Add( this, "globe" ).AddClass( "rail-icon" );
		var name = SuperuserText.Clip( AddChild( new Sandbox.UI.Label( native ) ) );
		name.AddClass( "rail-lang-name" );
		if ( SuperuserLocale.HasCjkCharacters( native ) ) name.AddClass( "superuser-cjk" );
		AddChild( new Sandbox.UI.Label( SuperuserLocale.ShortCode( active ) ) ).AddClass( "rail-lang-code" );
		Tooltip = SuperuserLocale.Text( "Language" ) + "\n/language <code>";
		TooltipClass = "superuser-tooltip";
		System.Action click = Toggle;
		AddEventListener( "onclick", click );
	}

	void Toggle()
	{
		if ( _popover is not null && _popover.IsOpen )
		{
			_popover.Close();
			_popover = null;
			RemoveClass( "open" );
			return;
		}
		Open();
	}

	void Open()
	{
		var popover = SuperuserPopover.Below( this );
		popover.AddClass( "dropdown-popover" );
		popover.AddClass( "lang-popover" );
		popover.Gap = 6f;
		_popover = popover;
		AddClass( "open" );
		System.Action closed = () => { RemoveClass( "open" ); _popover = null; };
		popover.Layer.Closed = closed;

		var list = popover.AddChild<Sandbox.UI.Panel>( "dropdown-list lang-list" );
		var overrideCode = SuperuserLocale.OverrideCode();
		var serverLabel = SuperuserLocale.Format( "Server default ({0})", SuperuserLocale.NativeName( SuperuserLocale.ServerDefault() ), null, null );
		AddRow( list, "default", serverLabel, "AUTO", overrideCode == "" );
		list.AddChild<Sandbox.UI.Panel>( "lang-sep" );

		var codes = SuperuserLocale.Codes();
		for ( int i = 0; i < codes.Count && i < SuperuserLocale.LanguageCount; i++ )
		{
			var code = codes[i];
			AddRow( list, code, SuperuserLocale.NativeName( code ), code.ToUpperInvariant(), overrideCode == code );
		}
	}

	void AddRow( Sandbox.UI.Panel list, string value, string label, string hint, bool selected )
	{
		var row = list.AddChild<Sandbox.UI.Panel>( "option lang-option" );
		row.SetClass( "selected", selected );
		var check = SuperuserIcons.Add( row, "check" );
		check.AddClass( "lang-check" );
		check.SetClass( "shown", selected );
		var text = SuperuserText.Clip( row.AddChild( new Sandbox.UI.Label( label ) ) );
		text.AddClass( "option-text" );
		if ( SuperuserLocale.HasCjkCharacters( label ) ) text.AddClass( "superuser-cjk" );
		row.AddChild( new Sandbox.UI.Label( hint ) ).AddClass( "option-hint" );
		System.Action pick = () => Pick( value );
		row.AddEventListener( "onclick", pick );
	}

	void Pick( string value )
	{
		if ( _popover is not null ) _popover.Close();
		_popover = null;
		RemoveClass( "open" );
		SuperuserLocaleMemory.Set( value );
	}
}
