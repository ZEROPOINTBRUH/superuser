/// <summary>
/// A table cell of state icons (<see cref="SuperuserTable.AddIconColumn"/>): up to <see cref="MostIcons"/> small line
/// icons side by side, each in its status colour with its own hover words ("Gagged: 23 min left, by Lisa"). Its row
/// gives the icon names separated by single spaces in the cell's text ("ban mic-off"), their tones in the same order in
/// <c>Tones</c> ("error warn") and their hover words in <c>Tips</c>, one per icon separated by '\n'. The icon panels
/// are made once; a refresh with the same three strings touches nothing.
/// </summary>
public sealed class SuperuserTableIconCell : Sandbox.UI.Panel
{
	/// <summary>Most icons a cell shows.</summary>
	public const int MostIcons = 4;

	List<Sandbox.UI.Label> _icons = new List<Sandbox.UI.Label>();
	List<string> _tones = new List<string>();
	string _names = "";
	string _toneText = "";
	string _tipText = "";

	public SuperuserTableIconCell()
	{
		AddClass( "table-cell" );
		AddClass( "icon-cell" );
		for ( int i = 0; i < MostIcons; i++ )
		{
			var icon = SuperuserIcons.Add( this, "" );
			icon.AddClass( "state-icon" );
			icon.AddClass( "hidden" );
			icon.TooltipClass = "superuser-tooltip";
			_icons.Add( icon );
			_tones.Add( "" );
		}
	}

	/// <summary>Shows the icons <paramref name="names"/> names, coloured by <paramref name="tones"/>, with <paramref name="tips"/> on hover.</summary>
	public void Set( string names, string tones, string tips )
	{
		names = names ?? "";
		tones = tones ?? "";
		tips = tips ?? "";
		if ( names == _names && tones == _toneText && tips == _tipText ) return;
		_names = names;
		_toneText = tones;
		_tipText = tips;
		var nameParts = names.Trim().Split( ' ' );
		var toneParts = tones.Trim().Split( ' ' );
		var tipParts = tips.Split( '\n' );
		var count = names.Trim() == "" ? 0 : nameParts.Length;
		for ( int i = 0; i < MostIcons; i++ )
		{
			var icon = _icons[i];
			var shown = i < count;
			icon.SetClass( "hidden", !shown );
			if ( !shown ) continue;
			SuperuserIcons.Set( icon, nameParts[i] );
			var tone = i < toneParts.Length ? toneParts[i] : "";
			if ( _tones[i] != tone )
			{
				if ( _tones[i] != "" ) icon.RemoveClass( _tones[i] );
				if ( tone != "" ) icon.AddClass( tone );
				_tones[i] = tone;
			}
			var tip = i < tipParts.Length ? tipParts[i] : "";
			icon.Tooltip = tip;
		}
	}
}
