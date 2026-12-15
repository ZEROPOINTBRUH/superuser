/// <summary>#86 (a54ac23): reads an internal Sandbox class's statics through the TypeLibrary global; publishes clean,
/// refused at run time ("Call 'GetStaticValue' is unavailable on TypeDescription for these arguments").</summary>
public static class SuCalLimits
{
	public static string Read( string property )
	{
		var type = TypeLibrary.GetType( "LimitsSystem" );
		if ( type is null ) return "";
		var value = type.GetStaticValue( property ); // expect SCR_MEMBER
		var described = type.GetStaticProperty( property ); // expect SCR_MEMBER
		var rows = ServerSettings.CreateRows( "Limits" );
		var text = "";
		foreach ( var row in rows ) text += row.DisplayName; // expect SCR_MEMBER
		Log.Info( type.ToString() );
		return text + value + described;
	}
}
