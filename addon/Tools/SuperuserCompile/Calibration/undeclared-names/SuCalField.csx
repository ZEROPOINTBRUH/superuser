/// <summary>#74: a field lost in an edit still publishes; the read throws "Expected a value." when it runs, the write
/// makes a module-wide variable.</summary>
public sealed class SuCalField
{
	string _typed = "";

	public string Typed()
	{
		if ( _choice is not null ) return _typed; // expect SCR_NAME
		return "";
	}

	public void Pick( string value )
	{
		_picked = value; // expect SCR_NAME
	}
}
