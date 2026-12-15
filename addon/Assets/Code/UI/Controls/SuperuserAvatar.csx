/// <summary>
/// A player's Steam avatar: a small square (20px; class <c>large</c>: 64px) drawn from <c>avatar:&lt;steamid&gt;</c>,
/// the source Sandbox's scoreboard uses, on a neutral well that shows while it loads or when there is no player.
/// Pooled owners hand it a Steam id each refresh; the image is set only when the id changes, so nothing reloads.
/// </summary>
public sealed class SuperuserAvatar : Sandbox.UI.Panel
{
	string _steamId = "";
	string _icon = "";
	// The neutral glyph drawn when there is no picture: a person, or what acted when it wasn't a player
	Sandbox.UI.Label _glyph;

	/// <summary>The Steam id it shows ("" for none).</summary>
	public string SteamId => _steamId;

	public SuperuserAvatar()
	{
		AddClass( "superuser-avatar" );
		_glyph = SuperuserIcons.Add( this, "person" );
		_glyph.AddClass( "avatar-glyph" );
		_icon = "person";
	}

	/// <summary>Shows <paramref name="steamId"/>'s avatar ("" or null: the placeholder only).</summary>
	public void Show( string steamId )
	{
		steamId = steamId ?? "";
		Glyph( "person" );
		if ( steamId == _steamId ) return;
		_steamId = steamId;
		_glyph.SetClass( "hidden", steamId != "" );
		if ( steamId == "" ) Style.BackgroundImage = null;
		else Style.SetBackgroundImage( "avatar:" + steamId );
	}

	/// <summary>No player: <paramref name="icon"/> in place of a picture (a module, the server).</summary>
	public void ShowIcon( string icon )
	{
		if ( _steamId != "" )
		{
			_steamId = "";
			Style.BackgroundImage = null;
		}
		Glyph( icon );
		_glyph.SetClass( "hidden", false );
	}

	void Glyph( string icon )
	{
		if ( icon == _icon ) return;
		_icon = icon;
		SuperuserIcons.Set( _glyph, icon );
	}
}
