/// <summary>
/// One prefix in the Prefixes page's list (pooled: made once, handed a prefix on each change): its line drawn live as
/// the staff member's own name, and its id. Clicking picks it for the editor.
/// </summary>
public sealed class SuperuserPrefixesRow : Sandbox.UI.Panel
{
	SuperuserPrefixesPreview _preview;
	Sandbox.UI.Label _id;
	SuperuserPrefixesEntry _entry;

	/// <summary>The prefix shown (null while the row is unused).</summary>
	public SuperuserPrefix Prefix { get; private set; }

	public SuperuserPrefixesRow()
	{
		AddClass( "prefixes-row" );
		_preview = AddChild( new SuperuserPrefixesPreview() );
		_preview.AddClass( "prefixes-row-line" );
		_id = SuperuserText.Clip( AddChild( new Sandbox.UI.Label( "" ) ) );
		_id.AddClass( "prefixes-row-id" );
	}

	/// <summary>Shows a prefix (null hides the row), its preview drawn by <paramref name="view"/> (null: plain).</summary>
	public void Show( SuperuserPrefix prefix, SuperuserPrefixesView view, string name, bool alternate, bool picked )
	{
		Release( view );
		Prefix = prefix;
		SetClass( "hidden", prefix is null );
		if ( prefix is null ) return;
		SetClass( "alt", alternate );
		SetClass( "picked", picked );
		_id.Text = prefix.Id;
		_entry = view is null ? null : view.Preview( prefix, name );
		_preview.Follow( _entry, prefix.Format( name ) );
	}

	public void Pick( bool picked )
	{
		SetClass( "picked", picked );
	}

	/// <summary>Its preview goes (the page hid or the row shows another prefix).</summary>
	public void Release( SuperuserPrefixesView view )
	{
		if ( view is not null && _entry is not null ) view.ReleasePreview( _entry );
		_entry = null;
	}
}
