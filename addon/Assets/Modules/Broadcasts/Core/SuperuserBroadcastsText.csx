/// <summary>Token replacement for broadcast lines. Engine-free.</summary>
public static class SuperuserBroadcastsText
{
	public static string Fill( string template, string name, string map, string hostname )
	{
		return (template ?? "").Replace( "{name}", name ?? "" ).Replace( "{player}", name ?? "" ).Replace( "{map}", map ?? "" ).Replace( "{hostname}", hostname ?? "" );
	}
}
