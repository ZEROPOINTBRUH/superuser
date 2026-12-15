/// <summary>#86 (f5c21fc): reads off a ServerSettings PropertyDescription; publishes clean, failed on the VM with
/// "GetMember 'PropertyType' is unavailable on PropertyDescription". PropertyDescription isn't in the script TypeLibrary.</summary>
public static class SuCalSettings
{
	public static string Describe()
	{
		var text = "";
		foreach ( var setting in ServerSettings.All )
		{
			text += setting.Name + setting.Title + setting.Group;
			var type = setting.Property.PropertyType; // expect SCR_MEMBER
			var value = setting.Property.GetValue( null ); // expect SCR_MEMBER
			var range = setting.Property.GetCustomAttribute<RangeAttribute>(); // expect SCR_MEMBER
			text += Game.Language.GetPhrase( setting.Title ); // expect SCR_MEMBER
			text += setting.Property.ToString();
		}
		return text;
	}
}
