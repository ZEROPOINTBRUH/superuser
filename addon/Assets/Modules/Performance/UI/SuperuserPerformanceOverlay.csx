public sealed class SuperuserPerformanceOverlay : Sandbox.UI.Panel
{
	SuperuserPerformanceFeed _stats = new SuperuserPerformanceFeed( SuperuserPerformanceModule.Stats, 0.95f );
	SuperuserMenuData _data;
	SuperuserWindow _window;
	Sandbox.UI.Label _rate;
	Sandbox.UI.Label _scene;
	int _version = -1;

	public SuperuserPerformanceOverlay( SuperuserWindow window, SuperuserMenuData data )
	{
		_data = data;
		_window = window;
		StyleSheet.Load( SuperuserPerformanceSection.Styles );
		AddClass( "perf-overlay" );
		_rate = AddChild( new Sandbox.UI.Label( "Waiting for host" ) );
		_scene = AddChild( new Sandbox.UI.Label( "" ) );
	}

	public override void Tick()
	{
		base.Tick();
		if ( _data.Version() != _version )
		{
			_version = _data.Version();
			if ( !_data.Has( SuperuserPerformanceModule.View ) || !SuperuserPerformanceFeed.Running( _data, "performance" ) )
			{
				_window.Delete( true );
				return;
			}
		}
		if ( _window.IsMinimised || !_stats.Update( _data ) ) return;
		var item = _stats.First;
		if ( item is null )
		{
			_rate.Text = _stats.Problem;
			_scene.Text = "";
			return;
		}
		_rate.Text = item["fps"].ToString() + " FPS    " + item["ms"].ToString() + " ms    " + item["ticks"].ToString() + " ticks/s";
		_scene.Text = item["entities"].ToString() + " entities    " + item["awake"].ToString() + " awake";
	}
}
