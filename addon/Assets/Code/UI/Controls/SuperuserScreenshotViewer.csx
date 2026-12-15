/// <summary>
/// The screenshot viewer: a window over a Superuser root (the menu, a HUD) showing one screenshot of a player, fitted
/// to the window (a click on it, or the Fit icon, shows it at its own size), with the player's avatar and name, when it
/// was taken, who took it and why, its size and what it cost the player's machine; Save (a .jpg on this machine) and
/// Delete (with Undo) in the footer, the player's other kept screenshots one step away. While a requested screenshot
/// is on its way it shows the wait; a player who doesn't answer is shown as such. One viewer per root: opening
/// another screenshot reuses it.
/// Menus open it with <see cref="Open"/> (a kept screenshot, or a player's newest) or <see cref="Take"/> (ask now).
/// </summary>
public sealed class SuperuserScreenshotViewer : Sandbox.UI.Panel
{
	const string StyleSheetPath = "/Code/UI/Controls/SuperuserScreenshotViewer.scss";
	const string WindowClass = "superuser-screenshot-window";
	const float RefreshSeconds = 0.5f;

	SuperuserWindow _window;
	string _steamId = "";
	string _id = "";
	bool _waiting;
	float _askedAt;
	// When this screenshot or player was asked for: refusals about no screenshot in particular count from then
	float _since;
	// The host never said how a request ended
	bool _stalled;
	// The page of the player's list shown, and which end of it to show once it arrives (1 the newest, -1 the oldest)
	int _page = 1;
	int _edge;
	// Whether the words in the image's place are a refusal or a problem (amber)
	bool _warn;
	int _version = -1;
	float _refreshedAt;
	bool _actualSize;
	string _shownImage = "";
	string _knownName = "";

	SuperuserAvatar _avatar;
	Sandbox.UI.Label _name;
	Sandbox.UI.Label _steam;
	Sandbox.UI.Label _when;
	Sandbox.UI.Label _taker;
	Sandbox.UI.Label _reason;
	Sandbox.UI.Panel _stage;
	Sandbox.UI.Panel _image;
	Sandbox.UI.Label _message;
	Sandbox.UI.Panel _facts;
	Sandbox.UI.Label _size;
	Sandbox.UI.Label _bytes;
	Sandbox.UI.Label _capture;
	Sandbox.UI.Label _encode;
	Sandbox.UI.Label _position;
	SuperuserIconButton _previous;
	SuperuserIconButton _next;
	SuperuserIconButton _fit;
	SuperuserButton _save;
	SuperuserButton _delete;
	SuperuserButton _again;

	/// <summary>The window it sits in (a menu may pin it or tell it the menu opened and closed).</summary>
	public SuperuserWindow Window => _window;

	/// <summary>The screenshot shown ("" while one is awaited).</summary>
	public string ScreenshotId => _id;

	/// <summary>What it shows, in one line: the screenshot's id, its position ("21 / 25") and the words in the image's place.</summary>
	public string Shown => $"{_id}|{_position.Text}|{_message.Text}";

	/// <summary>
	/// Shows the kept screenshot <paramref name="id"/> of the player <paramref name="steamId"/>, or (id "") their newest
	/// one, in the viewer of the root holding <paramref name="anyPanel"/> (made, or brought to the front).
	/// </summary>
	public static SuperuserScreenshotViewer Open( Sandbox.UI.Panel anyPanel, string steamId, string id )
	{
		var viewer = Viewer( anyPanel );
		viewer.ShowShot( steamId, id ?? "" );
		return viewer;
	}

	/// <summary>Asks the player's machine for a screenshot now (the host checks rank and limits) and shows it as it arrives.</summary>
	public static SuperuserScreenshotViewer Take( Sandbox.UI.Panel anyPanel, string steamId, string reason )
	{
		var viewer = Viewer( anyPanel );
		viewer.AskShot( steamId, reason );
		return viewer;
	}

