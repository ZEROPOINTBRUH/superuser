/// <summary>
/// The picked map beside the list: a large thumbnail, the title, who made it, the summary and the ident, then what
/// can be done with it: change to it (restart, when it is the map being played) and keep it as a favourite (owners).
/// Commands show in the buttons' tooltips only.
/// </summary>
public sealed class SuperuserMapsDetail : Sandbox.UI.Panel
{
	Sandbox.UI.Panel _thumb;
	Sandbox.UI.Label _title;
	Sandbox.UI.Label _org;
	Sandbox.UI.Label _summary;
	Sandbox.UI.Label _ident;
	Sandbox.UI.Label _empty;
	Sandbox.UI.Panel _card;
	SuperuserButton _change;
	SuperuserButton _favourite;
	string _thumbShown = "";

	/// <summary>The map shown ("" for none).</summary>
	public SuperuserMapsInfo Map { get; private set; }

	/// <summary>Whether the map shown is the one being played (the change button restarts it).</summary>
	public bool IsCurrent { get; private set; }

	/// <summary>Whether the map shown is a favourite (the favourite button takes it off).</summary>
	public bool IsFavourite { get; private set; }

	public SuperuserMapsDetail( System.Action change, System.Action favourite )
	{
		AddClass( "maps-detail" );
		_empty = AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( "Pick a map to see it here." ) ) );
		_empty.AddClass( "maps-quiet" );
		_card = AddChild<Sandbox.UI.Panel>( "maps-detail-card" );
		_thumb = _card.AddChild<Sandbox.UI.Panel>( "maps-detail-thumb" );
		_title = SuperuserText.Clip( _card.AddChild( new Sandbox.UI.Label( "" ) ) );
		_title.AddClass( "maps-detail-title" );
		_org = SuperuserText.Clip( _card.AddChild( new Sandbox.UI.Label( "" ) ) );
		_org.AddClass( "maps-detail-org" );
		_summary = SuperuserText.Clamp( _card.AddChild( new Sandbox.UI.Label( "" ) ), 4, 18f );
		_summary.AddClass( "maps-detail-summary" );
		_ident = SuperuserText.Clip( _card.AddChild( new Sandbox.UI.Label( "" ) ) );
		_ident.AddClass( "maps-detail-ident" );
		var actions = _card.AddChild<Sandbox.UI.Panel>( "maps-detail-actions" );
		_change = actions.AddChild( new SuperuserButton( SuperuserLocale.Text( "Change map" ), "primary", change ) );
		_favourite = actions.AddChild( new SuperuserButton( SuperuserLocale.Text( "Favourite" ), "secondary", favourite ) );
		_card.SetClass( "hidden", true );
	}

	/// <summary>
	/// Shows a map (null: none picked). <paramref name="busy"/>: a map change is under way (changing waits);
	/// <paramref name="mayFavourite"/>: this admin keeps the favourites.
	/// </summary>
	public void Show( SuperuserMapsInfo map, bool current, bool favourite, bool busy, bool mayFavourite )
	{
		Map = map;
		IsCurrent = current;
		IsFavourite = favourite;
		_empty.SetClass( "hidden", map is not null );
		_card.SetClass( "hidden", map is null );
		if ( map is null ) return;

		_title.Text = map.Title;
		_org.Text = map.Org != "" ? "By " + map.Org : "";
		_summary.Text = map.Summary;
		_ident.Text = map.Ident;
		if ( map.Thumb != _thumbShown )
		{
			_thumbShown = map.Thumb;
			if ( _thumbShown == "" ) _thumb.Style.BackgroundImage = null;
			else _thumb.Style.SetBackgroundImage( _thumbShown );
		}

		_change.Text = SuperuserLocale.Text( current ? "Restart" : "Change map" );
		_change.SetEnabled( !busy, busy ? SuperuserLocale.Text( "A map change is already under way." ) : "" );
		_favourite.SetClass( "hidden", !mayFavourite );
		_favourite.Text = SuperuserLocale.Text( favourite ? "Unfavourite" : "Favourite" );
		_favourite.Tooltip = (favourite ? "/unfavouritemap " : "/favouritemap ") + map.Ident;
	}

	/// <summary>Lets go of the thumbnail (the page closed).</summary>
	public void Forget()
	{
		_thumbShown = "";
		_thumb.Style.BackgroundImage = null;
		Show( null, false, false, false, false );
	}
}
