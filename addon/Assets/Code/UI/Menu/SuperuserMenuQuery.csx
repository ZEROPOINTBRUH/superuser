/// <summary>
/// Which page of which list a screen asks the host for (<see cref="SuperuserMenuData.Page"/>): every list that can
/// grow comes a page of <see cref="SuperuserMenuPage.PageSize"/> at a time, never whole, filtered on the host. Plain data.
/// Lists: players, recent, restrictions, modules, module, ranks, rank, members, permissions, user, commands, settings,
/// profile, history, notes, addresses, and a module's own lists ("canticheat.flags": items are <c>JsonObject</c>s).
/// </summary>
public sealed class SuperuserMenuQuery
{
	/// <summary>Most characters <see cref="Key"/> and <see cref="Search"/> keep.</summary>
	public const int MostSearch = 64;

	/// <summary>The list ("restrictions", "history", "canticheat.flags").</summary>
	public string List { get; set; } = "";

	/// <summary>
	/// What the list is about, "" for the whole list: a Steam ID (profile, history, notes, addresses, user), a rank id
	/// (rank, members, permissions), a module id (module), "ban" or "gag" (restrictions).
	/// </summary>
	public string Key { get; set; } = "";

	/// <summary>Text the host matches (any case: a name, a Steam ID, part of a key); "" matches everything.</summary>
	public string Search { get; set; } = "";

	/// <summary>The page, from 0.</summary>
	public int Page { get; set; }

	/// <summary>Whether <paramref name="other"/> asks for exactly the same page.</summary>
	public bool Same( SuperuserMenuQuery other )
		=> other is not null && other.List == List && other.Key == Key && other.Search == Search && other.Page == Page;

	/// <summary>Copies <paramref name="other"/>'s fields into this one (texts trimmed and cut to <see cref="MostSearch"/>, page 0 or more).</summary>
	public void CopyFrom( SuperuserMenuQuery other )
	{
		List = Clip( other.List );
		Key = Clip( other.Key );
		Search = Clip( other.Search );
		Page = Math.Max( 0, other.Page );
	}

	static string Clip( string text )
	{
		var value = (text ?? "").Trim();
		return value.Length > MostSearch ? value.Substring( 0, MostSearch ) : value;
	}
}
