/// <summary>
/// The rollback each caller previewed last, kept a few minutes for their confirmation: /rollback &lt;staff&gt;
/// &lt;period&gt; shows the plan, the same line with "confirm" applies that plan. A newer preview replaces the older one.
/// </summary>
public sealed class SuperuserRollbackPreviews
{
	/// <summary>Seconds a preview can be confirmed.</summary>
	public const long KeptSeconds = 300;
	const int MaximumKept = 16;

	List<string> _callers = new List<string>();
	List<SuperuserRollbackPlan> _plans = new List<SuperuserRollbackPlan>();
	List<long> _periods = new List<long>();
	List<long> _times = new List<long>();

	/// <summary>Remembers <c>caller</c>'s preview of rolling back <c>period</c> seconds, made at <c>now</c>.</summary>
	public void Keep( string caller, SuperuserRollbackPlan plan, long period, long now )
	{
		Drop( caller );
		if ( _callers.Count >= MaximumKept ) RemoveAt( 0 );
		_callers.Add( caller );
		_plans.Add( plan );
		_periods.Add( period );
		_times.Add( now );
	}

	/// <summary>
	/// The caller's preview of the same staff member and period, made within <see cref="KeptSeconds"/>, and forgets
	/// it; null when there is none (never previewed, another one, or too old).
	/// </summary>
	public SuperuserRollbackPlan Take( string caller, string staff, long period, long now )
	{
		var index = _callers.IndexOf( caller );
		if ( index < 0 ) return null;
		var plan = _plans[index];
		var fits = plan.Staff == staff && _periods[index] == period && now - _times[index] <= KeptSeconds && now >= _times[index];
		RemoveAt( index );
		return fits ? plan : null;
	}

	void Drop( string caller )
	{
		var index = _callers.IndexOf( caller );
		if ( index >= 0 ) RemoveAt( index );
	}

	void RemoveAt( int index )
	{
		_callers.RemoveAt( index );
		_plans.RemoveAt( index );
		_periods.RemoveAt( index );
		_times.RemoveAt( index );
	}
}
