/// <summary>Storage (6efb175): .Key on a JsonObject's pairs failed in the editor ("GetMember 'Key' is unavailable on
/// KeyValuePair`2"); a Dictionary's pairs work.</summary>
public static class SuCalJson
{
	public static string Names( System.Text.Json.Nodes.JsonObject json, Dictionary<string, string> map )
	{
		var names = "";
		foreach ( var pair in json ) names += pair.Key; // expect SCR_BIND // expect SU_KEYVALUEPAIR
		foreach ( var kv in map ) names += kv.Key + kv.Value;
		return names;
	}
}
