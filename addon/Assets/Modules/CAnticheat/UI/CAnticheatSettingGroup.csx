/// <summary>
/// A folding group of settings rows for a list of keys (a check's basic or advanced settings, its exemptions, the
/// strikes): the menu's own setting rows (<see cref="SuperuserMenuSettingRow"/>), built when the keys or the settings
/// the host sent change, otherwise only given their new values.
/// </summary>
public sealed class CAnticheatSettingGroup
{
	const int MostKeys = 64;

	SuperuserPropertySection _section;
	List<string> _keys = new List<string>();
	List<SuperuserPropertyRow> _rows = new List<SuperuserPropertyRow>();
	List<string> _shown = new List<string>();
	string _shape = "";

	public CAnticheatSettingGroup( Sandbox.UI.Panel parent, string title, bool open, string tip )
	{
		_section = parent.AddChild( new SuperuserPropertySection( title, open ) );
		if ( tip != "" ) _section.SetTip( tip );
	}

	public SuperuserPropertySection Section => _section;

	/// <summary>The keys it shows, in order (from the check's row, or fixed).</summary>
	public void SetKeys( List<string> keys )
	{
		_keys.Clear();
		for ( int i = 0; keys is not null && i < keys.Count && i < MostKeys; i++ ) _keys.Add( keys[i] );
	}

	/// <summary>Brings the rows up to the menu's settings: rebuilt when which settings exist changed, else new values only.</summary>
	public void Refresh( SuperuserMenuData data )
	{
		var shape = "";
		for ( int i = 0; i < _keys.Count; i++ )
		{
			var setting = CAnticheatUi.Setting( data, _keys[i] );
			if ( setting is not null ) shape += setting.Key + "|" + setting.Kind + ";";
		}

		if ( shape != _shape )
		{
			_shape = shape;
			Build( data );
			return;
		}

		for ( int i = 0; i < _rows.Count; i++ )
		{
			var keeper = Keeper( _rows[i] );
			if ( keeper is not null ) keeper.Show( CAnticheatUi.Value( data, _shown[i] ) );
		}
	}

	void Build( SuperuserMenuData data )
	{
		for ( int i = 0; i < _rows.Count; i++ ) _rows[i].Delete( true );
		_rows.Clear();
		_shown.Clear();
		_section.Rows.Clear();
		for ( int i = 0; i < _keys.Count; i++ )
		{
			var setting = CAnticheatUi.Setting( data, _keys[i] );
			if ( setting is null ) continue;
			_rows.Add( SuperuserMenuSettingRow.Make( setting, _section ) );
			_shown.Add( setting.Key );
		}

		_section.SetClass( "hidden", _rows.Count == 0 );
	}

	static SuperuserMenuSettingRow Keeper( SuperuserPropertyRow row )
	{
		var count = row.ChildrenCount;
		for ( int i = 0; i < count; i++ )
			if ( row.GetChild( i, false ) is SuperuserMenuSettingRow keeper ) return keeper;
		return null;
	}
}
