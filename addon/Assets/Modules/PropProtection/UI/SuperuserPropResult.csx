/// <summary>A reusable search result. Its action is separate from clicking through to the preview.</summary>
public sealed class SuperuserPropResult : Sandbox.UI.Panel
{
	SuperuserPropBrowser _browser;
	Sandbox.UI.Panel _thumb;
	Sandbox.UI.IconPanel _icon;
	Sandbox.UI.Label _title;
	Sandbox.UI.Label _key;
	SuperuserIconButton _action;
	public Texture Picture { get; private set; }
	bool _requested;
	public SuperuserPropAsset Asset { get; private set; }

	public SuperuserPropResult( SuperuserPropBrowser browser, int index )
	{
		_browser = browser;
		AddClass( "prop-result hidden" );
		_thumb = AddChild<Sandbox.UI.Panel>( "prop-thumb" );
		_icon = _thumb.AddChild( new Sandbox.UI.IconPanel( "inventory_2" ) );
		var words = AddChild<Sandbox.UI.Panel>( "prop-words" );
		_title = SuperuserText.Clip( words.AddChild( new Sandbox.UI.Label( "" ) ) );
		_title.AddClass( "prop-title" );
		_key = SuperuserText.Clip( words.AddChild( new Sandbox.UI.Label( "" ) ) );
		_key.AddClass( "prop-id" );
		System.Action edit = () => { _browser.Edit( Asset ); };
		_action = AddChild( new SuperuserIconButton( "ban", "Block", "", edit ) );
		System.Action select = () => { _browser.Select( index ); };
		AddEventListener( "onclick", select );
	}

	public void Show( SuperuserPropAsset asset )
	{
		if ( asset != Asset )
		{
			_requested = false;
			Picture = null;
			_thumb.Style.BackgroundImage = null;
		}
		Asset = asset;
		SetClass( "hidden", asset is null );
		if ( asset is null ) return;
		_title.Text = asset.Title;
		_key.Text = asset.Key;
		_icon.Text = _browser.IconFor( asset );
		_icon.SetClass( "hidden", Picture is not null );
		Refresh();
	}

	public void Refresh()
	{
		if ( Asset is null ) return;
		var action = _browser.ActionFor( Asset );
		var blocked = action != "Block";
		SetClass( "blocked", blocked );
		_action.SetIcon( blocked ? "unlock" : "ban" );
		_action.Rename( SuperuserLocale.Text( action ) + ": " + Asset.Title );
		_action.SetEnabled( !_browser.Busy && action != "Blocked by rule", _browser.Busy ? "Saving..." : "Manage this rule in Blocked." );
	}

	public Task Reveal( Rect visible )
	{
		if ( _requested || Asset is null || Asset.Thumb == "" ) return null;
		var rect = Box.Rect;
		if ( !HasClass( "selected" ) && (rect.Height <= 0 || rect.Bottom <= visible.Top || rect.Top >= visible.Bottom) ) return null;
		_requested = true;
		return LoadPicture( Asset );
	}

	async Task LoadPicture( SuperuserPropAsset wanted )
	{
		var texture = await Texture.LoadAsync( wanted.Thumb );
		if ( !IsValid || Asset != wanted || !texture.IsValid() || texture.IsError ) return;
		Picture = texture;
		_thumb.Style.SetBackgroundImage( texture );
		_icon.AddClass( "hidden" );
		if ( HasClass( "selected" ) ) _browser.ShowPicture( texture );
	}
}
