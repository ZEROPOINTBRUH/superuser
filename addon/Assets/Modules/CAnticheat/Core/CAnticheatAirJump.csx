/// <summary>
/// Air jumps in a player's history: gravity only ever takes vertical speed away from someone in the air, so a sudden
/// gain of about a jump's speed while nothing was under their feet (before it, and for a moment after it) is a jump
/// made in mid-air. Vertical speed is read from the recorded heights over a short span either side of each tick, with
/// gravity's share over that span given back, so a free fall reads 0 and a jump reads about the jump speed.
/// </summary>
public sealed class CAnticheatAirJump
{
	/// <summary>The host time of the strongest kick found.</summary>
	public double At { get; private set; }

	/// <summary>Its gain in upward speed (units/s).</summary>
	public double Kick { get; private set; }

	/// <summary>Seconds in the air before it (at least the history's length when no footing is in it).</summary>
	public double Airborne { get; private set; }

	/// <summary>Where the player last stood before it (the oldest tick when no footing is in the history).</summary>
	public float BackX { get; private set; }
	public float BackY { get; private set; }
	public float BackZ { get; private set; }

	/// <summary>Where the player was just before the kick (for the support test at that spot).</summary>
	public float FromX { get; private set; }
	public float FromY { get; private set; }
	public float FromZ { get; private set; }

	/// <summary>
	/// Looks at the ticks after <paramref name="since"/> up to <paramref name="latest"/> (each needs
	/// <paramref name="after"/> seconds recorded after it) for a gain of at least <paramref name="least"/> units/s in
	/// upward speed, read over <paramref name="span"/> either side of the tick a span back (where the kick shows whole),
	/// while no tick from <paramref name="grace"/> before that to <paramref name="after"/> past it stood on anything.
	/// <paramref name="gravity"/> in units/s². True with the strongest such kick in <see cref="Kick"/> and the others.
	/// </summary>
	public bool Find( CAnticheatHistory history, double since, double latest, double span, double grace, double after, double gravity, double least )
	{
		Kick = 0.0;
		if ( history is null || history.Ticks < 3 ) return false;
		var oldest = history.TickTime( history.Ticks - 1 );
		for ( int back = 0; back < history.Ticks; back++ )
		{
			var t = history.TickTime( back );
			if ( t > latest ) continue;
			if ( t <= since ) break;
			var start = t - 2 * span;
			// The grace before the kick must be in the history, or a jump off the ground can't be told apart
			if ( t - span - grace < oldest || start < oldest ) break;
			if ( !history.Seek( start ) ) continue;
			var z0 = history.SeekZ;
			var x0 = history.SeekX;
			var y0 = history.SeekY;
			if ( !history.Seek( t - span ) ) continue;
			var z1 = history.SeekZ;
			var kick = ((history.TickZ( back ) - z1) - (z1 - z0)) / span + gravity * span;
			if ( kick < least || kick <= Kick ) continue;
			var footing = LastFooting( history, t + after );
			if ( footing >= 0 && history.TickTime( footing ) >= t - span - grace ) continue;
			Keep( history, footing, t, kick, x0, y0, z0 );
		}

		return Kick > 0;
	}

	void Keep( CAnticheatHistory history, int footing, double t, double kick, float x0, float y0, float z0 )
	{
		var back = footing >= 0 ? footing : history.Ticks - 1;
		At = t;
		Kick = kick;
		Airborne = t - history.TickTime( back );
		BackX = history.TickX( back );
		BackY = history.TickY( back );
		BackZ = history.TickZ( back );
		FromX = x0;
		FromY = y0;
		FromZ = z0;
	}

	// The newest tick at or before the time that stood on something (its back index), or -1
	static int LastFooting( CAnticheatHistory history, double time )
	{
		for ( int back = 0; back < history.Ticks; back++ )
		{
			if ( history.TickTime( back ) > time ) continue;
			if ( history.TickGrounded( back ) ) return back;
		}

		return -1;
	}
}
