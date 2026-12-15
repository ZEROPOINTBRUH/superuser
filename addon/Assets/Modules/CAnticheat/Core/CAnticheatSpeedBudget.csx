/// <summary>
/// One player's movement allowance (a balance, as GrimAC's timer check keeps one): every step earns the distance the
/// player may cover in that time at the allowed speed, banked up to <c>capSeconds</c> of it so a late network update
/// that catches up is paid from the bank; moving spends it. A balance below zero is an overdraft: more ground covered
/// than the allowed speed allows, however the updates arrived. Over a longer window it also measures the ratio of
/// ground covered to what full speed allows while the player runs flat out, which a sped-up client clock (timer,
/// tickbase) pushes above 1 even when every single step looks fine.
/// </summary>
public sealed class CAnticheatSpeedBudget
{
	double _balance = -1;
	double _windowFrom = -1;
	double _windowRun;
	double _windowMoved;
	double _windowAllowed;

	/// <summary>The overdraft of the last <see cref="Step"/> that went below zero (units), else 0.</summary>
	public double Overdraft { get; private set; }

	/// <summary>Ground covered over full-speed allowance in the last finished window (0 when there was too little running).</summary>
	public double Drift { get; private set; }

	/// <summary>Seconds of flat-out running the last <see cref="Drift"/> was measured over.</summary>
	public double DriftSeconds { get; private set; }

	/// <summary>Starts again full (a respawn, a seat, a grace): nothing before counts.</summary>
	public void Reset()
	{
		_balance = -1.0;
		_windowFrom = -1.0;
		_windowRun = 0.0;
		_windowMoved = 0.0;
		_windowAllowed = 0.0;
	}

	/// <summary>
	/// One step: <paramref name="dt"/> seconds in which the player covered <paramref name="moved"/> units across the
	/// ground; <paramref name="allowed"/> is the most speed their state allows (units/s, slack included),
	/// <paramref name="full"/> their plain full speed, <paramref name="riding"/> the speed of what carries them (a moving
	/// platform: 0 when nothing does), whose steps never count towards the drift window. True when the balance went below
	/// zero (see <see cref="Overdraft"/>); the balance then starts full again.
	/// </summary>
	public bool Step( double now, double dt, double moved, double allowed, double full, double capSeconds, double riding )
	{
		Overdraft = 0.0;
		var cap = allowed * capSeconds;
		if ( _balance < 0 ) _balance = cap;
		_balance = Math.Min( _balance + allowed * dt, cap ) - moved;
		Window( now, dt, riding > 0 ? 0 : moved, full );
		if ( _balance >= 0 ) return false;
		Overdraft = -_balance;
		_balance = cap;
		return true;
	}

	/// <summary>Seconds a drift window spans, and the least running in it for a measure.</summary>
	public const double WindowSeconds = 20;
	public const double LeastRunSeconds = 8;

	// Only steps at 80 % of full speed or more count: someone running flat out, where a faster clock shows
	void Window( double now, double dt, double moved, double full )
	{
		if ( _windowFrom < 0 ) _windowFrom = now;
		if ( dt > 0 && full > 0 && moved / dt >= full * 0.8 )
		{
			_windowRun += dt;
			_windowMoved += moved;
			_windowAllowed += full * dt;
		}

		if ( now - _windowFrom < WindowSeconds ) return;
		Drift = _windowRun >= LeastRunSeconds && _windowAllowed > 0 ? _windowMoved / _windowAllowed : 0;
		DriftSeconds = _windowRun;
		_windowFrom = now;
		_windowRun = 0.0;
		_windowMoved = 0.0;
		_windowAllowed = 0.0;
	}

	/// <summary>Marks the drift as read (it is reported once per window).</summary>
	public void DriftRead()
	{
		Drift = 0.0;
	}
}
