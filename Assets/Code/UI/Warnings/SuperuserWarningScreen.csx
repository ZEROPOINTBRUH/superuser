/// <summary>
/// The warned player's centre notice: a card in the middle of the screen with the reason, the points and what the next
/// step does, one warning at a time ("1 of 3"). A client-only object made on first use by <see cref="Show"/>. Styled in
/// code (Superuser's skin: dark surface, Roboto Mono capitals, Gothic A1 text): joins of an editor-hosted game receive
/// no stylesheets. It never takes the mouse or the keyboard: a warned player may be mid-fight, so the card sits above the
/// crosshair, Backspace closes it (a key no Sandbox control uses; F1-F12 never reach scripts) and it closes by itself
/// after <see cref="ShownSeconds"/>. Nothing is lost: the chat lines stay, and the host had the warning confirmed when it
/// arrived.
/// </summary>
public sealed class SuperuserWarningScreen : PanelComponent
{
	const string ObjectName = "Superuser Warnings";
	const int MostQueued = 16;
	const string DismissKey = "backspace";
	/// <summary>How long one warning stays up before it closes by itself (seconds).</summary>
	public const float ShownSeconds = 20f;

	List<SuperuserWarningNotice> _queue = new List<SuperuserWarningNotice>();
	Sandbox.UI.Panel _card;
	bool _dirty;
	float _shownAt;

	/// <summary>Queues these warnings on this machine's screen (made first when needed); one already queued isn't added twice.</summary>
	public static void Show( Scene scene, List<SuperuserWarningNotice> notices )
	{
		var screen = Ensure( scene );
		if ( screen is not null ) screen.Add( notices );
	}

	/// <summary>How many warnings wait on this machine's screen (0 when it has none).</summary>
	public static int Waiting( Scene scene )
	{
		if ( scene is null ) return 0;
		foreach ( var found in scene.GetAllComponents<SuperuserWarningScreen>() )
			if ( found.IsValid() ) return found.Count;
		return 0;
	}

	public int Count => _queue.Count;

	static SuperuserWarningScreen Ensure( Scene scene )
	{
		if ( scene is null || scene.IsEditor ) return null;
		foreach ( var found in scene.GetAllComponents<SuperuserWarningScreen>() )
			if ( found.IsValid() ) return found;
		var holder = scene.CreateObject( true );
		holder.Name = ObjectName;
		holder.Flags = holder.Flags | GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		holder.NetworkMode = NetworkMode.Never;
		// Sandbox's map cleanup on a listen host would remove it otherwise
		Superuser.Own( holder );
		var panel = holder.Components.Create<ScreenPanel>();
		panel.ZIndex = 220;
		return holder.Components.Create<SuperuserWarningScreen>();
	}

	void Add( List<SuperuserWarningNotice> notices )
	{
		foreach ( var notice in notices )
		{
			if ( Queued( notice.Id ) ) continue;
			if ( _queue.Count >= MostQueued ) _queue.RemoveAt( _queue.Count - 1 );
			_queue.Add( notice );
		}

		_dirty = true;
	}

	bool Queued( string id )
	{
		foreach ( var queued in _queue )
			if ( queued.Id == id ) return true;
		return false;
	}

	/// <summary>Closes the warning shown now; the next one (if any) takes its place.</summary>
	public void Dismiss()
	{
		if ( _queue.Count > 0 ) _queue.RemoveAt( 0 );
		_dirty = true;
	}

	protected override void OnTreeFirstBuilt()
	{
		base.OnTreeFirstBuilt();
		Css( Panel, "position: absolute; left: 0px; top: 0px; width: 100%; height: 100%; justify-content: center; align-items: flex-start; padding-top: 12%; pointer-events: none" );
		_dirty = true;
	}

	protected override void OnUpdate()
	{
		if ( Panel is null ) return;
		if ( _card is not null && (Input.Keyboard.Pressed( DismissKey ) || RealTime.Now - _shownAt > ShownSeconds) ) Dismiss();
		if ( !_dirty ) return;
		_dirty = false;
		if ( _card is not null ) _card.Delete( true );
		_card = null;
		if ( _queue.Count == 0 ) return;
		_card = Card( _queue[0], _queue.Count );
		_shownAt = RealTime.Now;
	}

	Sandbox.UI.Panel Card( SuperuserWarningNotice notice, int count )
	{
		var card = Panel.AddChild<Sandbox.UI.Panel>( "superuser-warning" );
		Css( card, "width: 520px; flex-direction: column; padding: 24px; background-color: #121316; border: 1px solid rgba(255,255,255,0.09); pointer-events: none" );
		var font = SuperuserLocale.NeedsCjkFont() ? "Superuser CJK" : "Gothic A1";
		var head = card.AddChild<Sandbox.UI.Panel>();
		Css( head, "flex-direction: row; justify-content: space-between; margin-bottom: 12px" );
		Text( head, SuperuserLocale.Text( "Warning" ), "font-family: " + font + "; font-size: 13px; font-weight: 600; color: #e0a84a" );
		if ( count > 1 ) Text( head, SuperuserLocale.Format( "{0} of {1}", "1", count.ToString(), null ), "font-family: " + font + "; font-size: 12px; color: #8d9098" );
		Text( card, notice.Reason, "font-family: " + font + "; font-size: 20px; color: #ececee; margin-bottom: 12px" );
		Text( card, notice.PointsLine(), "font-family: " + font + "; font-size: 13px; color: #8d9098; margin-bottom: 4px" );
		if ( notice.Next != "" ) Text( card, notice.Next, "font-family: " + font + "; font-size: 13px; color: #e0a84a; margin-bottom: 4px" );
		var foot = card.AddChild<Sandbox.UI.Panel>();
		Css( foot, "flex-direction: row; justify-content: space-between; align-items: center; margin-top: 16px" );
		Text( foot, "From staff, " + SuperuserUtc.Text( notice.Created ), "font-family: " + font + "; font-size: 12px; color: #8d9098" );
		var key = foot.AddChild<Sandbox.UI.Panel>( "superuser-warning-ok" );
		Css( key, "height: 28px; padding: 0px 12px; align-items: center; background-color: #ececee" );
		Text( key, SuperuserLocale.Text( "Backspace: understood" ), "font-family: " + font + "; font-size: 13px; font-weight: 600; color: #121316" );
		return card;
	}

	static void Text( Sandbox.UI.Panel parent, string text, string css )
	{
		var label = parent.AddChild( new Sandbox.UI.Label( text ) );
		Css( label, css );
	}

	// "name: value; name: value" set on the panel's own style
	static void Css( Sandbox.UI.Panel panel, string css )
	{
		foreach ( var part in css.Split( ';' ) )
		{
			var colon = part.IndexOf( ':' );
			if ( colon > 0 ) panel.Style.Set( part.Substring( 0, colon ).Trim(), part.Substring( colon + 1 ).Trim() );
		}
	}
}
