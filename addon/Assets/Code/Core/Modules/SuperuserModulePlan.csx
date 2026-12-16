/// <summary>
/// Decides which modules start and in what order: a valid unique id, an API version this Superuser speaks, switched
/// on, and every module it requires starting before it. Everything else is marked with the reason.
/// </summary>
public static class SuperuserModulePlan
{
	/// <summary>The module API this Superuser offers; modules declaring a newer one are skipped.</summary>
	public const int CurrentApi = 1;
	public const int MinimumApi = 1;
	public const int MaximumModules = 128;

	/// <summary>The entries to start, dependencies first; the rest are marked disabled or skipped with a reason (entries already skipped stay so).</summary>
	public static List<SuperuserModuleEntry> Order( List<SuperuserModuleEntry> entries, SuperuserModuleSwitches switches )
	{
		var candidates = new List<SuperuserModuleEntry>();
		var ids = new HashSet<string>();
		foreach ( var entry in entries )
		{
			if ( entry.State == "skipped" ) continue;
			var problem = Problem( entry, ids, candidates.Count );
			if ( problem is not null ) entry.Mark( "skipped", problem );
			else if ( !switches.IsEnabled( entry.Id ) ) entry.Mark( "disabled", "An owner can enable this module." );
			else candidates.Add( entry );
			if ( SuperuserKey.IsValid( entry.Id ) ) ids.Add( entry.Id );
		}

		// Repeatedly take the modules whose requirements are all placed; what remains is missing or circular
		var ordered = new List<SuperuserModuleEntry>();
		var placed = new HashSet<string>();
		for ( var round = 0; round < MaximumModules && ordered.Count < candidates.Count; round++ )
		{
			var progress = false;
			foreach ( var entry in candidates )
			{
				if ( placed.Contains( entry.Id ) || !AllPlaced( entry.Requires, placed ) ) continue;
				ordered.Add( entry );
				placed.Add( entry.Id );
				progress = true;
			}

			if ( !progress ) break;
		}

		foreach ( var entry in candidates )
			if ( !placed.Contains( entry.Id ) ) entry.Mark( "skipped", Missing( entry, entries, placed ) );
		return ordered;
	}

	static string Problem( SuperuserModuleEntry entry, HashSet<string> ids, int count )
	{
		if ( !SuperuserKey.IsValid( entry.Id ) || entry.Id == SuperuserDispatcher.SuperuserOwner || entry.Id.StartsWith( SuperuserDispatcher.SuperuserOwner + "." )
			|| entry.Id == "admin" || entry.Id.StartsWith( "admin." ) || entry.Id == "audit" || entry.Id == "evasion" || entry.Id == "moderation" || entry.Id == "alerts" )
			return $"Its id '{entry.Id}' isn't a lowercase key (or is reserved).";
		if ( ids.Contains( entry.Id ) ) return $"Another module already uses the id '{entry.Id}'.";
		if ( entry.ApiVersion > CurrentApi ) return $"It needs module API {entry.ApiVersion}; this Superuser offers {CurrentApi}. Update Superuser.";
		if ( entry.ApiVersion < MinimumApi ) return $"It was made for module API {entry.ApiVersion}, which this Superuser no longer offers.";
		if ( count >= MaximumModules ) return $"At most {MaximumModules} modules run at once.";
		foreach ( var id in entry.Requires )
			if ( !SuperuserKey.IsValid( id ) || id == entry.Id ) return $"It requires '{id}', which isn't a valid module id.";
		return null;
	}

	static string Missing( SuperuserModuleEntry entry, List<SuperuserModuleEntry> entries, HashSet<string> placed )
	{
		foreach ( var id in entry.Requires )
		{
			if ( placed.Contains( id ) ) continue;
			var found = Find( entries, id );
			if ( found is null ) return $"It requires the module '{id}', which isn't installed.";
			if ( found.State == "disabled" || found.State == "skipped" ) return $"It requires '{id}', which is {found.State}.";
		}

		return "Its requirements form a loop.";
	}

	static bool AllPlaced( List<string> ids, HashSet<string> placed )
	{
		foreach ( var id in ids )
			if ( !placed.Contains( id ) ) return false;
		return true;
	}

	static SuperuserModuleEntry Find( List<SuperuserModuleEntry> entries, string id )
	{
		foreach ( var entry in entries )
			if ( entry.Id == id ) return entry;
		return null;
	}
}
