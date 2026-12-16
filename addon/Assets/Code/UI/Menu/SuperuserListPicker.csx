/// <summary>A module can offer a dedicated window for a list setting instead of the generic text editor.</summary>
public class SuperuserListPicker
{
	public virtual bool Handles( string key ) => false;
	public virtual void Open( Sandbox.UI.Panel owner, string key ) { }

	public static SuperuserListPicker Find( string key )
	{
		var seen = 0;
		foreach ( var type in TypeLibrary.GetTypes<SuperuserListPicker>() )
		{
			if ( ++seen > 128 ) break;
			var name = type.ToString();
			if ( name == "SuperuserListPicker" ) continue;
			try
			{
				var picker = TypeLibrary.Create<SuperuserListPicker>( name );
				if ( picker is not null && picker.Handles( key ) ) return picker;
			}
			catch ( Exception e ) { Log.Warning( "Superuser list picker " + name + ": " + e.Message ); }
		}
		return null;
	}
}
