/// <summary>
/// One pooled row panel of a <see cref="SuperuserTable"/>: made once with a label per column (a player column: an
/// avatar and a label; an icon column: a <see cref="SuperuserTableIconCell"/>) and handed a new row's cells as pages turn and data changes. Each label's text and each avatar
/// is set only when it differs (no rebuild, no reload, nothing made per refresh). A click selects its row, a
/// right-click asks the table for the row's menu, a double-click activates it.
/// </summary>
public sealed class SuperuserTableRowView : Sandbox.UI.Panel
{
	SuperuserTable _table;
	List<Sandbox.UI.Label> _cells = new List<Sandbox.UI.Label>();
	// Per column, the avatar of a player column (null for the others)
	List<SuperuserAvatar> _avatars = new List<SuperuserAvatar>();
	// Per column, the tone class its label has now ("" for none)
	List<string> _tones = new List<string>();
	// Per column, the icons of an icon column (null for the others, whose label is in _cells)
	List<SuperuserTableIconCell> _iconCells = new List<SuperuserTableIconCell>();

	/// <summary>The key of the row it shows ("" while it shows none).</summary>
	public string Key { get; private set; } = "";

	public SuperuserTableRowView( SuperuserTable table )
	{
		_table = table;
		AddClass( "table-row" );
	}

	/// <summary>
	/// Adds a cell for a column: <paramref name="width"/> UI pixels (0: it shares what is left), right-aligned for
	/// numbers; a <paramref name="player"/> cell shows an avatar before its text.
	/// </summary>
	public void AddCell( float width, bool alignRight, bool player )
	{
		if ( !player )
		{
			var cell = AddChild( new Sandbox.UI.Label( "" ) );
			cell.AddClass( "table-cell" );
			SuperuserTable.SizeCell( cell, width, alignRight );
			_cells.Add( cell );
			_avatars.Add( null );
			_tones.Add( "" );
			_iconCells.Add( null );
			return;
		}
		var holder = AddChild<Sandbox.UI.Panel>( "table-cell" );
		holder.AddClass( "player-cell" );
		SuperuserTable.SizeCell( holder, width, false );
		_avatars.Add( holder.AddChild( new SuperuserAvatar() ) );
		var name = holder.AddChild( new Sandbox.UI.Label( "" ) );
		name.AddClass( "player-name" );
		_cells.Add( name );
		_tones.Add( "" );
		_iconCells.Add( null );
	}

	/// <summary>Adds a cell of state icons for an icon column, <paramref name="width"/> UI pixels wide.</summary>
	public void AddIconCell( float width )
	{
		var cell = AddChild( new SuperuserTableIconCell() );
		SuperuserTable.SizeCell( cell, width, false );
		_cells.Add( null );
		_avatars.Add( null );
		_tones.Add( "" );
		_iconCells.Add( cell );
	}

	/// <summary>Shows <paramref name="row"/> (null: none, the panel hides), on the alternate tone when <paramref name="alternate"/>.</summary>
	public void Show( SuperuserTableRow row, bool alternate, bool selected )
	{
		var key = row is null ? "" : row.Key ?? "";
		Key = key;
		SetClass( "hidden", row is null );
		SetClass( "alt", alternate );
		SetClass( "selected", selected );
		if ( row is null ) return;
		for ( int c = 0; c < _cells.Count; c++ ) ShowCell( c, row );
	}

	// A player's picture; a named actor that is no player (a module, the server) gets a glyph instead of an empty square
	static void ShowAvatar( SuperuserAvatar avatar, string steamId, string text )
	{
		if ( steamId != "" || text == "" ) avatar.Show( steamId );
		else avatar.ShowIcon( text.StartsWith( "Module " ) ? "module" : "settings" );
	}

	// One cell: its text, avatar, tone and hover words, each set only when it differs
	void ShowCell( int c, SuperuserTableRow row )
	{
		var icons = _iconCells[c];
		if ( icons is not null )
		{
			icons.Set( row.CellAt( c ), row.ToneAt( c ), row.TipAt( c ) );
			return;
		}
		var label = _cells[c];
		var text = row.CellAt( c );
		if ( label.Text != text ) label.Text = text;
		var avatar = _avatars[c];
		if ( avatar is not null ) ShowAvatar( avatar, row.SteamIdAt( c ), text );
		var tip = row.TipAt( c );
		if ( (label.Tooltip ?? "") != tip )
		{
			label.Tooltip = tip;
			label.TooltipClass = "superuser-tooltip";
		}
		var tone = row.ToneAt( c );
		if ( tone == _tones[c] ) return;
		if ( _tones[c] != "" ) label.RemoveClass( _tones[c] );
		if ( tone != "" ) label.AddClass( tone );
		_tones[c] = tone;
	}

	protected override void OnClick( Sandbox.UI.MousePanelEvent e )
	{
		base.OnClick( e );
		if ( Key != "" ) _table.RowClicked( Key );
	}

	protected override void OnRightClick( Sandbox.UI.MousePanelEvent e )
	{
		base.OnRightClick( e );
		e.StopPropagation();
		if ( Key != "" ) _table.RowRightClicked( Key );
	}

	protected override void OnDoubleClick( Sandbox.UI.MousePanelEvent e )
	{
		base.OnDoubleClick( e );
		if ( Key != "" ) _table.RowDoubleClicked( Key );
	}
}
