/// <summary>
/// A segmented control (or tabs, with the "tabs" class): a full-width row of equal cells in one filled well, for 2 to
/// 5 options instead of a dropdown. Inactive cells are dimmer text; the active one is a lighter tone with full text at
/// a heavier weight (selection by tone and weight, no lines). An optional icon per cell. Values are strings.
/// </summary>
public sealed class SuperuserSegmented : Sandbox.UI.Panel
{
	List<string> _values = new List<string>();
	List<Sandbox.UI.Panel> _cells = new List<Sandbox.UI.Panel>();

	public string Value { get; private set; } = "";

	/// <summary>Told the new value when you pick one.</summary>
	public System.Action<string> Changed { get; set; }

	public SuperuserSegmented()
	{
		AddClass( "superuser-segmented" );
	}

	/// <summary>Adds an option; <paramref name="icon"/> ("" for none) goes before its label, <paramref name="hint"/> in its tooltip.</summary>
	public Sandbox.UI.Panel Add( string value, string label, string icon, string hint )
	{
		var cell = AddChild<Sandbox.UI.Panel>( "cell" );
		if ( icon != "" ) SuperuserIcons.Add( cell, icon );
		if ( label != "" ) cell.AddChild( new Sandbox.UI.Label( label ) ).AddClass( "cell-label" );
		if ( hint != "" ) cell.Tooltip = hint;
		System.Action pick = () => Set( value, true );
		cell.AddEventListener( "onclick", pick );
		_values.Add( value );
		_cells.Add( cell );
		Show();
		return cell;
	}

	public void Set( string value, bool notify )
	{
		var changed = value != Value;
		Value = value;
		Show();
		var told = Changed;
		if ( notify && changed && told is not null ) told( value );
	}

	void Show()
	{
		var index = _values.IndexOf( Value );
		for ( int i = 0; i < _cells.Count; i++ ) _cells[i].SetClass( "active", i == index );
	}
}
