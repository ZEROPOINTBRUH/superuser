/// <summary>
/// Every online player's history (<see cref="CAnticheatHistory"/>), by connection id: recorded each host frame, fires
/// added as they happen, cut into a bundle when a check flags the player, and forgotten when they leave. At most
/// <see cref="MostPlayers"/> histories; when full, those not recorded for <see cref="StaleSeconds"/> make room (a
/// departure missed, a body seen once more after its player left).
/// </summary>
public sealed class CAnticheatEvidence
{
	public const int MostPlayers = 256;

	/// <summary>Seconds of the past a bundle's trail holds.</summary>
	public const double Seconds = 30;

	/// <summary>Seconds of every-frame ticks a bundle holds.</summary>
	public const double TickSeconds = 2;

	/// <summary>Seconds without a recorded frame after which a history may be dropped to make room.</summary>
	public const double StaleSeconds = 30;

	Dictionary<Guid, CAnticheatHistory> _histories = new Dictionary<Guid, CAnticheatHistory>();
	List<Guid> _stale = new List<Guid>();

	/// <summary>
	/// The player's history, made the first time; when full, stale ones (see the class) go first. Null when every one
	/// is in use. <paramref name="now"/> is the host clock the histories are recorded on.
	/// </summary>
	public CAnticheatHistory History( Guid id, double now )
	{
		if ( _histories.ContainsKey( id ) ) return _histories[id];
		if ( _histories.Count >= MostPlayers && Sweep( now ) == 0 ) return null;
		var history = new CAnticheatHistory();
		_histories[id] = history;
		return history;
	}

	// Drops histories not recorded lately (a new one's first frame comes at once, so it is never stale); how many went
	int Sweep( double now )
	{
		_stale.Clear();
		foreach ( var key in _histories.Keys )
			if ( now - _histories[key].TickedAt > StaleSeconds ) _stale.Add( key );
		for ( int i = 0; i < _stale.Count; i++ ) _histories.Remove( _stale[i] );
		return _stale.Count;
	}

	public int Count => _histories.Count;

	/// <summary>The player's history, or null when none was recorded.</summary>
	public CAnticheatHistory Find( Guid id ) => _histories.ContainsKey( id ) ? _histories[id] : null;

	public void Forget( Guid id )
	{
		_histories.Remove( id );
	}

	/// <summary>
	/// The bundle for a flag at <paramref name="now"/>: the player's last <see cref="Seconds"/> (trail and claimed hits),
	/// the last <see cref="TickSeconds"/> frame by frame, what the check saw (<paramref name="detail"/>, plain words), its
	/// figures (<paramref name="facts"/>, <see cref="CAnticheatFacts"/> as JSON text, or ""), and when (<paramref name="at"/>, UTC Unix seconds), as JSON text.
	/// </summary>
	public string Bundle( Guid id, double now, long at, string check, string detail, string facts, string screenshotId )
	{
		var history = Find( id ) ?? new CAnticheatHistory();
		var bundle = history.Bundle( now, Seconds );
		bundle["window"] = history.Window( now - TickSeconds, now );
		bundle["at"] = JsonValue.Create( at );
		bundle["check"] = JsonValue.Create( check ?? "" );
		bundle["detail"] = JsonValue.Create( detail ?? "" );
		bundle["facts"] = CAnticheatFacts.Parse( facts );
		if ( !string.IsNullOrEmpty( screenshotId ) ) bundle["screenshot"] = JsonValue.Create( screenshotId );
		return bundle.ToJsonString();
	}
}
