/// <summary>
/// The fake feed's modules (<see cref="SuperuserMenuFakeData"/>): the bundled ones described as the host will describe
/// them (what each does and added, which need which), a Workshop module that failed to start, settings for one, and
/// answers to <c>module &lt;id&gt; on|off</c>: turning one off stops the modules that need it, turning one on starts it
/// (and those waiting on it) when what it needs runs.
/// </summary>
public sealed class SuperuserMenuFakeModules
{
	const int MostModules = 128;

	/// <summary>Describes the fake feed's modules and adds the workshop one and some module settings.</summary>
	public void Fill( SuperuserMenuData menu )
	{
		var modules = menu.Modules();
		Describe( menu, "canticheat", "Finds cheaters: shot, movement and spawn checks, with evidence for every flag.", "", "canticheat ac.flags", "canticheat.alerts canticheat.manage", "canticheat" );
		Describe( menu, "gameplay", "Sandbox's server settings with real bindings, in their own window.", "", "", "", "" );
		Describe( menu, "playercommands", "Gameplay commands for staff: teleport, bring, freeze, noclip.", "gameplay", "tp bring freeze noclip", "playercommands.use", "" );
		Describe( menu, "propprotection", "Players can only touch their own props, unless they share them.", "", "share unshare", "propprotection.bypass", "" );
		Describe( menu, "prefixes", "Prefixes on the scoreboard, nameplates and body tag.", "", "prefix", "prefixes.own", "prefixes" );
		for ( int i = 0; i < modules.Count && i < MostModules; i++ ) modules[i].Enabled = modules[i].Running;
		var killfeed = new SuperuserMenuModule();
		killfeed.Id = "killfeed";
		killfeed.Title = "Kill feed plus";
		killfeed.Version = "0.3";
		killfeed.Author = "gmanfan";
		killfeed.Source = "workshop";
		killfeed.Description = "A kill feed with weapon icons and staff-only details.";
		killfeed.Requires.Add( "canticheat" );
		killfeed.Enabled = true;
		killfeed.Problem = "needs Superuser API 2 (this server has 1)";
		killfeed.Errors.Add( "Start refused: ApiVersion() returned 2." );
		killfeed.Website = "sbox.game/gmanfan/killfeedplus";
		modules.Add( killfeed );
		Setting( menu.Settings(), "canticheat.dry_run", "Dry run", "Flag, but never act.", "bool", "false" );
		Setting( menu.Settings(), "canticheat.strikes", "Strikes before acting", "Flags within the decay time before the default action.", "number", "3" );
		Setting( menu.Settings(), "canticheat.preset", "Preset", "How strict the checks are.", "choice", "Standard" );
	}

	void Describe( SuperuserMenuData menu, string id, string description, string requires, string commands, string permissions, string sections )
	{
		var module = SuperuserModulesRules.Find( menu, id );
		if ( module is null ) return;
		module.Description = description;
		module.Source = "bundled";
		Split( module.Requires, requires );
		Split( module.Commands, commands );
		Split( module.Permissions, permissions );
		Split( module.Sections, sections );
	}

	/// <summary>Answers a page of "modules" (failed ones first, then the server's order; search on title, id, author, description) or "module" (one module's details); false for any other list.</summary>
	public bool AnswerPage( SuperuserMenuData menu, SuperuserMenuPage page )
	{
		var list = page.Query.List;
		if ( list != "modules" && list != "module" ) return false;
		var modules = menu.Modules();
		var search = page.Query.Search.ToLowerInvariant();
		var matches = new List<object>();
		for ( int pass = 0; pass < 2; pass++ )
		{
			for ( int i = 0; i < modules.Count && i < MostModules; i++ )
			{
				var module = modules[i];
				module.Added = Added( module );
				if ( list == "module" )
				{
					if ( pass == 0 && module.Id == page.Query.Key ) matches.Add( module );
					continue;
				}
				if ( (SuperuserModulesRules.State( module ) == "failed") != (pass == 0) ) continue;
				if ( search != "" && !(module.Title + " " + module.Id + " " + module.Author + " " + module.Description).ToLowerInvariant().Contains( search ) ) continue;
				matches.Add( module );
			}
		}
		page.Items.Clear();
		var first = page.Query.Page * SuperuserMenuPage.PageSize;
		for ( int i = first; i < matches.Count && i < first + SuperuserMenuPage.PageSize; i++ ) page.Items.Add( matches[i] );
		page.Count = matches.Count;
		page.Pages = Math.Max( 1, (matches.Count + SuperuserMenuPage.PageSize - 1) / SuperuserMenuPage.PageSize );
		page.State = list == "module" && matches.Count == 0 ? "failed" : "ok";
		page.Problem = page.State == "failed" ? "There is no module '" + page.Query.Key + "'." : "";
		return true;
	}

