/// <summary>
/// How one prefix was before a change, so the change can be undone: its definition (null when it didn't exist yet) and
/// the ranks and players that wore it. Plain data, kept by <see cref="SuperuserPrefixesBook"/>.
/// </summary>
public sealed class SuperuserPrefixesRevision
{
	public long Number { get; private set; }
	public string Id { get; private set; }

	/// <summary>The prefix as it was; null when there was none.</summary>
	public SuperuserPrefix Before { get; private set; }

	public List<string> Ranks { get; private set; }
	public List<string> Players { get; private set; }

	public SuperuserPrefixesRevision( long number, string id, SuperuserPrefix before, List<string> ranks, List<string> players )
	{
		Number = number;
		Id = id;
		Before = before;
		Ranks = ranks ?? new List<string>();
		Players = players ?? new List<string>();
	}
}
