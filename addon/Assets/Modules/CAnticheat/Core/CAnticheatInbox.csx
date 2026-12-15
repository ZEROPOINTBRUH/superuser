/// <summary>
/// Per-caller admission for a host RPC queue: caps how many entries can wait in total, how many one caller can have
/// waiting at once, and how many calls one caller can make in a sliding window of seconds. One spamming client drops
/// only its own excess and never starves other players' messages.
/// </summary>
public sealed class CAnticheatInbox
{
	public const int MostCallers = 256;

	int _mostTotal;
	int _mostPerCaller;
	int _mostInWindow;
	double _window;
	int _total;
	Dictionary<Guid, int> _queued = new Dictionary<Guid, int>();
	Dictionary<Guid, List<double>> _times = new Dictionary<Guid, List<double>>();

	public int Dropped { get; private set; }
	public int Queued => _total;

	public CAnticheatInbox( int mostTotal, int mostPerCaller, int mostInWindow, double window )
	{
		_mostTotal = mostTotal;
		_mostPerCaller = mostPerCaller;
		_mostInWindow = mostInWindow;
		_window = window;
	}

	/// <summary>Whether a call from <paramref name="caller"/> at <paramref name="now"/> is accepted (false: dropped).</summary>
	public bool Admit( Guid caller, double now )
	{
		if ( _mostTotal > 0 && _total >= _mostTotal )
		{
			Dropped++;
			return false;
		}

		if ( _mostPerCaller > 0 && _queued.ContainsKey( caller ) && _queued[caller] >= _mostPerCaller )
		{
			Dropped++;
			return false;
		}

		if ( !AllowRate( caller, now ) )
		{
			Dropped++;
			return false;
		}

		if ( _mostTotal > 0 )
		{
			_total++;
			_queued[caller] = (_queued.ContainsKey( caller ) ? _queued[caller] : 0) + 1;
		}

		return true;
	}

	/// <summary>Marks one waiting entry of <paramref name="caller"/> as drained from the queue.</summary>
	public void Release( Guid caller )
	{
		if ( _total > 0 ) _total--;
		if ( !_queued.ContainsKey( caller ) ) return;
		var left = _queued[caller] - 1;
		if ( left <= 0 ) _queued.Remove( caller );
		else _queued[caller] = left;
	}

	/// <summary>Entries currently waiting for <paramref name="caller"/>.</summary>
	public int WaitingOf( Guid caller ) => _queued.ContainsKey( caller ) ? _queued[caller] : 0;

	/// <summary>Clears all waiting counts (when the entire queue is emptied).</summary>
	public void ClearQueued()
	{
		_queued.Clear();
		_total = 0;
	}

	/// <summary>Forgets a caller's rate-limit window (player left).</summary>
	public void Forget( Guid caller )
	{
		_times.Remove( caller );
	}

	bool AllowRate( Guid caller, double now )
	{
		if ( _mostInWindow <= 0 || _window <= 0 ) return true;
		if ( !_times.ContainsKey( caller ) )
		{
			if ( _times.Count >= MostCallers && !DropIdle() ) return false;
			_times[caller] = new List<double>();
		}

		var times = _times[caller];
		if ( times.Count > 0 && now < times[times.Count - 1] ) times.Clear();
		var old = 0;
		while ( old < times.Count && now - times[old] > _window ) old++;
		if ( old > 0 ) times.RemoveRange( 0, old );
		if ( times.Count >= _mostInWindow ) return false;
		times.Add( now );
		return true;
	}

	bool DropIdle()
	{
		var found = false;
		var idlest = Guid.Empty;
		var oldest = double.MaxValue;
		var scanned = 0;
		foreach ( var key in _times.Keys )
		{
			if ( ++scanned > MostCallers ) break;
			if ( _queued.ContainsKey( key ) && _queued[key] > 0 ) continue;
			var list = _times[key];
			var last = list.Count == 0 ? double.MinValue : list[list.Count - 1];
			if ( last >= oldest ) continue;
			oldest = last;
			idlest = key;
			found = true;
		}

		if ( found ) _times.Remove( idlest );
		return found;
	}
}
