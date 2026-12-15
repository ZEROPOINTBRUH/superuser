/// <summary>
/// How the Modules section words a module (state, source, what it added) and switches one on or off: turning off a
/// module that running modules need warns first, naming them, since they stop with it; every switch says what happened,
/// with an Undo. The host decides for real (dependencies, start errors).
/// </summary>
public static class SuperuserModulesRules
{
	public const int MostModules = 128;

	/// <summary>"running", "failed" (switched on, didn't start) or "off".</summary>
	public static string State( SuperuserMenuModule module )
	{
		if ( module.Running ) return "running";
		return module.Problem != "" ? "failed" : "off";
	}

	/// <summary>The state in words: "Running", "Off", "Failed: needs canticheat 2.0".</summary>
	public static string StateWords( SuperuserMenuModule module )
	{
		var state = State( module );
		if ( state == "running" ) return SuperuserLocale.Text( "Running" );
		return state == "failed" ? SuperuserLocale.Text( "Failed" ) + ": " + module.Problem : SuperuserLocale.Text( "Off" );
	}

	/// <summary>The state's tone for coloured text: ok, error or muted.</summary>
	public static string Tone( SuperuserMenuModule module )
	{
		var state = State( module );
		return state == "running" ? "ok" : state == "failed" ? "error" : "muted";
	}

	public static string SourceWords( SuperuserMenuModule module ) => SuperuserLocale.Text( module.Source == "workshop" ? "Workshop" : "Bundled" );

	/// <summary>
	/// What it added, counted: "3 commands, 2 permissions, 1 section", from its details when they are here, else the
	/// host's count; "Nothing" only for a running module that added nothing, "" while it isn't running.
	/// </summary>
	public static string Added( SuperuserMenuModule module )
	{
		if ( !module.Running ) return "";
		var parts = new List<string>();
		if ( module.Commands.Count > 0 ) parts.Add( Count( module.Commands.Count, "command" ) );
		if ( module.Permissions.Count > 0 ) parts.Add( Count( module.Permissions.Count, "permission" ) );
		if ( module.Sections.Count > 0 ) parts.Add( Count( module.Sections.Count, "section" ) );
		if ( parts.Count > 0 ) return string.Join( ", ", parts );
		return module.Added != "" ? module.Added : SuperuserLocale.Text( "Nothing" );
	}

	static string Count( int amount, string noun ) => amount + " " + noun + (amount == 1 ? "" : "s");

	public static SuperuserMenuModule Find( SuperuserMenuData data, string id )
	{
		var modules = data.Modules();
		for ( int i = 0; i < modules.Count && i < MostModules; i++ )
			if ( modules[i].Id == id ) return modules[i];
		return null;
	}

	/// <summary>A module's title, its id when it isn't installed.</summary>
	public static string Title( SuperuserMenuData data, string id )
	{
		var module = Find( data, id );
		return module is null || module.Title == "" ? id : module.Title;
	}

	/// <summary>The modules that need <paramref name="id"/>; only the running ones when <paramref name="runningOnly"/>.</summary>
	public static List<SuperuserMenuModule> Dependents( SuperuserMenuData data, string id, bool runningOnly )
	{
		var found = new List<SuperuserMenuModule>();
		var modules = data.Modules();
		for ( int i = 0; i < modules.Count && i < MostModules; i++ )
			if ( modules[i].Requires.Contains( id ) && (!runningOnly || modules[i].Running) ) found.Add( modules[i] );
		return found;
	}

	/// <summary>
	/// Switches <paramref name="module"/> on or off at once. Off also stops the running modules that need it; the toast
	/// names them, and Undo switches it (and those) back.
	/// </summary>
	public static void Switch( Sandbox.UI.Panel anyPanel, SuperuserMenuData data, SuperuserMenuModule module, bool on )
	{
		var title = module.Title != "" ? module.Title : module.Id;
		if ( on )
		{
			SuperuserMenuSections.Change( anyPanel, "module " + module.Id + " on", title + " is on", "module " + module.Id + " off" );
			return;
		}
		var dependents = Dependents( data, module.Id, true );
		var names = new List<string>();
		var undo = "module " + module.Id + " on";
		for ( int i = 0; i < dependents.Count && i < MostModules; i++ )
		{
			names.Add( dependents[i].Title != "" ? dependents[i].Title : dependents[i].Id );
			undo += "\nmodule " + dependents[i].Id + " on";
		}
		var done = title + " is off";
		if ( names.Count > 0 )
		{
			var list = names.Count == 1 ? names[0] : string.Join( ", ", names.GetRange( 0, names.Count - 1 ) ) + " and " + names[names.Count - 1];
			done += "; " + (names.Count == 1 ? "so is " : "so are ") + list + ", which need" + (names.Count == 1 ? "s" : "") + " it";
		}
		SuperuserMenuSections.Change( anyPanel, "module " + module.Id + " off", done, undo );
	}
}
