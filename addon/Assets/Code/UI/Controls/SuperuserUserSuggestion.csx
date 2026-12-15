/// <summary>A player offered by <see cref="SuperuserUserPicker"/>: Steam id (also its avatar), display name and rank name ("" for none; shown as it is). Plain data.</summary>
public sealed class SuperuserUserSuggestion
{
	public string SteamId { get; set; } = "";
	public string Name { get; set; } = "";
	public string Role { get; set; } = "";
}
