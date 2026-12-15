/// <summary>Which modules start, in what order, and why the others don't.</summary>
public static class SuperuserModulePlanTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var switches = new SuperuserModuleSwitches();
		switches.Set( "off", false );
		var entries = new List<SuperuserModuleEntry>
		{
			Entry( "ui", "core", 1 ), Entry( "core", "", 1 ), Entry( "future", "", 2 ), Entry( "core", "", 1 ),
			Entry( "lonely", "missing", 1 ), Entry( "off", "", 1 ), Entry( "needsoff", "off", 1 ), Entry( "loop1", "loop2", 1 ), Entry( "loop2", "loop1", 1 ),
		};

		var order = SuperuserModulePlan.Order( entries, switches );
		Check( failures, "dependencies start first", order.Count == 2 && order[0].Id == "core" && order[1].Id == "ui" );
		Check( failures, "a newer API is skipped", entries[2].State == "skipped" && entries[2].Reason.Contains( "module API 2" ) );
		Check( failures, "a duplicate id is skipped", entries[3].State == "skipped" && entries[3].Reason.StartsWith( "Another module" ) );
		Check( failures, "a missing dependency is named", entries[4].Reason == "It requires the module 'missing', which isn't installed." );
		Check( failures, "switched off, and its dependents with it", entries[5].State == "disabled" && entries[6].Reason == "It requires 'off', which is disabled." );
		Check( failures, "a loop is refused", entries[7].Reason == "Its requirements form a loop." && entries[8].State == "skipped" );
		return failures;
	}

	static SuperuserModuleEntry Entry( string id, string requires, int api ) => new SuperuserModuleEntry( "Type" + id, id, id, "1.0", "chomnr", api, requires );

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "ModulePlan: " + what );
	}
}
