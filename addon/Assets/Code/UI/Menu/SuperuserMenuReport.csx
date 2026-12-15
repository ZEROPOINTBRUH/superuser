/// <summary>An open player report as Home's queue shows it.</summary>
public sealed class SuperuserMenuReport
{
	public string Id { get; set; } = "";
	public string ShortId { get; set; } = "";
	public string ReporterSteamId { get; set; } = "";
	public string ReporterName { get; set; } = "";
	public string TargetSteamId { get; set; } = "";
	public string TargetName { get; set; } = "";
	public string Text { get; set; } = "";
	public long CreatedTicks { get; set; }
}
