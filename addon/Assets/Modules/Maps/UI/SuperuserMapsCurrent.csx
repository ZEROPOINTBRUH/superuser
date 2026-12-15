/// <summary>
/// The top of the Maps page: the map being played (thumbnail, title, ident) with Restart, and the map change under
/// way in amber words ("Changing to Construct in 23 s", with Cancel while it can still be stopped) or the host's last
/// refusal in red. The countdown's words change once a second.
/// </summary>
public sealed class SuperuserMapsCurrent : Sandbox.UI.Panel
{
	Sandbox.UI.Panel _thumb;
	Sandbox.UI.Label _glyph;
	Sandbox.UI.Label _title;
	Sandbox.UI.Label _ident;
	Sandbox.UI.Label _status;
	SuperuserButton _cancel;
	SuperuserButton _restart;
	string _thumbShown = "";
	int _left = -1;

	public SuperuserMapsCurrent( System.Action restart, System.Action cancel )
	{
		AddClass( "maps-current" );
		_thumb = AddChild<Sandbox.UI.Panel>( "maps-current-thumb" );
		_glyph = SuperuserIcons.Add( _thumb, "flag" );
		_glyph.AddClass( "maps-thumb-glyph" );
		var words = AddChild<Sandbox.UI.Panel>( "maps-current-words" );
		words.AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( "Playing now" ) ) ).AddClass( "maps-current-label" );
		_title = SuperuserText.Clip( words.AddChild( new Sandbox.UI.Label( "" ) ) );
		_title.AddClass( "maps-current-title" );
		_ident = SuperuserText.Clip( words.AddChild( new Sandbox.UI.Label( "" ) ) );
		_ident.AddClass( "maps-current-ident" );
		_status = SuperuserText.Clip( AddChild( new Sandbox.UI.Label( "" ) ) );
		_status.AddClass( "maps-current-status" );
		_status.TooltipClass = "superuser-tooltip";
		_cancel = AddChild( new SuperuserButton( SuperuserLocale.Text( "Cancel" ), "secondary", cancel ) );
		_restart = AddChild( new SuperuserButton( SuperuserLocale.Text( "Restart" ), "secondary", restart ) );
	}

	/// <summary>Shows the map being played (null: not known yet).</summary>
	public void Show( SuperuserMapsInfo map )
	{
		_title.Text = map is null ? SuperuserLocale.Text( "Loading..." ) : map.Title;
		_ident.Text = map is null ? "" : map.Ident;
		var thumb = map is null ? "" : map.Thumb;
		_glyph.SetClass( "hidden", map is null || thumb != "" );
		if ( thumb == _thumbShown ) return;
		_thumbShown = thumb;
		if ( thumb == "" ) _thumb.Style.BackgroundImage = null;
		else _thumb.Style.SetBackgroundImage( thumb );
	}

	/// <summary>The change under way, or the last refusal (<paramref name="refusal"/>, "" for none). Call on news and once a second.</summary>
	public void Status( SuperuserMapsSeen seen, string refusal, bool force )
	{
		var stage = seen is null ? "" : seen.Stage;
		var left = stage == "counting" ? Math.Max( 0, (int)Math.Ceiling( seen.ChangeAt - RealTime.Now ) ) : -1;
		if ( !force && left == _left ) return;
		_left = left;
		var title = seen is null ? "" : seen.ChangeTitle;
		var restart = seen is not null && seen.ChangeRestart;
		_status.Text = stage == "checking" ? $"Checking {title} on sbox.game"
			: stage == "counting" ? (restart ? $"Restarting in {left} s" : $"Changing to {title} in {left} s")
			: stage == "loading" ? (restart ? "Restarting now" : $"Loading {title}")
			: refusal != "" ? refusal : SuperuserLocale.Text( "Can't change maps on this Sandbox version" );
		_status.SetClass( "amber", stage != "" );
		_status.SetClass( "red", stage == "" && refusal != "" );
		if ( stage == "counting" && seen.ChangeBy != "" ) _status.Tooltip = "Asked by " + seen.ChangeBy;
		else _status.Tooltip = stage == "" && refusal == "" ? SuperuserLocale.Text( SuperuserMapsLists.NoMapLoads ) : "";
		_cancel.SetClass( "hidden", (stage != "checking" && stage != "counting") || !seen.Countdown );
		_restart.SetEnabled( false, SuperuserLocale.Text( SuperuserMapsLists.NoMapLoads ) );
	}

	/// <summary>Lets go of the thumbnail (the page closed).</summary>
	public void Forget()
	{
		_thumbShown = "";
		_thumb.Style.BackgroundImage = null;
		_left = -1;
	}
}
