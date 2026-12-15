/// <summary>
/// One property, 28px: its name on the left (about 40%), its control on the right (a slider, a dropdown, a toggle or
/// any panel), and an optional one-line hint under the name. The row lifts a tone under the mouse; a value changed
/// from its default lights the section's reset and, on settings pages, the row's own reset.
/// Right-clicking asks the owner for its menu (Copy, Paste, Reset). Values travel as strings, so one clipboard serves
/// every kind.
/// </summary>
public sealed class SuperuserPropertyRow : Sandbox.UI.Panel
{
	// A slider's value travels as whole hundred-thousandths: integers read the same in every culture, and
	// scripts can't reach CultureInfo
	const float SliderUnits = 100000f;

	string _searchText;
	Sandbox.UI.Panel _line;
	Sandbox.UI.Panel _name;
	Sandbox.UI.Label _hint;
	SuperuserIconButton _reset;

	/// <summary>The property's name.</summary>
	public string Title { get; private set; }

	/// <summary>What can be pasted into it: only a value copied from a property of the same kind.</summary>
	public string Kind { get; private set; }

	public SuperuserSlider Slider { get; private set; }
	public SuperuserDropdown Dropdown { get; private set; }
	public SuperuserToggle Toggle { get; private set; }

	/// <summary>Called when it is right-clicked.</summary>
	public System.Action<SuperuserPropertyRow> MenuRequested { get; set; }

	/// <summary>
	/// For a control put on with <see cref="AddControl"/> (a colour swatch): whether it is off its default (the section's
	/// reset) and how it goes back (double-click, the section's reset). Null: neither.
	/// </summary>
	public System.Func<bool> ChangedWhen { get; set; }
	public System.Action ResetWith { get; set; }

	public SuperuserPropertyRow( string title, string kind )
	{
		Title = title;
		Kind = kind;
		_searchText = title.ToLowerInvariant();
		AddClass( "superuser-row" );
		// One wrapping row: the name, the control(s) beside it, the hint on a line of its own under them (older pages
		// add their controls and hints straight into the row)
		_line = this;
		_name = AddChild<Sandbox.UI.Panel>( "row-label" );
		_name.AddChild( new Sandbox.UI.Label( title ) ).AddClass( "row-name" );
		_name.Tooltip = title + "\n" + SuperuserLocale.Text( "Double-click to reset" );
		_name.TooltipClass = "superuser-tooltip";
		System.Action reset = Reset;
		_name.AddEventListener( "ondoubleclick", reset );
	}

	/// <summary>A line under the name in secondary text (what is wrong, in place); "" hides it. Plain help goes in <see cref="SetTip"/>.</summary>
	public void SetHint( string hint )
	{
		hint = hint ?? "";
		if ( _hint is null )
		{
			if ( hint == "" ) return;
			_hint = AddChild( new Sandbox.UI.Label( "" ) );
			_hint.AddClass( "row-hint" );
		}
		_hint.Text = hint;
		_hint.SetClass( "hidden", hint == "" );
		_searchText = (Title + " " + hint).ToLowerInvariant();
	}

	/// <summary>Help for the property in its name's tooltip (no line under it): for pages that keep rows to one line.</summary>
	public void SetTip( string tip )
	{
		_name.Tooltip = tip == "" ? Title + "\n" + SuperuserLocale.Text( "Double-click to reset" ) : Title + "\n" + tip + "\n" + SuperuserLocale.Text( "Double-click to reset" );
		_searchText = (Title + " " + tip).ToLowerInvariant();
	}

	public SuperuserSlider AddSlider()
	{
		Slider = _line.AddChild( new SuperuserSlider() );
		return Slider;
	}

	public SuperuserDropdown AddDropdown()
	{
		Dropdown = _line.AddChild( new SuperuserDropdown() );
		// A row's values are mono
		Dropdown.Mono = true;
		return Dropdown;
	}

	public SuperuserToggle AddToggle()
	{
		Toggle = _line.AddChild( new SuperuserToggle() );
		AddClass( "with-toggle" );
		return Toggle;
	}

	/// <summary>Puts any control on the right.</summary>
	public Sandbox.UI.Panel AddControl( Sandbox.UI.Panel control )
	{
		AddChild( control );
		return control;
	}

	public string Value
	{
		get
		{
			if ( Slider is not null ) return ((int)MathF.Round( Slider.Value * SliderUnits )).ToString();
			if ( Toggle is not null ) return Toggle.Value ? "1" : "0";
			return Dropdown is not null ? Dropdown.Value : "";
		}
	}

	/// <summary>Whether its value is off its default.</summary>
	public bool IsChanged
	{
		get
		{
			var changed = ChangedWhen;
			if ( changed is not null ) return changed();
			if ( Slider is not null ) return MathF.Abs( Slider.Value - Slider.Default ) > (Slider.Max - Slider.Min) * 0.0005f;
			if ( Toggle is not null ) return Toggle.Value != Toggle.Default;
			if ( Dropdown is not null ) return Dropdown.Value != Dropdown.Default;
			return false;
		}
	}

	/// <summary>
	/// Sets a value as if you had picked it. Takes only what <see cref="Value"/> gives for a property of the same
	/// <see cref="Kind"/>, so a slider always gets a number it wrote itself.
	/// </summary>
	public void Paste( string value )
	{
		if ( Slider is not null ) Slider.Set( int.Parse( value ) / SliderUnits, true );
		if ( Toggle is not null ) Toggle.Set( value == "1", true );
		if ( Dropdown is not null ) Dropdown.Set( value, true );
	}

	// Allocate only for modified rows. The reserved space keeps the track steady during a drag.
	public void ShowReset( bool show )
	{
		if ( _reset is null && show )
		{
			System.Action reset = Reset;
			_reset = AddChild( new SuperuserIconButton( "reset", SuperuserLocale.Format( "Reset {0}", Title, null, null ), "", reset ) );
			_reset.AddClass( "row-reset" );
		}
		if ( _reset is not null && _reset.HasClass( "hidden" ) == show ) _reset.SetClass( "hidden", !show );
	}

	/// <summary>Back to its default.</summary>
	public void Reset()
	{
		var reset = ResetWith;
		if ( reset is not null ) reset();
		else if ( Slider is not null ) Slider.Set( Slider.Default, true );
		else if ( Toggle is not null ) Toggle.Set( Toggle.Default, true );
		else if ( Dropdown is not null ) Dropdown.Set( Dropdown.Default, true );
	}

	/// <summary>Is <paramref name="query"/> (lower case) in its name or hint?</summary>
	public bool Matches( string query ) => query == "" || _searchText.Contains( query );

	// The whole row is the target: a click on a toggle's row flips it
	protected override void OnClick( Sandbox.UI.MousePanelEvent e )
	{
		base.OnClick( e );
		if ( Toggle is not null && !Toggle.HasHovered ) Toggle.Flip();
	}

	protected override void OnRightClick( Sandbox.UI.MousePanelEvent e )
	{
		base.OnRightClick( e );
		var menu = MenuRequested;
		if ( menu is not null ) menu( this );
		e.StopPropagation();
	}
}
