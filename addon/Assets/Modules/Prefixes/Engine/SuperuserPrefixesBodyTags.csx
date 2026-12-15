/// <summary>
/// The body tags of the other players on this machine's screen (never your own): a local screen panel, never networked,
/// with a pooled <see cref="SuperuserPrefixesBodyTag"/> per player. The players are looked up twice a second; each tag's
/// wall check runs every third frame, spread, at most six a frame, with one trace builder made once that skips
/// triggers and players (players aren't walls; that skips the target and the viewer too). Nothing is allocated per
/// frame.
/// </summary>
public sealed class SuperuserPrefixesBodyTags : PanelComponent
{
	const int MostTags = 64;
	const float PlayersSeconds = 0.5f;
	const int TraceEvery = 3;
	// Wall traces in one frame, whatever the number of tags (Breen spends about 1.2 KB a trace); tags past it wait a turn
	const int MostTracesPerFrame = 6;
	// How far up the body the chest is, from the feet (0) to the eyes (1)
	const float ChestHeight = 0.72f;

	List<SuperuserPrefixesBodyTag> _pool = new List<SuperuserPrefixesBodyTag>();
	List<Player> _players = new List<Player>();
	float _playersAt = -100f;
	int _frame;
	bool _hidden = true;
	SceneTrace _sight;
	bool _sightMade;

	public static SuperuserPrefixesBodyTags Create( Scene scene )
	{
		var holder = scene.CreateObject( true );
		holder.Name = "Superuser body tags";
		holder.Flags = holder.Flags | GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked | GameObjectFlags.Hidden;
		var screen = holder.Components.Create<ScreenPanel>();
		screen.ZIndex = 50;
		return holder.Components.Create<SuperuserPrefixesBodyTags>();
	}

	protected override void OnTreeFirstBuilt()
	{
		var root = Panel;
		root.Style.Position = PositionMode.Absolute;
		root.Style.Left = Length.Pixels( 0f );
		root.Style.Top = Length.Pixels( 0f );
		root.Style.Width = Length.Percent( 100f );
		root.Style.Height = Length.Percent( 100f );
		root.Style.PointerEvents = PointerEvents.None;
	}

	/// <summary>Once a frame from the view: places every tag, or hides them all when <paramref name="on"/> is false.</summary>
	public void Show( SuperuserPrefixesView view, bool on )
	{
		var root = Panel;
		var camera = Scene.Camera;
		if ( root is null || !on || camera is null )
		{
			if ( !_hidden ) HideFrom( 0 );
			_hidden = true;
			return;
		}

		_hidden = false;
		_frame++;
		var now = RealTime.Now;
		if ( now - _playersAt >= PlayersSeconds )
		{
			_playersAt = now;
			Gather();
		}

		if ( !_sightMade )
		{
			_sightMade = true;
			_sight = Scene.Trace.WithoutTags( "trigger", "player" );
		}

		var from = camera.WorldPosition;
		var forward = camera.WorldRotation.Forward;
		var distance = (float)view.Settings.Distance;
		var scale = root.ScaleFromScreen;
		var shown = 0;
		var traces = 0;
		for ( var i = 0; i < _players.Count && shown < MostTags; i++ )
		{
			var player = _players[i];
			if ( !player.IsValid() || player.IsLocalPlayer || player.Controller is null ) continue;
			if ( shown >= _pool.Count ) _pool.Add( root.AddChild( new SuperuserPrefixesBodyTag() ) );
			var tag = _pool[shown];
			var feet = player.WorldPosition;
			var chest = feet + (player.Controller.EyePosition - feet) * ChestHeight;
			var to = chest - from;
			var far = to.Length;
			var ahead = Vector3.Dot( forward, to ) > 0f;
			var sight = -1;
			if ( tag.Wants( player, from, chest, far, ahead, distance, (_frame + shown) % TraceEvery == 0, traces < MostTracesPerFrame ) )
			{
				traces++;
				sight = _sight.Ray( from, chest ).Run().Hit ? 1 : 0;
			}
			tag.Follow( view, player, camera.PointToScreenPixels( chest ) * scale, far, ahead, distance, sight );
			shown++;
		}

		HideFrom( shown );
	}

	void Gather()
	{
		_players.Clear();
		foreach ( var player in Scene.GetAllComponents<Player>() )
		{
			if ( _players.Count >= MostTags ) break;
			if ( !player.IsLocalPlayer ) _players.Add( player );
		}
	}

	void HideFrom( int first )
	{
		for ( var i = first; i < _pool.Count; i++ ) _pool[i].Conceal();
	}
}