	static SuperuserScreenshotViewer Viewer( Sandbox.UI.Panel anyPanel )
	{
		var root = SuperuserLayer.Host( anyPanel );
		foreach ( var child in root.Children )
		{
			var window = child as SuperuserWindow;
			if ( window is null || !child.HasClass( WindowClass ) ) continue;
			root.SetChildIndex( window, root.ChildrenCount - 1 );
			foreach ( var inside in window.Body.Children )
				if ( inside is SuperuserScreenshotViewer found ) return found;
		}

		var made = new SuperuserWindow( "Screenshot", "superuser/windows/screenshot.json", 480f, 360f, 880f, 640f, true );
		made.AddClass( WindowClass );
		// On the window: its title bar and footer hold the viewer's tools and buttons too
		made.StyleSheet.Load( StyleSheetPath );
		root.AddChild( made );
		var viewer = made.Body.AddChild( new SuperuserScreenshotViewer( made ) );
		System.Action close = viewer.CloseViewer;
		made.AddClose( close );
		return viewer;
	}

	public SuperuserScreenshotViewer( SuperuserWindow window )
	{
		_window = window;
		AddClass( "superuser-screenshot-viewer" );
		BuildHeader();
		_stage = AddChild<Sandbox.UI.Panel>( "shot-stage" );
		_image = _stage.AddChild<Sandbox.UI.Panel>( "shot-image" );
		_image.AddEventListener( "onclick", ToggleFit );
		_message = _stage.AddChild( new Sandbox.UI.Label( "" ) );
		_message.AddClass( "shot-message" );
		_facts = AddChild<Sandbox.UI.Panel>( "shot-facts" );
		_size = Fact();
		_bytes = Fact();
		_capture = Fact();
		_encode = Fact();
		BuildTools();
		BuildFooter();
	}

	// One of the image's facts in mono, a drawn separator before every one but the first
	Sandbox.UI.Label Fact()
	{
		if ( _facts.HasChildren ) SuperuserText.Separator( _facts );
		return _facts.AddChild( new Sandbox.UI.Label( "" ) );
	}

	void BuildHeader()
	{
		var header = AddChild<Sandbox.UI.Panel>( "shot-header" );
		_avatar = header.AddChild( new SuperuserAvatar() );
		_avatar.AddClass( "large" );
		var words = header.AddChild<Sandbox.UI.Panel>( "shot-words" );
		var first = words.AddChild<Sandbox.UI.Panel>( "shot-line" );
		_name = first.AddChild( SuperuserText.Clip( new Sandbox.UI.Label( "" ) ) );
		_name.AddClass( "shot-name" );
		_steam = first.AddChild( new Sandbox.UI.Label( "" ) );
		_steam.AddClass( "shot-mono" );
		var second = words.AddChild<Sandbox.UI.Panel>( "shot-line" );
		_when = second.AddChild( new Sandbox.UI.Label( "" ) );
		_when.AddClass( "shot-mono" );
		SuperuserText.Separator( second );
		_taker = second.AddChild( SuperuserText.Clip( new Sandbox.UI.Label( "" ) ) );
		_taker.AddClass( "shot-taker" );
		_reason = words.AddChild( SuperuserText.Clip( new Sandbox.UI.Label( "" ) ) );
		_reason.AddClass( "shot-reason" );
	}

	void BuildTools()
	{
		System.Action previous = ShowOlder;
		System.Action next = ShowNewer;
		System.Action fit = ToggleFit;
		_previous = _window.Tools.AddChild( new SuperuserIconButton( "chevron-left", "Older screenshot", "", previous ) );
		_position = _window.Tools.AddChild( new Sandbox.UI.Label( "" ) );
		_position.AddClass( "shot-position" );
		_next = _window.Tools.AddChild( new SuperuserIconButton( "chevron-right", "Newer screenshot", "", next ) );
		_fit = _window.Tools.AddChild( new SuperuserIconButton( "frame", "Actual size", "", fit ) );
	}

