/// <summary>One local readout on the game's own HUD. No input, background or per-frame layout changes.</summary>
public sealed class SuperuserBetterHudAmmo : Sandbox.UI.Panel
{
	const int Segments = SuperuserBetterHudStyle.Segments;
	Sandbox.UI.Label _primary;
	Sandbox.UI.Label _reserve;
	Sandbox.UI.Label _secondary;
	Sandbox.UI.Panel _bar;
	SuperuserBetterHudEffects _effects;
	Sandbox.UI.Panel[] _marks = new Sandbox.UI.Panel[Segments];
	int _filled;
	int _current;
	int _spare;
	int _alt;
	int _capacity;
	Guid _item;
	bool _shown;
	float _lastChange;
	float _opacity = 1f;

	public SuperuserBetterHudAmmo()
	{
		AddClass( "superuser-hud-ammo" );
		Style.Position = Sandbox.UI.PositionMode.Absolute;
		Style.PointerEvents = Sandbox.UI.PointerEvents.None;
		Style.Right = Hud.MarginLength;
		Style.Bottom = Hud.MarginLength;
		Style.Set( "flex-direction", "column" );
		Style.Set( "align-items", "flex-end" );
		var numbers = AddChild<Sandbox.UI.Panel>();
		numbers.Style.Set( "align-items", "flex-end" );
		numbers.Style.Set( "gap", "12px" );
		_primary = SuperuserBetterHudStyle.Digits( numbers, 64, 800, Color.White );
		var extra = numbers.AddChild<Sandbox.UI.Panel>();
		extra.Style.Set( "flex-direction", "column" );
		extra.Style.Set( "align-items", "flex-end" );
		extra.Style.PaddingBottom = Sandbox.UI.Length.Pixels( 15f );
		_secondary = SuperuserBetterHudStyle.Digits( extra, 16, 600, new Color( 0.73f, 0.78f, 0.84f ) );
		_reserve = SuperuserBetterHudStyle.Digits( extra, 24, 600, new Color( 0.87f, 0.89f, 0.92f ) );
		_bar = SuperuserBetterHudStyle.Rail( this, _marks );
	}

	public void Decorate( bool bloom, SuperuserBetterHudMotion motion )
	{
		_effects ??= new SuperuserBetterHudEffects( this, _marks, _primary, _reserve, _secondary );
		_effects.Draw( _filled, bloom, motion.Step, motion.Split, null );
	}

	public void Conceal()
	{
		if ( !_shown ) return;
		_shown = false;
		Style.Display = Sandbox.UI.DisplayMode.None;
	}

	// A missing reserve or secondary count is -1. An empty magazine is still a visible zero.
	public void Present( Guid item, int current, int capacity, int spare, int alt, bool reloading, float delay, float duration, float idle )
	{
		var now = RealTime.Now;
		if ( !_shown || _item != item || _current != current || _capacity != capacity || _spare != spare || _alt != alt )
		{
			if ( !_shown ) Style.Display = Sandbox.UI.DisplayMode.Flex;
			if ( !_shown || _current != current ) _primary.Text = current.ToString();
			if ( !_shown || _spare != spare ) Counter( _reserve, spare );
			if ( !_shown || _alt != alt ) Counter( _secondary, alt );
			if ( !_shown || _capacity != capacity || _current != current ) Fill( current, capacity );
			_item = item;
			_current = current;
			_capacity = capacity;
			_spare = spare;
			_alt = alt;
			_shown = true;
			_lastChange = now;
		}
		if ( reloading ) _lastChange = now;
		var opacity = SuperuserBetterHudStyle.Opacity( now - _lastChange, delay, duration, idle );
		if ( opacity == _opacity ) return;
		_opacity = opacity;
		Style.Opacity = opacity;
	}

	static void Counter( Sandbox.UI.Label label, int value )
	{
		label.Style.Display = value < 0 ? Sandbox.UI.DisplayMode.None : Sandbox.UI.DisplayMode.Flex;
		if ( value >= 0 ) label.Text = value.ToString();
	}

	void Fill( int current, int capacity )
	{
		_bar.Style.Display = capacity > 0 ? Sandbox.UI.DisplayMode.Flex : Sandbox.UI.DisplayMode.None;
		_filled = capacity > 0 ? SuperuserBetterHudStyle.Filled( current, capacity ) : 0;
	}
}
