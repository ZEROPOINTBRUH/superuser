/// <summary>
/// A number label that counts to each new value (ease-out over 300ms) instead of jumping: player counts, slider values,
/// "3 online". <see cref="GlideTo"/> counts, <see cref="JumpTo"/> doesn't (first fill, typing). The text is
/// <see cref="Prefix"/> + the number with <see cref="Decimals"/> + <see cref="Suffix"/>; a new string is made only
/// when the shown number changes, and nothing runs while it rests. With the root's "reduce-motion" it jumps.
/// </summary>
public sealed class SuperuserLiveNumber : Sandbox.UI.Label
{
	const float GlideSeconds = 0.3f;

	SuperuserCountTween _count = new SuperuserCountTween( GlideSeconds );
	long _shownUnits = long.MinValue;
	bool _moving;
	// A glide asked for before it was in a menu (a label made with the value it showed before): it starts once there
	bool _glideWaiting;
	float _glideTo;

	string _prefix = "";
	string _suffix = "";
	int _decimals;

	/// <summary>Shown before the number ("+").</summary>
	public string Prefix
	{
		get => _prefix;
		set
		{
			if ( _prefix == value ) return;
			_prefix = value ?? "";
			Reshow();
		}
	}

	/// <summary>Shown after the number (" more today", "%").</summary>
	public string Suffix
	{
		get => _suffix;
		set
		{
			if ( _suffix == value ) return;
			_suffix = value ?? "";
			Reshow();
		}
	}

	/// <summary>Decimals shown (0 to 3).</summary>
	public int Decimals
	{
		get => _decimals;
		set
		{
			var decimals = Math.Clamp( value, 0, 3 );
			if ( _decimals == decimals ) return;
			_decimals = decimals;
			Reshow();
		}
	}

	/// <summary>The value it shows once it has counted there.</summary>
	public float Value => _count.Target;

	public SuperuserLiveNumber( float value )
	{
		AddClass( "superuser-live-number" );
		JumpTo( value );
	}

	/// <summary>Counts from what it shows to <paramref name="value"/> (asked before it is on screen, it counts once it is).</summary>
	public void GlideTo( float value )
	{
		_glideWaiting = false;
		if ( value == _count.Target ) return;
		if ( FindRootPanel() is null )
		{
			_glideWaiting = true;
			_glideTo = value;
			return;
		}
		if ( Calm() )
		{
			JumpTo( value );
			return;
		}
		_count.Set( value, RealTime.Now );
		_moving = true;
		SetClass( "counting", true );
	}

	/// <summary>Shows <paramref name="value"/> at once.</summary>
	public void JumpTo( float value )
	{
		_glideWaiting = false;
		_count.Snap( value );
		_moving = false;
		SetClass( "counting", false );
		Show( value );
	}

	public override void Tick()
	{
		base.Tick();
		if ( _glideWaiting && FindRootPanel() is not null ) GlideTo( _glideTo );
		if ( !_moving ) return;
		var now = RealTime.Now;
		Show( _count.ValueAt( now ) );
		if ( _count.Moving( now ) ) return;
		_moving = false;
		SetClass( "counting", false );
		Show( _count.Target );
	}

	// Words or decimals changed: the same number in its new dress
	void Reshow()
	{
		_shownUnits = long.MinValue;
		Show( _moving ? _count.ValueAt( RealTime.Now ) : _count.Target );
	}

	void Show( float value )
	{
		var power = Decimals <= 0 ? 1f : Decimals == 1 ? 10f : Decimals == 2 ? 100f : 1000f;
		var units = (long)MathF.Round( value * power );
		if ( units == _shownUnits ) return;
		_shownUnits = units;
		var number = Decimals <= 0 ? units.ToString() : (units / power).ToString( Decimals == 1 ? "0.0" : Decimals == 2 ? "0.00" : "0.000" );
		Text = Prefix + number + Suffix;
	}

	// The menu's reduce-motion, or not in a menu yet (a number filled before it is shown)
	bool Calm() => FindRootPanel() is null || SuperuserMotion.Calm( this );
}