	void BuildFooter()
	{
		System.Action delete = DeleteShot;
		System.Action save = SaveShot;
		System.Action again = TakeAgain;
		_delete = _window.Footer.AddChild( new SuperuserButton( "Delete", "destructive", delete ) );
		_window.Footer.AddChild<Sandbox.UI.Panel>( "shot-footer-gap" );
		_save = _window.Footer.AddChild( new SuperuserButton( "Save", "secondary", save ) );
		_again = _window.Footer.AddChild( new SuperuserButton( "New screenshot", "primary", again ) );
		_again.Tooltip = "/screenshot";
	}

	// ---- What it shows

	void ShowShot( string steamId, string id )
	{
		Player( steamId );
		_id = id;
		_waiting = false;
		_stalled = false;
		_page = 1;
		_edge = 0;
		_since = RealTime.Now;
		var shots = Shots();
		if ( shots is null ) return;
		var host = SuperuserHost.Find( Game.ActiveScene );
		shots.Browse( host, _steamId, _page );
		if ( _id != "" ) shots.Fetch( host, _id );
		Redraw();
	}

	void AskShot( string steamId, string reason )
	{
		Player( steamId );
		_id = "";
		_waiting = true;
		_stalled = false;
		_edge = 0;
		_askedAt = RealTime.Now;
		_since = _askedAt;
		var shots = Shots();
		if ( shots is null ) return;
		shots.Take( SuperuserHost.Find( Game.ActiveScene ), _steamId, reason );
		Redraw();
	}

	void Player( string steamId )
	{
		if ( (steamId ?? "") != _steamId ) _knownName = "";
		_steamId = steamId ?? "";
	}

	static SuperuserScreenshotClient Shots()
	{
		var host = SuperuserHost.Find( Game.ActiveScene );
		return host is null ? null : host.Shots;
	}

	public override void Tick()
	{
		base.Tick();
		var shots = Shots();
		if ( shots is null ) return;
		var now = RealTime.Now;
		if ( shots.Version == _version && (!_waiting || now - _refreshedAt < RefreshSeconds) ) return;
		_refreshedAt = now;
		Redraw();
	}

	void Redraw()
	{
		var shots = Shots();
		if ( shots is null ) return;
		_version = shots.Version;
		Follow( shots );
		var record = _id == "" ? null : shots.Record( _id );
		ShowPlayer( record );
		ShowImage( shots, record );
		ShowSteps( shots );
		var mine = record is not null && shots.MayDelete( _id );
		_delete.SetClass( "hidden", !mine );
		_delete.SetEnabled( !shots.IsDeleting( _id ), "Deleting: Undo is in the message below." );
		_save.SetEnabled( record is not null && shots.HasImage( _id ), "There is no image to save yet." );
		_again.SetEnabled( !_waiting, "Waiting for this one first." );
	}

	// A request in flight becomes its screenshot once the host names it; a refusal ends the wait, and so does silence
	// past the answer time; an open player with no id shows their newest, a step past a page's end its next page's
	void Follow( SuperuserScreenshotClient shots )
	{
		if ( _waiting )
		{
			var pending = shots.Pending( _steamId );
			if ( pending != "" && _id == "" ) _id = pending;
			if ( _id != "" && shots.Record( _id ) is not null ) _waiting = false;
			else if ( _id == "" && (shots.Refused( _steamId ) != "" || shots.RefusedSince( _since ) != "") ) _waiting = false;
			else if ( RealTime.Now - _askedAt > SuperuserScreenshotLimits.AnswerSeconds + SuperuserScreenshotLimits.AnswerMarginSeconds )
			{
				_waiting = false;
				_stalled = true;
			}

			return;
		}

		if ( _edge != 0 )
		{
			if ( shots.RefusedSince( _since ) != "" ) _edge = 0;
			if ( _edge == 0 || shots.ListedPage( _steamId ) != _page ) return;
			var page = shots.Listed( _steamId );
			if ( page.Count > 0 ) _id = _edge > 0 ? page[0] : page[page.Count - 1];
			_edge = 0;
			shots.Fetch( SuperuserHost.Find( Game.ActiveScene ), _id );
			return;
		}

		// Only from the page asked for: a list cached from an earlier visit (another page, or older) never picks
		if ( _id != "" || shots.ListedPage( _steamId ) != _page ) return;
		var listed = shots.Listed( _steamId );
		if ( listed.Count == 0 ) return;
		_id = listed[0];
		shots.Fetch( SuperuserHost.Find( Game.ActiveScene ), _id );
	}

