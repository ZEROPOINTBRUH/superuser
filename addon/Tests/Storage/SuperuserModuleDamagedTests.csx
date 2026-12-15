/// <summary>A module's damaged copies live in their own capped folder and never push out Superuser's own.</summary>
public static class SuperuserModuleDamagedTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var store = new SuperuserMemoryStore();
		for ( int i = 0; i < SuperuserBackups.KeptDamaged; i++ )
			SuperuserBackups.KeepDamaged( store, "ranks", "a", "{\"core\":" + i + "}", 1000 + i );
		for ( int i = 0; i < SuperuserBackups.KeptModuleDamaged + 5; i++ )
			SuperuserBackups.KeepModuleDamaged( store, "canticheat", "flags.n" + i, "{\"part\":" + i + "}", 2000 + i );
		var core = store.Files( SuperuserBackups.DamagedFolder );
		var module = store.Files( SuperuserBackups.DamagedFolder + "/modules/canticheat" );
		Check( failures, "Superuser's own damaged copies are all kept", core.Count == SuperuserBackups.KeptDamaged );
		Check( failures, "a module keeps its newest copies up to its cap", module.Count == SuperuserBackups.KeptModuleDamaged
			&& module.Contains( "2036-flags.n36.json" ) && !module.Contains( "2004-flags.n4.json" ) );
		return failures;
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "SuperuserModuleDamaged: " + what );
	}
}
