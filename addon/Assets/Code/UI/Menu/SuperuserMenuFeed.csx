/// <summary>
/// Fills a menu's <see cref="SuperuserMenuData"/> from wherever the data lives: a class with a public parameterless
/// constructor deriving from this, found among the loaded scripts; the menu uses the one with the highest
/// <see cref="Priority"/> (the fake feed is 1, the host-backed one outranks it). Members name only engine types, so a
/// subclass loads (the data arrives as <c>object</c>: cast it with <c>as SuperuserMenuData</c>).
/// </summary>
public class SuperuserMenuFeed
{
	/// <summary>Which feed the menu uses: the highest wins; 0 is never used.</summary>
	public virtual int Priority() => 0;

	/// <summary>
	/// Once a frame on every machine with a menu object, admin or not, built or not: take in news from the host, send
	/// the data's new requests and answer them (<see cref="SuperuserMenuData.Answer"/>). Keep it cheap.
	/// </summary>
	public virtual void Update( object data )
	{
	}
}
