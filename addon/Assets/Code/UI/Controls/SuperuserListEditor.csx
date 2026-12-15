/// <summary>
/// A list of short texts edited in place: each item a tone pill with a remove button, and a field under them that adds
/// what is typed on Enter. Items are trimmed, never empty or repeated, hold no comma and at most
/// <see cref="MostItemLength"/> characters, and there are at most <see cref="MostItems"/>; what can't be added stays in
/// the field, marked, with the reason in its tooltip. <see cref="Changed"/> gets the whole list, comma-separated.
/// </summary>
public sealed class SuperuserListEditor : Sandbox.UI.Panel
{
	public const int MostItems = 64;
	public const int MostItemLength = 64;

	Sandbox.UI.Panel _items;
	SuperuserTextField _field;
	List<string> _values = new List<string>();

	/// <summary>The list a reset goes back to, comma-separated.</summary>
	public string Default { get; set; } = "";

	/// <summary>Called with the whole list, comma-separated, after the admin adds or removes an item.</summary>
	public System.Action<string> Changed { get; set; }

	public SuperuserListEditor( string placeholder )
	{
		AddClass( "superuser-list-editor" );
		_items = AddChild<Sandbox.UI.Panel>( "list-items" );
		_field = AddChild( new SuperuserTextField() );
		_field.AddClass( "superuser-field" );
		_field.AddClass( "list-add" );
		_field.Placeholder = placeholder ?? "";
		_field.MaxLength = MostItemLength;
		_field.TooltipClass = "superuser-tooltip";
		System.Func<string, bool> keys = Key;
		_field.Keys = keys;
	}

	/// <summary>The list, comma-separated.</summary>
	public string Value => string.Join( ",", _values );

	/// <summary>Shows <paramref name="list"/> (comma-separated); <paramref name="notify"/> calls <see cref="Changed"/> when it differs.</summary>
	public void Set( string list, bool notify )
	{
		var before = Value;
		_values = Split( list );
		Rebuild();
		if ( notify && Value != before ) Notify();
	}

	bool Key( string button )
	{
		if ( button != "enter" && button != "pad_enter" ) return false;
		Add( _field.Text );
		return true;
	}

	void Add( string text )
	{
		var item = (text ?? "").Trim();
		var refusal = Refusal( item );
		_field.SetClass( "invalid", refusal != "" );
		_field.Tooltip = refusal;
		if ( refusal != "" ) return;
		_values.Add( item );
		_field.Text = "";
		Rebuild();
		Notify();
	}

	string Refusal( string item )
	{
		if ( item == "" ) return "Type an item first.";
		if ( item.Contains( ',' ) ) return "An item can't hold a comma.";
		if ( item.Length > MostItemLength ) return "An item is at most " + MostItemLength + " characters.";
		if ( _values.Contains( item ) ) return "It's already in the list.";
		if ( _values.Count >= MostItems ) return "The list holds at most " + MostItems + " items.";
		return "";
	}

	void Remove( string item )
	{
		if ( !_values.Remove( item ) ) return;
		Rebuild();
		Notify();
	}

	void Rebuild()
	{
		_items.DeleteChildren( true );
		for ( int i = 0; i < _values.Count && i < MostItems; i++ ) AddPill( _values[i] );
		_items.SetClass( "hidden", _values.Count == 0 );
	}

	void AddPill( string item )
	{
		var pill = _items.AddChild<Sandbox.UI.Panel>( "list-item" );
		pill.AddChild( new Sandbox.UI.Label( item ) ).AddClass( "list-item-text" );
		System.Action remove = () => { Remove( item ); };
		pill.AddChild( new SuperuserIconButton( "close", "Remove " + item, "", remove ) );
	}

	void Notify()
	{
		var changed = Changed;
		if ( changed is not null ) changed( Value );
	}

	// Trimmed, without empty items or repeats, in order, at most MostItems
	static List<string> Split( string list )
	{
		var items = new List<string>();
		var parts = (list ?? "").Split( ',' );
		for ( int i = 0; i < parts.Length && items.Count < MostItems; i++ )
		{
			var item = parts[i].Trim();
			if ( item != "" && !items.Contains( item ) ) items.Add( item );
		}
		return items;
	}
}
