/// <summary>Optional chat line after a successful staff command.</summary>
public static class SuperuserStaffEcho
{
	public static void After( SuperuserHostState state, SuperuserHost host, string actorName, string command, string message )
	{
		if ( state is null || host is null ) return;
		var mode = state.Settings.Registry.Definition( SuperuserCoreSettings.StaffEcho ) is null ? "off" : state.Settings.Registry.Value( SuperuserCoreSettings.StaffEcho );
		if ( mode != "anonymous" && mode != "named" ) return;
		var who = mode == "named" ? (string.IsNullOrEmpty( actorName ) ? "Staff" : actorName) : "Staff";
		state.TellHolders( host, SuperuserPermissions.AuditRead, $"{who}: /{command} — {message}" );
	}
}
