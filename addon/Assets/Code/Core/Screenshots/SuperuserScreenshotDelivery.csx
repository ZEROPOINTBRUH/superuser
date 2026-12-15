/// <summary>A kept image on its way to one staff member's machine (by connection id), a part at a time.</summary>
public sealed class SuperuserScreenshotDelivery
{
	public SuperuserScreenshotDelivery( string to, string id, List<string> parts )
	{
		To = to;
		Id = id;
		Parts = parts;
	}

	public string To { get; private set; }
	public string Id { get; private set; }
	public List<string> Parts { get; private set; }

	/// <summary>The index of the next part to send.</summary>
	public int Next { get; private set; }

	public void Sent() => Next++;
}
