/// <summary>
/// Where an aim check got to in each player's fires (<see cref="CAnticheatHistory"/>): each fire is handed out once,
/// oldest first, only after it is old enough for the view that goes with it to have arrived. Fires of one frame share a
/// time and are handed out together.
/// </summary>
public sealed class CAnticheatAimCursor
{
	public const int MostPlayers = 256;

	Dictionary<string, double> _done = new Dictionary<string, double>();

	/// <summary>The newest fire of the last <see cref="Ready"/> (its back index).</summary>
	public int Newest { get; private set; } = -1;

	/// <summary>
	/// The oldest fire not handed out yet that is at or before <paramref name="until"/> (its back index; the run goes
	/// to <see cref="Newest"/>), or -1 when there is none. Marks the run as handed out. A player seen for the first time
	/// starts from now. Fires through <paramref name="skipThrough"/> are discarded, not deferred until recovery.
	/// </summary>
	public int Ready( CAnticheatHistory history, string id, double skipThrough, double until )
	{
		Newest = -1;
		if ( history is null || id is null ) return -1;
		if ( !_done.ContainsKey( id ) )
		{
			if ( _done.Count >= MostPlayers ) return -1;
			_done[id] = history.Fires == 0 ? double.MinValue : history.FireTime( 0 );
			return -1;
		}

		if ( history.Fires == 0 ) return -1;

		var done = Math.Max( _done[id], skipThrough );
		if ( until <= done ) return -1;
		var newest = 0;
		while ( newest < history.Fires && history.FireTime( newest ) > until ) newest++;
		if ( newest >= history.Fires || history.FireTime( newest ) <= done ) return -1;
		var oldest = newest;
		while ( oldest + 1 < history.Fires && history.FireTime( oldest + 1 ) > done ) oldest++;
		_done[id] = history.FireTime( newest );
		Newest = newest;
		return oldest;
	}

	public void Forget( string id )
	{
		if ( id is not null ) _done.Remove( id );
	}

	public void Clear()
	{
		_done.Clear();
	}
}
