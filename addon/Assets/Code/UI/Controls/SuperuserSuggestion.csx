/// <summary>
/// One row offered by <see cref="SuperuserSuggestField"/>: what it stands for (<see cref="Key"/>, with <see cref="Kind"/>
/// for its owner), its name, a second line, and its picture: an image path, <c>avatar:&lt;steamid&gt;</c>, or "" for the line icon <see cref="Icon"/>. Plain data.
/// </summary>
public sealed class SuperuserSuggestion
{
	public string Key { get; set; } = "";
	public string Kind { get; set; } = "";
	public string Name { get; set; } = "";
	public string Sub { get; set; } = "";
	public string Picture { get; set; } = "";
	public string Icon { get; set; } = "";

	/// <summary>A round picture (a player's avatar); square otherwise.</summary>
	public bool Round { get; set; }
}
