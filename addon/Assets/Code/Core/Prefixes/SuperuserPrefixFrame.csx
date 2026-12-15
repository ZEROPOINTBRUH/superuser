/// <summary>
/// Spends one frame's prefix budget (<see cref="SuperuserPrefixBudget.Frame"/>) on updating lines and preparing
/// keyframes, so neither starves the other: every other frame the lines go first (live parts get to run), the rest of
/// the time preparing does, each getting what the other left. The line that updates first rotates, so with many live
/// parts every line gets its turn. Call <see cref="Draw"/> once a frame.
/// </summary>
public sealed class SuperuserPrefixFrame
{
	public const int MaximumLines = 256;
	public const int MaximumPending = 1024;

	SuperuserPrefixBudget _budget = new SuperuserPrefixBudget( 0 );
	int _frame;
	int _firstLine;

	/// <summary>
	/// Updates <c>lines</c> to <c>time</c> and prepares the front of <c>pending</c>, dropping the keyframes that became
	/// ready. Fills <c>changed</c> with the indexes of the lines that look different (redraw those).
	/// </summary>
	public void Draw( List<SuperuserPrefixLine> lines, List<SuperuserPrefixKeyframes> pending, double time, List<int> changed )
	{
		if ( lines.Count > MaximumLines || pending.Count > MaximumPending ) throw new Exception( "Too many prefix lines or parts to prepare." );
		changed.Clear();
		_budget.Reset( SuperuserPrefixBudget.Frame );
		_frame++;
		var linesFirst = _frame % 2 == 0;
		if ( linesFirst ) Update( lines, time, changed );
		Prepare( pending );
		if ( !linesFirst ) Update( lines, time, changed );
		_firstLine = lines.Count == 0 ? 0 : (_firstLine + 1) % lines.Count;
	}

	void Update( List<SuperuserPrefixLine> lines, double time, List<int> changed )
	{
		for ( var step = 0; step < lines.Count; step++ )
		{
			var line = (_firstLine + step) % lines.Count;
			if ( lines[line].Update( time, _budget ) ) changed.Add( line );
		}
	}

	void Prepare( List<SuperuserPrefixKeyframes> pending )
	{
		var kept = 0;
		for ( var part = 0; part < pending.Count; part++ )
		{
			if ( _budget.Remaining > 0 ) pending[part].Prepare( _budget );
			if ( pending[part].Ready ) continue;
			pending[kept] = pending[part];
			kept++;
		}

		pending.RemoveRange( kept, pending.Count - kept );
	}
}
