/// <summary>One page of moderation records, newest first.</summary>
public sealed class SuperuserModerationPage
{
	public List<SuperuserModerationRecord> Records { get; private set; }

	/// <summary>Zero-based page number, clamped to the last page.</summary>
	public int Page { get; private set; }
	public int PageCount { get; private set; }
	public int Total { get; private set; }

	public SuperuserModerationPage( List<SuperuserModerationRecord> records, int page, int pageCount, int total )
	{
		Records = records;
		Page = page;
		PageCount = pageCount;
		Total = total;
	}
}
