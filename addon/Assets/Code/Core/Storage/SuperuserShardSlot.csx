/// <summary>
/// One item of a <see cref="SuperuserShardList"/>: its key, the object it was last seen as with that object's change
/// stamp, its JSON text as saved (or about to be), and the shard it sits in.
/// </summary>
public sealed class SuperuserShardSlot
{
	public string Key { get; private set; }

	/// <summary>The object last seen under the key (compared by reference: a new object is a change).</summary>
	public object Item { get; private set; }

	/// <summary>The object's change count when last seen (see <see cref="SuperuserShardList.Visit"/>).</summary>
	public long Stamp { get; private set; }

	public string Text { get; private set; } = "";

	public SuperuserShard Shard { get; private set; }

	/// <summary>The last walk that saw it; a slot not seen by a whole walk was removed.</summary>
	public int Walk { get; private set; }

	public SuperuserShardSlot( string key, object item, long stamp, int walk )
	{
		Key = key;
		Item = item;
		Stamp = stamp;
		Walk = walk;
	}

	public void Seen( int walk ) => Walk = walk;

	public void Update( object item, long stamp )
	{
		Item = item;
		Stamp = stamp;
	}

	public void Write( string text ) => Text = text ?? "";

	public void Place( SuperuserShard shard ) => Shard = shard;
}
