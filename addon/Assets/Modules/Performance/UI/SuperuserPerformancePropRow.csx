/// <summary>A pooled ranking row. Its cleanup action is separate from opening the owner's profile.</summary>
public sealed class SuperuserPerformancePropRow : Sandbox.UI.Panel
{
	Sandbox.UI.Panel _modelCell;
	Sandbox.UI.Panel _picture;
	Sandbox.UI.IconPanel _fallback;
	Sandbox.UI.Label _title;
	Sandbox.UI.Panel _owner;
	SuperuserAvatar _avatar;
	Sandbox.UI.Label _name;
	Sandbox.UI.Label _props;
	Sandbox.UI.Label _awake;
	Sandbox.UI.Label _spawns;
	SuperuserButton _clean;
	JsonObject _item;
	string _path = "";
	bool _requested;
	bool _profiles;

	public SuperuserPerformancePropRow( SuperuserPerformanceProps view, int index )
	{
		AddClass( "table-row" );
		SetClass( "alt", index % 2 == 1 );
		_modelCell = AddChild<Sandbox.UI.Panel>( "table-cell grow player-cell perf-model" );
		_owner = AddChild<Sandbox.UI.Panel>( "table-cell grow player-cell perf-owner" );
		_avatar = _owner.AddChild( new SuperuserAvatar() );
		_name = _owner.AddChild( new Sandbox.UI.Label( "", "player-name" ) );
		_owner.TooltipClass = "superuser-tooltip";
		_props = AddChild( new Sandbox.UI.Label( "", "table-cell right perf-number" ) );
		_awake = AddChild( new Sandbox.UI.Label( "", "table-cell right perf-number perf-player" ) );
		_spawns = AddChild( new Sandbox.UI.Label( "", "table-cell right perf-rate perf-player" ) );
		System.Action clean = () => { if ( _item is not null ) view.Confirm( _item ); };
		_clean = AddChild( new SuperuserButton( SuperuserLocale.Text( "Clean up" ), "ghost destructive perf-action", clean ) );
	}

	public void Show( JsonObject item, bool profiles, string blocked )
	{
		_item = item;
		var model = item["model"] is not null;
		var id = item["id"].ToString();
		_profiles = profiles && id != "";
		SetClass( "hidden", false );
		SetClass( "perf-profile", _profiles );
		_avatar.Show( id );
		var name = item[model ? "owners" : "name"].ToString();
		if ( _name.Text != name ) _name.Text = name;
		_owner.Tooltip = _profiles ? SuperuserLocale.Text( model ? "Open the top owner's profile" : "Open player profile" ) : "";
		var count = item[model ? "count" : "props"].ToString();
		if ( _props.Text != count ) _props.Text = count;
		if ( model )
		{
			ShowModel( item["model"].ToString(), item["title"].ToString() );
			if ( blocked == "" && string.IsNullOrEmpty( item["token"]?.ToString() ) ) blocked = SuperuserLocale.Text( "This model can't be cleaned up." );
		}
		else
		{
			var awake = item["awake"].ToString();
			var spawns = item["spawns"].ToString();
			if ( _awake.Text != awake ) _awake.Text = awake;
			if ( _spawns.Text != spawns ) _spawns.Text = spawns;
			if ( blocked == "" && count == "0" ) blocked = SuperuserLocale.Text( "This player has no props left." );
		}
		_clean.SetEnabled( blocked == "", blocked );
		if ( blocked == "" ) _clean.Tooltip = SuperuserLocale.Text( model ? "Remove this model across owners (/cleanmodel)" : "Remove this player's props (/cleanprops)" );
	}

	protected override void OnClick( Sandbox.UI.MousePanelEvent e )
	{
		base.OnClick( e );
		if ( !_profiles || _item is null || (_path != "" && !_owner.HasHovered) ) return;
		SuperuserMenuSections.PlayerWindow( this, _avatar.SteamId );
	}

	public void Clear()
	{
		AddClass( "hidden" );
		_item = null;
		_avatar.Show( "" );
		if ( _path == "" ) return;
		_path = "";
		_picture.Style.BackgroundImage = null;
	}

	void ShowModel( string path, string title )
	{
		if ( _picture is null )
		{
			_picture = _modelCell.AddChild<Sandbox.UI.Panel>( "perf-thumbnail" );
			_fallback = _picture.AddChild( new Sandbox.UI.IconPanel( "inventory_2" ) );
			_title = _modelCell.AddChild( new Sandbox.UI.Label( "", "player-name" ) );
			_modelCell.TooltipClass = "superuser-tooltip";
		}
		if ( _title.Text != title ) _title.Text = title;
		if ( path == _path ) return;
		_path = path;
		_modelCell.Tooltip = path;
		_picture.Style.BackgroundImage = null;
		_fallback.RemoveClass( "hidden" );
		_requested = false;
	}

	/// <summary>Ask for an installed model's picture once it scrolls into view. No cloud fetches.</summary>
	public Task Reveal( Rect visible )
	{
		if ( _requested || _path == "" ) return null;
		var rect = Box.Rect;
		if ( rect.Bottom <= visible.Top || rect.Top >= visible.Bottom ) return null;
		_requested = true;
		if ( !_path.EndsWith( ".vmdl" ) || _path.Contains( ':' ) || _path.Contains( ".." ) || _path.StartsWith( "/" ) ) return null;
		if ( !FileSystem.Mounted.FileExists( _path + "_c" ) && !FileSystem.Mounted.FileExists( _path ) ) return null;
		return LoadPicture( _path );
	}

	async Task LoadPicture( string path )
	{
		var texture = await Texture.LoadAsync( "thumb:" + path );
		if ( !IsValid || _path != path || !texture.IsValid() || texture.IsError ) return;
		_picture.Style.SetBackgroundImage( texture );
		_fallback.AddClass( "hidden" );
	}
}