	// "3 commands, 2 permissions, 1 section", as the host words it
	static string Added( SuperuserMenuModule module )
	{
		if ( !module.Running ) return "";
		var parts = new List<string>();
		if ( module.Commands.Count > 0 ) parts.Add( module.Commands.Count + (module.Commands.Count == 1 ? " command" : " commands") );
		if ( module.Permissions.Count > 0 ) parts.Add( module.Permissions.Count + (module.Permissions.Count == 1 ? " permission" : " permissions") );
		if ( module.Sections.Count > 0 ) parts.Add( module.Sections.Count + (module.Sections.Count == 1 ? " section" : " sections") );
		return parts.Count == 0 ? "Nothing" : string.Join( ", ", parts );
	}

	static void Split( List<string> list, string words )
	{
		if ( words == "" ) return;
		var split = words.Split( ' ' );
		for ( int i = 0; i < split.Length; i++ ) list.Add( split[i] );
	}

	static void Setting( List<SuperuserMenuSetting> settings, string key, string title, string description, string kind, string value )
	{
		var setting = new SuperuserMenuSetting();
		setting.Key = key;
		setting.Title = title;
		setting.Description = description;
		setting.Group = "CAnticheat";
		setting.Section = "canticheat";
		setting.Kind = kind;
		setting.Value = value;
		setting.Default = value;
		setting.Min = 1f;
		setting.Max = 10f;
		if ( kind == "choice" ) setting.Choices = new List<string> { "Off", "Lenient", "Standard", "Strict", "Custom" };
		settings.Add( setting );
	}

	/// <summary>Answers <c>module &lt;id&gt; on|off</c>: "ok:…" or "no:…"; "" for any other line.</summary>
	public string Answer( SuperuserMenuData menu, string line )
	{
		var words = line.Split( ' ' );
		if ( words.Length < 1 || words[0] != "module" ) return "";
		if ( words.Length != 3 || (words[2] != "on" && words[2] != "off") ) return "no:Use: module <id> on|off.";
		var module = SuperuserModulesRules.Find( menu, words[1] );
		if ( module is null ) return "no:There is no module '" + words[1] + "'.";
		var title = module.Title;
		menu.ListChanged( "modules" );
		menu.ListChanged( "module" );
		if ( words[2] == "off" )
		{
			module.Enabled = false;
			Stop( menu, module.Id );
			return "ok:" + title + " is off.";
		}
		module.Enabled = true;
		Settle( menu );
		return module.Running ? "ok:" + title + " is running." : "no:" + title + " didn't start: " + module.Problem;
	}

	// A module turned off stops, and so does everything that needs it (they stay switched on, waiting)
	static void Stop( SuperuserMenuData menu, string id )
	{
		var modules = menu.Modules();
		for ( int i = 0; i < modules.Count && i < MostModules; i++ )
		{
			if ( modules[i].Id == id )
			{
				modules[i].Running = false;
				modules[i].Problem = "";
			}
		}
		Settle( menu );
	}

	// Each switched-on module runs when what it needs runs; a few passes settle chains (no recursion)
	static void Settle( SuperuserMenuData menu )
	{
		var modules = menu.Modules();
		for ( int pass = 0; pass < 8; pass++ )
		{
			for ( int i = 0; i < modules.Count && i < MostModules; i++ )
			{
				var module = modules[i];
				if ( !module.Enabled || module.Id == "killfeed" ) continue;
				var missing = Missing( menu, module );
				module.Running = missing == "";
				module.Problem = missing == "" ? "" : "needs " + missing + ", which isn't running";
			}
		}
	}

	static string Missing( SuperuserMenuData menu, SuperuserMenuModule module )
	{
		for ( int r = 0; r < module.Requires.Count && r < 32; r++ )
		{
			var needed = SuperuserModulesRules.Find( menu, module.Requires[r] );
			if ( needed is null || !needed.Running ) return needed is null ? module.Requires[r] : needed.Title;
		}
		return "";
	}
}
