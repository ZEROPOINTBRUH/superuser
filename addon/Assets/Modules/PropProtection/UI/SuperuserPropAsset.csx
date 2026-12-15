/// <summary>The spawn identifier, not its title or URL, is the value used for enforcement.</summary>
public sealed class SuperuserPropAsset
{
	public string Key { get; private set; }
	public string Title { get; private set; }
	public string Summary { get; set; } = "";
	public string Author { get; set; } = "";
	public string Thumb { get; set; } = "";
	public string Icon { get; set; } = "";
	public string Url { get; set; } = "";
	public string Created { get; set; } = "";
	public string Updated { get; set; } = "";
	public string Source { get; set; } = "";
	public string Search { get; private set; }

	public SuperuserPropAsset( string key, string title )
	{
		Key = key;
		Title = string.IsNullOrWhiteSpace( title ) ? key : title;
		Search = (Title + " " + key).ToLowerInvariant();
	}

	public void Describe( Package package )
	{
		Source = "sbox.game";
		Author = package.Org is null ? "" : package.Org.Title ?? "";
		Thumb = package.Thumb ?? "";
		Summary = package.Summary ?? "";
		Created = package.Created.ToString( "yyyy-MM-dd" );
		Updated = package.Updated.ToString( "yyyy-MM-dd" );
		if ( package.WorkshopId != 0 )
		{
			Source = "Steam Workshop";
			Url = "https://steamcommunity.com/sharedfiles/filedetails/?id=" + package.WorkshopId;
		}
		else if ( (package.Url ?? "").StartsWith( "https://sbox.game/" ) ) Url = package.Url;
	}

	public bool IsModelId()
	{
		var dot = Key.IndexOf( '.' );
		if ( dot < 1 || dot >= Key.Length - 1 || dot != Key.LastIndexOf( '.' ) || Key.EndsWith( ".vmdl" ) || Key.EndsWith( ".vmdl_c" ) ) return false;
		foreach ( var c in Key )
			if ( !char.IsLetterOrDigit( c ) && c != '_' && c != '-' && c != '.' ) return false;
		return true;
	}

	public static SuperuserPropAsset From( Package package )
	{
		var asset = new SuperuserPropAsset( package.FullIdent.ToLowerInvariant(), package.Title );
		asset.Describe( package );
		return asset;
	}
}
