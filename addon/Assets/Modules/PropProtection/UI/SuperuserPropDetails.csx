/// <summary>Selected asset, with only the metadata the source supplied.</summary>
public sealed class SuperuserPropDetails : Sandbox.UI.Panel
{
	SuperuserPropBrowser _browser;
	Sandbox.UI.Panel _picture;
	Sandbox.UI.IconPanel _icon;
	Sandbox.UI.Label _title;
	Sandbox.UI.Label _key;
	Sandbox.UI.Label _description;
	Sandbox.UI.Label _origin;
	Sandbox.UI.Label _created;
	Sandbox.UI.Label _updated;
	SuperuserButton _link;
	SuperuserButton _edit;
	Sandbox.UI.Label _editIcon;
	SuperuserPropAsset _asset;

	public SuperuserPropDetails( SuperuserPropBrowser browser )
	{
		_browser = browser;
		AddClass( "prop-details hidden" );
		var scroll = AddChild<Sandbox.UI.Panel>( "prop-overview superuser-scroll" );
		_picture = scroll.AddChild<Sandbox.UI.Panel>( "prop-picture" );
		_icon = _picture.AddChild( new Sandbox.UI.IconPanel( "inventory_2" ) );
		_title = scroll.AddChild( new Sandbox.UI.Label( "" ) );
		_title.AddClass( "prop-title" );
		_key = SuperuserText.Clip( scroll.AddChild( new Sandbox.UI.Label( "" ) ) );
		_key.AddClass( "prop-id" );
		_origin = scroll.AddChild( new Sandbox.UI.Label( "" ) );
		_description = SuperuserText.Clamp( scroll.AddChild( new Sandbox.UI.Label( "" ) ), 5, 17 );
		_created = scroll.AddChild( new Sandbox.UI.Label( "" ) );
		_updated = scroll.AddChild( new Sandbox.UI.Label( "" ) );
		System.Action visit = Visit;
		_link = AddChild( new SuperuserButton( "", "ghost", visit ) );
		SuperuserIcons.Add( _link, "pop-out" ).Style.MarginLeft = 6;
		System.Action edit = () => { _browser.Edit( _asset ); };
		_edit = AddChild( new SuperuserButton( "", "secondary", edit ) );
		_editIcon = SuperuserIcons.Add( _edit, "ban" );
		_editIcon.Style.MarginLeft = 6;
	}

	void Visit()
	{
		if ( _asset is null ) return;
		var link = _asset.Url;
		if ( link.StartsWith( "https://sbox.game/" ) || link.StartsWith( "https://steamcommunity.com/sharedfiles/filedetails/?id=" ) ) Game.Overlay.OpenUrl( link );
	}

	public void Show( SuperuserPropAsset asset )
	{
		_asset = asset;
		SetClass( "hidden", asset is null );
		_picture.Style.BackgroundImage = null;
		_icon.RemoveClass( "hidden" );
		if ( asset is null ) return;
		_picture.Parent.ScrollOffset = Vector2.Zero;
		_icon.Text = _browser.IconFor( asset );
		_title.Text = asset.Title;
		_key.Text = asset.Key;
		Line( _description, "", asset.Summary );
		Line( _origin, asset.Author == "" || asset.Source == "" ? "" : asset.Source + "  /  ", asset.Author == "" ? asset.Source : asset.Author );
		Line( _created, "Created: ", asset.Created );
		Line( _updated, "Updated: ", asset.Updated );
		_link.SetClass( "hidden", asset.Url == "" );
		_link.Text = asset.Url.StartsWith( "https://steamcommunity.com/" ) ? "Steam Workshop" : "sbox.game";
		_link.Tooltip = asset.Url;
		Refresh();
	}

	public void ShowPicture( Texture texture )
	{
		_picture.Style.SetBackgroundImage( texture );
		_icon.AddClass( "hidden" );
	}

	static void Line( Sandbox.UI.Label label, string prefix, string value )
	{
		label.SetClass( "hidden", string.IsNullOrWhiteSpace( value ) );
		label.Text = prefix + value;
	}

	public void Refresh()
	{
		if ( _asset is null ) return;
		var action = _browser.ActionFor( _asset );
		_edit.Text = SuperuserLocale.Text( action );
		_edit.SetClass( "destructive", action == "Block" );
		SuperuserIcons.Set( _editIcon, action == "Block" ? "ban" : "unlock" );
		_edit.SetEnabled( !_browser.Busy && action != "Blocked by rule", _browser.Busy ? "Saving..." : "Manage this rule in Blocked." );
	}
}
