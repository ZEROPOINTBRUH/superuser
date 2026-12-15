/// <summary>What reading one copy of a shard file gave: its items, or why not.</summary>
public sealed class SuperuserShardRead
{
	/// <summary>The file's text as read (kept as the counted copy, or as a damaged one).</summary>
	public string Text { get; private set; }

	public JsonArray Items { get; private set; }

	public long Generation { get; private set; }

	/// <summary>Why the copy can't be used; null when it can.</summary>
	public string Error { get; private set; }

	public SuperuserShardRead( string text, JsonArray items, long generation, string error )
	{
		Text = text;
		Items = items;
		Generation = generation;
		Error = error;
	}

	public static SuperuserShardRead Failed( string text, string error ) => new SuperuserShardRead( text, null, 0, error );
}
