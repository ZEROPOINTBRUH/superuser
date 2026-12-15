/// <summary>
/// One map row of the Maps page (pooled: made once, handed a map on each change): a 16:9 thumbnail, the title and the
/// organisation. The thumbnail loads only once the row is in view (<see cref="Reveal"/>) and only when its map changes;
/// a neutral well shows until then.
/// </summary>
public sealed class SuperuserMapsRow : Sandbox.UI.Panel
{
	Sandbox.UI.Panel _thumb;
	Sandbox.UI.Label _title;
	Sandbox.UI.Label _org;
	string _shownThumb = "";
	string _wantedThumb = "";

	/// <summary>The map's ident ("" while the row is unused).</summary>
	public string Ident { get; private set; } = "";

	/// <summary>Whether its thumbnail waits to come into view.</summary>
	public bool Waiting => _wantedThumb != _shownThumb;

	public SuperuserMapsRow()
	{
		AddClass( "maps-row" );
		_thumb = AddChild<Sandbox.UI.Panel>( "maps-row-thumb" );
		_title = SuperuserText.Clip( AddChild( new Sandbox.UI.Label( "" ) ) );
		_title.AddClass( "maps-row-title" );
		_org = SuperuserText.Clip( AddChild( new Sandbox.UI.Label( "" ) ) );
		_org.AddClass( "maps-row-org" );
	}

	/// <summary>Shows a map (null: the row is hidden). <paramref name="tip"/> is its hover text (the command a double click runs).</summary>
	public void Show( SuperuserMapsInfo info, bool alternate, string tip )
	{
		SetClass( "hidden", info is null );
		if ( info is null )
		{
			Ident = "";
			_wantedThumb = _shownThumb;
			return;
		}

		Ident = info.Ident;
		SetClass( "alt", alternate );
		if ( _title.Text != info.Title ) _title.Text = info.Title;
		var org = info.Org != "" ? info.Org : info.Ident;
		if ( _org.Text != org ) _org.Text = org;
		TooltipClass = "superuser-tooltip";
		Tooltip = tip;
		_wantedThumb = info.Thumb ?? "";
		if ( _wantedThumb == "" && _shownThumb != "" ) Reveal();
	}

	/// <summary>The row is in view: its thumbnail loads now (once per map).</summary>
	public void Reveal()
	{
		if ( _wantedThumb == _shownThumb ) return;
		_shownThumb = _wantedThumb;
		if ( _shownThumb == "" ) _thumb.Style.BackgroundImage = null;
		else _thumb.Style.SetBackgroundImage( _shownThumb );
	}

	/// <summary>Lets go of the thumbnail (the page closed).</summary>
	public void Forget()
	{
		_shownThumb = "";
		_wantedThumb = "";
		_thumb.Style.BackgroundImage = null;
	}
}