	void ShowPlayer( SuperuserScreenshotRecord record )
	{
		_avatar.Show( _steamId );
		// Offline players keep the name their last shown screenshot had
		if ( record is not null ) _knownName = record.TargetName;
		var online = Online( _steamId );
		_name.Text = record is not null ? record.TargetName : online != "" ? online : _knownName;
		_steam.Text = _steamId;
		_when.Parent.SetClass( "hidden", record is null );
		_when.Text = record is null ? "" : SuperuserUtc.Text( record.Time );
		_taker.Text = record is null ? "" : "Taken by " + record.TakerName;
		_reason.Text = record is null || record.Reason == "" ? "" : record.Reason;
		_reason.SetClass( "hidden", _reason.Text == "" );
	}

	// The online player's name, or ""
	static string Online( string steamId )
	{
		foreach ( var connection in Connection.All )
			if ( connection.SteamId.ToString() == steamId ) return connection.DisplayName;
		return "";
	}

	void ShowImage( SuperuserScreenshotClient shots, SuperuserScreenshotRecord record )
	{
		var texture = record is not null && !shots.IsDeleting( _id ) ? shots.Picture( _id ) : null;
		var shown = texture is null ? "" : _id;
		if ( shown != _shownImage )
		{
			_shownImage = shown;
			_image.Style.BackgroundImage = texture;
		}

		_image.SetClass( "hidden", texture is null );
		SizeImage( record, texture is not null );
		var words = Words( shots, record );
		_message.Text = words;
		_message.SetClass( "hidden", words == "" );
		_message.SetClass( "warn", _warn );
		var facts = record is not null && record.HasImage;
		_facts.SetClass( "hidden", !facts );
		if ( facts )
		{
			_size.Text = $"{record.Width} × {record.Height}";
			_bytes.Text = $"{record.Characters * 3 / 4 / 1024} KB";
			_capture.Text = $"Captured in {record.CaptureMs} ms";
			_encode.Text = $"Encoded in {record.EncodeMs} ms";
		}
		_window.SetChip( Chip( record ), record is not null && !record.HasImage, record is null ? "" : SuperuserScreenshots.Summary( record ) );
	}

	// What stands in the image's place: the wait, why there is none, or the image still arriving; sets _warn when it
	// isn't the image (a refusal, a problem, no answer)
	string Words( SuperuserScreenshotClient shots, SuperuserScreenshotRecord record )
	{
		_warn = false;
		if ( _id != "" && shots.IsDeleting( _id ) ) return "Deleted.";
		_warn = true;
		if ( record is not null && !record.HasImage ) return SuperuserScreenshots.Summary( record );
		if ( _id != "" && shots.Problem( _id ) != "" ) return shots.Problem( _id );
		if ( _stalled && record is null ) return "The server didn't answer; try again.";
		var general = shots.RefusedSince( _since );
		if ( general != "" && !(record is not null && shots.HasImage( _id )) ) return general;
		if ( _id == "" && !_waiting && shots.Refused( _steamId ) != "" ) return shots.Refused( _steamId );
		_warn = false;
		if ( record is not null && shots.HasImage( _id ) ) return "";
		if ( record is not null )
		{
			var progress = shots.Progress( _id );
			return progress < 0 ? "Loading the image…" : $"Loading the image… {(int)(progress * 100)}%";
		}

		if ( _waiting ) return $"Waiting for {_name.Text}'s game… {(int)(RealTime.Now - _askedAt)} s";
		if ( shots.ListedPage( _steamId ) == 0 ) return "Loading the list…";
		return shots.ListedTotal( _steamId ) == 0 && shots.Listed( _steamId ).Count == 0 ? "No screenshots of this player are kept." : "";
	}

