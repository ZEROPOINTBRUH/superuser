/// <summary>
/// An announcement near the top-centre of the screen for a few seconds (every machine, never networked). Styled in
/// code, because joins of an editor-hosted game receive no stylesheets: a flat raised dark surface matching
/// Superuser's palette, hairline outline, crisp centred text, and a short fade in/out, ignoring the mouse.
/// </summary>
public sealed class SuperuserPlayerCommandsBanner : PanelComponent
{
	const float FadeInSeconds = 0.15f;
	const float FadeOutSeconds = 0.2f;

	Label _text;
	float _startedAt = -100f;
	float _until = -100f;
	string _pending = "";

	public static SuperuserPlayerCommandsBanner Create( Scene scene )
	{
		if ( scene is null ) return null;
		var holder = scene.CreateObject( true );
		holder.Name = "Superuser announcement";
		holder.Flags = holder.Flags | GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		var screen = holder.Components.Create<ScreenPanel>();
		screen.ZIndex = 900;
		return holder.Components.Create<SuperuserPlayerCommandsBanner>();
	}

	/// <summary>Shows the text for <c>seconds</c>, replacing the one showing.</summary>
	public void Show( string text, float seconds )
	{
		_pending = text ?? "";
		var duration = seconds > 0.5f ? seconds : 0.5f;
		_startedAt = RealTime.Now;
		_until = _startedAt + duration;
		if ( _text is null ) return;
		_text.Text = _pending;
		Panel.Style.Opacity = 0.01f;
	}

	protected override void OnTreeFirstBuilt()
	{
		var root = Panel;
		root.Style.Position = PositionMode.Absolute;
		root.Style.Left = Length.Percent( 0f );
		root.Style.Top = Length.Percent( 14f );
		root.Style.Width = Length.Percent( 100f );
		root.Style.JustifyContent = Justify.Center;
		root.Style.PointerEvents = PointerEvents.None;
		root.Style.Opacity = RealTime.Now < _until ? 1f : 0f;

		var card = root.AddChild<Panel>();
		card.Style.MaxWidth = Length.Percent( 56f );
		card.Style.BackgroundColor = new Color( 0.098f, 0.102f, 0.118f, 0.96f );
		card.Style.PaddingLeft = Length.Pixels( 24f );
		card.Style.PaddingRight = Length.Pixels( 24f );
		card.Style.PaddingTop = Length.Pixels( 14f );
		card.Style.PaddingBottom = Length.Pixels( 14f );
		card.Style.BorderTopWidth = Length.Pixels( 1f );
		card.Style.BorderRightWidth = Length.Pixels( 1f );
		card.Style.BorderBottomWidth = Length.Pixels( 1f );
		card.Style.BorderLeftWidth = Length.Pixels( 1f );
		var outline = new Color( 1f, 1f, 1f, 0.09f );
		card.Style.BorderTopColor = outline;
		card.Style.BorderRightColor = outline;
		card.Style.BorderBottomColor = outline;
		card.Style.BorderLeftColor = outline;

		_text = card.AddChild<Label>();
		_text.Style.FontFamily = "Gothic A1";
		_text.Style.FontSize = Length.Pixels( 18f );
		_text.Style.FontWeight = 600;
		_text.Style.LineHeight = Length.Pixels( 24f );
		_text.Style.FontColor = new Color( 0.925f, 0.925f, 0.933f );
		_text.Style.TextAlign = TextAlign.Center;
		_text.Text = _pending;
	}

	protected override void OnUpdate()
	{
		if ( Panel is null || _until < 0f ) return;
		var now = RealTime.Now;
		if ( now >= _until )
		{
			_until = -100f;
			Panel.Style.Opacity = 0f;
			return;
		}

		var elapsed = now - _startedAt;
		var remaining = _until - now;
		var opacity = 1f;
		if ( elapsed < FadeInSeconds ) opacity = Math.Clamp( elapsed / FadeInSeconds, 0f, 1f );
		else if ( remaining < FadeOutSeconds ) opacity = Math.Clamp( remaining / FadeOutSeconds, 0f, 1f );
		Panel.Style.Opacity = opacity;
	}
}
