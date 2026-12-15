/// <summary>A map as the Maps page shows it: its sbox.game ident, title, organisation, thumbnail URL and summary. Plain data.</summary>
public sealed class SuperuserMapsInfo
{
	public string Ident { get; set; } = "";
	public string Title { get; set; } = "";
	public string Org { get; set; } = "";
	public string Thumb { get; set; } = "";
	public string Summary { get; set; } = "";

	/// <summary>False while sbox.game hasn't answered about it, or when it couldn't tell (the ident stands in for the title).</summary>
	public bool Known { get; set; }

	/// <summary>A package sbox.game sent; its ident in lower case, as /map takes it.</summary>
	public static SuperuserMapsInfo From( Package package )
	{
		var info = new SuperuserMapsInfo();
		info.Ident = (package.FullIdent ?? "").ToLowerInvariant();
		info.Title = string.IsNullOrEmpty( package.Title ) ? info.Ident : package.Title;
		info.Org = package.Org is null ? "" : package.Org.Title ?? "";
		info.Thumb = package.Thumb ?? "";
		info.Summary = package.Summary ?? "";
		info.Known = true;
		return info;
	}

	/// <summary>A map known only by its ident (not asked yet, or sbox.game couldn't tell).</summary>
	public static SuperuserMapsInfo Unknown( string ident )
	{
		var info = new SuperuserMapsInfo();
		info.Ident = ident ?? "";
		info.Title = Workshop( info.Ident ) ? "Workshop map " + info.Ident : info.Ident;
		return info;
	}

	/// <summary>Whether the ident is a Workshop number (a map loaded by number, which sbox.game can't describe).</summary>
	public static bool Workshop( string ident )
	{
		if ( string.IsNullOrEmpty( ident ) || ident.Length > 20 ) return false;
		for ( int i = 0; i < ident.Length; i++ ) if ( ident[i] < '0' || ident[i] > '9' ) return false;
		return true;
	}
}
