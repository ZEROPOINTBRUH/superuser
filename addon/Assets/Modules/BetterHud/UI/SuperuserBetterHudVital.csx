/// <summary>One HP or AP readout. Only changed marks animate; each keeps its own expiry through rapid hits.</summary>
public sealed class SuperuserBetterHudVital : Sandbox.UI.Panel
{
	const float FlashSeconds = 0.65f;
	const float ArmourFadeSeconds = 0.85f;
	const int Segments = SuperuserBetterHudStyle.Segments;
	static readonly Color Loss = new Color( 1f, 0.21f, 0.18f );
	static readonly Color Gain = new Color( 0.24f, 1f, 0.52f );
	Sandbox.UI.Label _number;
	Sandbox.UI.Label _caption;
	SuperuserBetterHudEffects _effects;
	Sandbox.UI.Panel[] _marks = new Sandbox.UI.Panel[Segments];
	float[] _until = new float[Segments];
	bool[] _gaining = new bool[Segments];
	bool _armour;
	bool _ready;
	bool _animating;
	bool _critical;
	int _value;
	int _maximum;
	int _filled;
	float _changed;
	float _opacity = 1f;

	public SuperuserBetterHudVital( bool armour )
	{
		_armour = armour;
		AddClass( armour ? "superuser-hud-ap" : "superuser-hud-hp" );
		Style.Set( "flex-direction", "column" );
		Style.Set( "align-items", "flex-start" );
		var line = AddChild<Sandbox.UI.Panel>();
		line.Style.Set( "gap", "8px" );
		_number = SuperuserBetterHudStyle.Digits( line, 64, 800, Color.White );
		_caption = SuperuserBetterHudStyle.Digits( line, 14, 700, new Color( 0.87f, 0.89f, 0.92f ) );
		_caption.Style.MarginTop = Sandbox.UI.Length.Pixels( 13f );
		_caption.Style.Set( "letter-spacing", "2px" );
		_caption.Text = armour ? "AP" : "HP";
		SuperuserBetterHudStyle.Rail( this, _marks );
	}

	public void Decorate( bool bloom, SuperuserBetterHudMotion motion )
	{
		if ( _opacity == 0f ) return;
		_effects ??= new SuperuserBetterHudEffects( this, _marks, _number, _caption, null );
		_effects.Draw( _filled, bloom, motion.Step, motion.Split, _until );
	}

	public void Conceal()
	{
		if ( !_ready ) return;
		_ready = false;
		Style.Display = Sandbox.UI.DisplayMode.None;
	}

	public void Present( int value, int maximum, float now, float delay, float duration, float idle )
	{
		value = Math.Max( 0, value );
		if ( !_ready || value != _value || maximum != _maximum )
		{
			if ( !_ready || (_armour && _value == 0) )
				Style.Display = _armour && value == 0 ? Sandbox.UI.DisplayMode.None : Sandbox.UI.DisplayMode.Flex;
			_number.Text = value.ToString();
			var filled = SuperuserBetterHudStyle.Filled( value, maximum );
			if ( !_ready || maximum != _maximum ) ResetMarks( filled );
			else Flash( filled, value > _value, now );
			_changed = now;
			_value = value;
			_maximum = maximum;
			_filled = filled;
			_ready = true;
		}

		if ( _animating ) Animate( now );
		var elapsed = now - _changed;
		var critical = !_armour && maximum > 0 && value < maximum * 0.25f;
		if ( critical )
		{
			var pulse = 0.5f + 0.5f * (float)Math.Sin( now * 5f );
			_number.Style.FontColor = Color.Lerp( Loss, Color.White, 0.35f * pulse );
		}
		else if ( _critical ) _number.Style.FontColor = Color.White;
		_critical = critical;

		var opacity = 1f;
		if ( _armour && value == 0 ) opacity = Math.Max( 0f, 1f - elapsed / ArmourFadeSeconds );
		else if ( !critical ) opacity = SuperuserBetterHudStyle.Opacity( elapsed, delay, duration, idle );
		if ( opacity == _opacity ) return;
		_opacity = opacity;
		Style.Opacity = opacity;
		if ( opacity == 0f ) Style.Display = Sandbox.UI.DisplayMode.None;
	}

	void ResetMarks( int filled )
	{
		if ( _effects is not null ) _effects.Invalidate();
		for ( int i = 0; i < Segments; i++ )
		{
			_until[i] = 0f;
			_marks[i].Style.BackgroundColor = Color.White;
			_marks[i].Style.Opacity = i < filled ? 1f : SuperuserBetterHudStyle.Empty;
			_marks[i].Style.Set( "box-shadow", SuperuserBetterHudStyle.Shadow );
		}
		_animating = false;
	}

	void Flash( int filled, bool gaining, float now )
	{
		var start = Math.Min( _filled, filled );
		var end = Math.Max( _filled, filled );
		// Small changes and overheal can affect the same segment without crossing a tick boundary.
		if ( start == end && start > 0 ) start--;
		for ( int i = start; i < end; i++ )
		{
			_until[i] = now + FlashSeconds;
			_gaining[i] = gaining;
			_marks[i].Style.Set( "box-shadow", gaining ? "0px 0px 7px rgba(60,255,132,0.95)" : SuperuserBetterHudStyle.Shadow );
		}
		_animating = true;
	}

	void Animate( float now )
	{
		_animating = false;
		for ( int i = 0; i < Segments; i++ )
		{
			if ( _until[i] == 0f ) continue;
			var remaining = Math.Clamp( (_until[i] - now) / FlashSeconds, 0f, 1f );
			var mark = _marks[i];
			mark.Style.BackgroundColor = Color.Lerp( Color.White, _gaining[i] ? Gain : Loss, remaining );
			mark.Style.Opacity = i < _filled ? 1f : SuperuserBetterHudStyle.Empty + (1f - SuperuserBetterHudStyle.Empty) * remaining;
			if ( remaining > 0f ) _animating = true;
			else
			{
				_until[i] = 0f;
				if ( _effects is not null ) _effects.Restore( i );
				else if ( _gaining[i] ) mark.Style.Set( "box-shadow", SuperuserBetterHudStyle.Shadow );
			}
		}
	}
}