	static string Chip( SuperuserScreenshotRecord record )
	{
		if ( record is null ) return "";
		if ( record.Status == SuperuserScreenshotRecord.NoAnswer ) return "No answer";
		if ( record.Status == SuperuserScreenshotRecord.Left ) return "Left";
		if ( record.Status == SuperuserScreenshotRecord.Failed ) return "Failed";
		return "";
	}

	// Fitted by the stylesheet (contain); at its own size the stage scrolls
	void SizeImage( SuperuserScreenshotRecord record, bool shown )
	{
		var actual = _actualSize && shown && record is not null;
		_stage.SetClass( "actual", actual );
		_fit.Active = _actualSize;
		_fit.Rename( _actualSize ? "Fit to the window" : "Actual size" );
		if ( actual )
		{
			_image.Style.Width = Length.Pixels( record.Width );
			_image.Style.Height = Length.Pixels( record.Height );
		}
		else
		{
			_image.Style.Width = null;
			_image.Style.Height = null;
		}
	}

	// The position counts across pages; a step past a page's end asks for the next (or previous) page
	void ShowSteps( SuperuserScreenshotClient shots )
	{
		var listed = shots.Listed( _steamId );
		var at = listed.IndexOf( _id );
		var total = shots.ListedTotal( _steamId );
		var before = (Math.Max( 1, shots.ListedPage( _steamId ) ) - 1) * SuperuserScreenshotLimits.PageSize;
		var still = _edge == 0 && at >= 0;
		_position.Text = at < 0 || total == 0 ? "" : $"{before + at + 1} / {total}";
		_previous.SetEnabled( still && before + at + 1 < total, "This is the oldest." );
		_next.SetEnabled( still && before + at > 0, "This is the newest." );
	}

	// ---- Actions

	/// <summary>The player's next older screenshot (the next page's first past this page's end), as the Older button.</summary>
	public void ShowOlder()
	{
		Step( 1 );
	}

	/// <summary>The player's next newer screenshot, as the Newer button.</summary>
	public void ShowNewer()
	{
		Step( -1 );
	}

	void Step( int by )
	{
		var shots = Shots();
		if ( shots is null || _edge != 0 ) return;
		var host = SuperuserHost.Find( Game.ActiveScene );
		var listed = shots.Listed( _steamId );
		var at = listed.IndexOf( _id );
		if ( at < 0 ) return;
		_waiting = false;
		_stalled = false;
		_since = RealTime.Now;
		if ( at + by >= 0 && at + by < listed.Count )
		{
			_id = listed[at + by];
			shots.Fetch( host, _id );
			Redraw();
			return;
		}

		var page = Math.Max( 1, shots.ListedPage( _steamId ) ) + by;
		if ( page < 1 ) return;
		_page = page;
		_edge = by > 0 ? 1 : -1;
		shots.Browse( host, _steamId, _page );
		Redraw();
	}

	void ToggleFit()
	{
		_actualSize = !_actualSize;
		Redraw();
	}

	void SaveShot()
	{
		var shots = Shots();
		if ( shots is null ) return;
		var saved = shots.Save( _id );
		if ( saved.StartsWith( "!" ) ) SuperuserToasts.Show( this, "Not saved: " + saved.Substring( 1 ), "error", "", null );
		else SuperuserToasts.Show( this, "Saved to " + saved, "ok", "", null );
	}

	void DeleteShot()
	{
		var shots = Shots();
		if ( shots is null || _id == "" ) return;
		var id = _id;
		shots.Delete( id );
		SuperuserToasts.Show( this, "Screenshot deleted.", "ok", "", null );
		Redraw();
	}

	void Undelete( string id )
	{
		var shots = Shots();
		if ( shots is not null ) shots.Undelete( id );
	}

	void TakeAgain()
	{
		if ( _steamId != "" ) AskShot( _steamId, "" );
	}

	void CloseViewer()
	{
		_window.Delete( false );
	}
}
