/// <summary>Named volumes with a short rule note. Shapes are boxes or polygons stored as JSON.</summary>
public sealed class SuperuserAreasModule : SuperuserModule
{
	public const string Manage = "areas.manage";
	public const string File = "areas.volumes";

	public override string Id() => "areas";
	public override string Title() => "Areas";
	public override string Description() => "Box and polygon volumes with enter messages.";
	public override string Author() => "chomnr";
	public override string Version() => "1.0";
	public override bool EnabledByDefault() => false;

	public override void Start()
	{
		Superuser.Permission( Manage, "Manage areas", "Create and remove volumes.", "admin" );
		Superuser.Command( new SuperuserCommandDescriptor( "area", Manage, "Add or remove a volume.", SuperuserExecutionPolicy.ChangesState )
			.Argument( SuperuserArgumentDescriptor.Choice( "action", "add or remove.", new List<string> { "add", "remove" } ) )
			.Argument( SuperuserArgumentDescriptor.Text( "name", "The volume's name." ) )
			.Argument( SuperuserArgumentDescriptor.Remainder( "detail", "add: box minx miny minz maxx maxy maxz message" ).Optional() ) );
		SuperuserAreasNet.Ensure( Game.ActiveScene );
	}

	public override void Stop()
	{
		var net = SuperuserAreasNet.Find( Game.ActiveScene );
		if ( net is null ) return;
		net.Halt();
		net.GameObject.Destroy();
	}

	public override void OnCommand( string command, Connection caller )
	{
		var net = SuperuserAreasNet.Find( Game.ActiveScene );
		if ( net is null ) return;
		if ( Superuser.ArgText( "action" ) == "remove" ) net.Remove( Superuser.ArgText( "name" ) );
		else net.Add( Superuser.ArgText( "name" ), Superuser.HasArg( "detail" ) ? Superuser.ArgText( "detail" ) : "" );
	}
}
