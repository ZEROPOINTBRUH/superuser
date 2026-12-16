/// <summary>One clock per local player, shared by all three readouts. Hiding the HUD isn't a respawn.</summary>
public sealed class SuperuserBetterHudMotion
{
	const float Entrance = 0.48f;
	const float Impact = 0.21f;
	const int Steps = SuperuserBetterHudStyle.Segments;
	float _start = -1f;
	float _hit = -1f;
	int _health;
	int _armour;
	int _maximum;
	bool _visible;

	public int Step { get; private set; } = Steps;
	public int Split { get; private set; }

	public void Update( float now, bool spawned, bool visible, int health, int armour, int maximum, bool animate, bool chromatic )
	{
		if ( spawned )
		{
			_start = animate && !SuperuserUiMemory.GetFlag( "menu/reduce-motion", false ) ? now : -1f;
			_hit = -1f;
		}
		else if ( !animate ) _start = -1f;

		if ( !visible || !chromatic ) _hit = -1f;
		else if ( !spawned && _visible && maximum > 0 && maximum == _maximum )
		{
			var lost = Math.Max( 0, _health - health ) + Math.Max( 0, _armour - armour );
			if ( lost >= maximum * 0.2f && !SuperuserUiMemory.GetFlag( "menu/reduce-motion", false ) )
				_hit = now;
		}
		_visible = visible;
		_health = health;
		_armour = armour;
		_maximum = maximum;
		Step = now - _start >= Entrance ? Steps : (int)((now - _start) * Steps / Entrance);
		var elapsed = now - _hit;
		Split = elapsed >= Impact ? 0 : elapsed < 0.06f ? 3 : elapsed < 0.13f ? 2 : 1;
	}
}
