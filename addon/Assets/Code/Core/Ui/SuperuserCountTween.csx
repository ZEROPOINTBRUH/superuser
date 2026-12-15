/// <summary>
/// A number that glides to each new value (ease-out over <see cref="Seconds"/>) instead of jumping: what a live
/// count or value shows. A change while it glides starts from where it is, so it never jumps back. Engine-free: the
/// caller passes the time.
/// </summary>
public sealed class SuperuserCountTween
{
	float _from;
	float _to;
	float _start = -1000000f;

	/// <summary>How long a glide takes, in seconds.</summary>
	public float Seconds { get; private set; }

	/// <summary>The value it is going to (or holds).</summary>
	public float Target => _to;

	public SuperuserCountTween( float seconds )
	{
		Seconds = seconds;
	}

	/// <summary>Holds <paramref name="value"/> at once, with no glide.</summary>
	public void Snap( float value )
	{
		_from = value;
		_to = value;
		_start = -1000000f;
	}

	/// <summary>Glides from where it is at <paramref name="now"/> to <paramref name="value"/>; false when it is already going there.</summary>
	public bool Set( float value, float now )
	{
		if ( value == _to ) return false;
		_from = ValueAt( now );
		_to = value;
		_start = now;
		return true;
	}

	/// <summary>What it shows at <paramref name="now"/>.</summary>
	public float ValueAt( float now ) => _from + (_to - _from) * SuperuserEase.Out( SuperuserEase.Progress( _start, now, Seconds ) );

	/// <summary>Whether it is still gliding at <paramref name="now"/>.</summary>
	public bool Moving( float now ) => _from != _to && now - _start < Seconds;
}
