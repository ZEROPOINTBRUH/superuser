/// <summary>One record per completed real-time second. Chart buckets are aligned to the newest sample.</summary>
public sealed class SuperuserPerformanceHistory
{
	const int Capacity = 900;
	long[] _times = new long[Capacity];
	int[] _frames = new int[Capacity];
	double[] _seconds = new double[Capacity];
	int[] _worst = new int[Capacity];
	int[] _awake = new int[Capacity];
	int[] _entities = new int[Capacity];
	int[] _sent = new int[Capacity];
	int[] _lost = new int[Capacity];
	int _next;
	int _count;
	int _purged;

	public int Average { get; private set; }
	public int Worst { get; private set; }
	public int Probes { get; private set; }
	public int Lost { get; private set; }

	public void Record( long now, int frames, double seconds, int worst, int awake, int entities, int sent, int lost )
	{
		_times[_next] = now;
		_frames[_next] = frames;
		_seconds[_next] = seconds;
		_worst[_next] = worst;
		_awake[_next] = awake;
		_entities[_next] = entities;
		_sent[_next] = sent;
		_lost[_next] = lost;
		_next = (_next + 1) % Capacity;
		if ( _count < Capacity ) _count++;
		else if ( _purged > 0 ) _purged--;
		var duration = 0.0;
		var total = 0;
		Worst = 0;
		Probes = 0;
		Lost = 0;
		for ( int i = 0; i < _count; i++ )
		{
			var at = Index( i );
			if ( now - _times[at] >= 60 ) break;
			duration += _seconds[at];
			total += _frames[at];
			Worst = Math.Max( Worst, _worst[at] );
			Probes += _sent[at];
			Lost += _lost[at];
		}
		Average = (int)Math.Round( total / duration );
	}

	int Index( int age ) => (_next + Capacity - 1 - age) % Capacity;

	// Newest first. Missing seconds stay empty, never turn into a made-up zero FPS.
	public JsonArray Chart( int span )
	{
		var values = new JsonArray();
		var cursor = 0;
		var now = _times[Index( 0 )];
		for ( int end = span; end <= 60 * span && cursor < _count; end += span )
		{
			var frames = 0;
			var seconds = 0.0;
			var worst = 0;
			var awake = 0;
			while ( cursor < _count )
			{
				var at = Index( cursor );
				if ( now - _times[at] >= end ) break;
				frames += _frames[at];
				seconds += _seconds[at];
				worst = Math.Max( worst, _worst[at] );
				awake = Math.Max( awake, _awake[at] );
				cursor++;
			}
			var bucket = new JsonArray();
			if ( seconds > 0.0 )
			{
				bucket.Add( JsonValue.Create( (int)Math.Round( frames / seconds ) ) );
				bucket.Add( JsonValue.Create( worst ) );
				bucket.Add( JsonValue.Create( awake ) );
			}
			values.Add( bucket );
		}
		return values;
	}

	// The oldest samples still belong to the charts and rolling stats, but not the timeline.
	public void PurgeSpikes() => _purged = _count;

	public JsonArray Spikes( int threshold )
	{
		var items = new JsonArray();
		for ( int i = 0; i < _count - _purged && items.Count < 20; i++ )
		{
			var at = Index( i );
			if ( _times[Index( 0 )] - _times[at] >= Capacity ) break;
			if ( _worst[at] < threshold ) continue;
			var row = new JsonObject();
			row["time"] = JsonValue.Create( _times[at] );
			row["worst"] = JsonValue.Create( _worst[at] );
			row["awake"] = JsonValue.Create( _awake[at] );
			row["entities"] = JsonValue.Create( _entities[at] );
			items.Add( row );
		}
		return items;
	}
}
