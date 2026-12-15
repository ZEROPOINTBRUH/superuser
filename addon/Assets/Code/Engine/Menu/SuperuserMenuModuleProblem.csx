/// <summary>A problem a module puts on staff's Home (Superuser.MenuProblem): who may see it and where its click goes.</summary>
public sealed class SuperuserMenuModuleProblem
{
	public string Id { get; set; } = "";
	public string Owner { get; set; } = "";
	public string Permission { get; set; } = "";
	public string Severity { get; set; } = "amber";
	public string Title { get; set; } = "";
	public string Detail { get; set; } = "";
	public string Section { get; set; } = "";
	public string Key { get; set; } = "";
}
