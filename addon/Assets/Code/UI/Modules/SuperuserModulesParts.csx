/// <summary>The titled parts of a module's details: what it needs and what needs it, what it added, and its documentation.</summary>
public static class SuperuserModulesParts
{
	/// <summary>Reference rows put their content beside the title; problems stack beneath it.</summary>
	public static Sandbox.UI.Panel Part( Sandbox.UI.Panel parent, string title )
	{
		var part = parent.AddChild<Sandbox.UI.Panel>( "modules-part" );
		part.AddChild( new Sandbox.UI.Label( title ) ).AddClass( "modules-part-title" );
		return parent.HasClass( "modules-reference" ) ? part.AddChild<Sandbox.UI.Panel>( "modules-values" ) : part;
	}

	/// <summary>A line of text in a part, in a tone ("" plain, ok, error, muted).</summary>
	public static Sandbox.UI.Label Line( Sandbox.UI.Panel part, string text, string tone )
	{
		var line = part.AddChild( new Sandbox.UI.Label( text ) );
		line.AddClass( "modules-line" );
		if ( tone != "" ) line.AddClass( tone );
		return line;
	}

	// A module named with its state after it: "Prefixes  Running"
	static void Named( Sandbox.UI.Panel part, SuperuserMenuData data, string id )
	{
		var row = part.AddChild<Sandbox.UI.Panel>( "modules-named-line" );
		row.AddChild( new Sandbox.UI.Label( SuperuserModulesRules.Title( data, id ) ) ).AddClass( "modules-line" );
		var module = SuperuserModulesRules.Find( data, id );
		var state = row.AddChild( new Sandbox.UI.Label( module is null ? SuperuserLocale.Text( "Not installed" ) : SuperuserModulesRules.StateWords( module ) ) );
		state.AddClass( "modules-line" );
		state.AddClass( module is null ? "error" : SuperuserModulesRules.Tone( module ) );
	}

	/// <summary>The modules it needs, and the ones that need it (they stop when it is turned off).</summary>
	public static void Needs( Sandbox.UI.Panel parent, SuperuserMenuData data, SuperuserMenuModule module )
	{
		if ( module.Requires.Count > 0 )
		{
			var part = Part( parent, SuperuserLocale.Text( "Needs" ) );
			for ( int i = 0; i < module.Requires.Count && i < 32; i++ ) Named( part, data, module.Requires[i] );
		}
		var dependents = SuperuserModulesRules.Dependents( data, module.Id, false );
		if ( dependents.Count == 0 ) return;
		var needed = Part( parent, SuperuserLocale.Text( "Needed by" ) );
		for ( int i = 0; i < dependents.Count && i < 32; i++ ) Named( needed, data, dependents[i].Id );
	}

	/// <summary>Real menu sections belonging to <paramref name="moduleId"/> that this admin may open.</summary>
	public static List<SuperuserMenuSlot> ModuleSections( Sandbox.UI.Panel anyPanel, string moduleId )
	{
		var found = new List<SuperuserMenuSlot>();
		if ( string.IsNullOrEmpty( moduleId ) ) return found;
		var root = SuperuserMenuSections.Root( anyPanel );
		if ( root is null ) return found;
		var slots = root.Slots;
		for ( int i = 0; i < slots.Count && i < 64; i++ )
		{
			var slot = slots[i];
			if ( slot.Allowed && slot.Section.Module() == moduleId ) found.Add( slot );
		}
		return found;
	}

	/// <summary>What it added while running: its menu sections (each opens), commands and permission keys.</summary>
	public static void Added( Sandbox.UI.Panel parent, Sandbox.UI.Panel anyPanel, SuperuserMenuModule module )
	{
		if ( !module.Running ) return;
		var sections = ModuleSections( anyPanel, module.Id );
		if ( module.Commands.Count + module.Permissions.Count + sections.Count == 0 ) return;
		var part = Part( parent, SuperuserLocale.Text( "Added" ) );
		Sections( part, anyPanel, sections );
		if ( module.Commands.Count > 0 ) Keys( part, SuperuserLocale.Text( "Commands" ), module.Commands );
		if ( module.Permissions.Count > 0 ) Keys( part, SuperuserLocale.Text( "Permissions" ), module.Permissions );
	}

	static void Sections( Sandbox.UI.Panel part, Sandbox.UI.Panel anyPanel, List<SuperuserMenuSlot> sections )
	{
		if ( sections.Count == 0 ) return;
		var row = part.AddChild<Sandbox.UI.Panel>( "modules-keys" );
		row.AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( "Sections" ) ) ).AddClass( "modules-keys-name" );
		for ( int i = 0; i < sections.Count && i < 16; i++ )
		{
			var id = sections[i].Id;
			System.Action go = () => { SuperuserMenuSections.Go( anyPanel, id, "" ); };
			row.AddChild( new SuperuserButton( sections[i].Section.Title(), "secondary", go ) );
		}
	}

	static SuperuserMenuSlot Slot( Sandbox.UI.Panel anyPanel, string id )
	{
		var root = SuperuserMenuSections.Root( anyPanel );
		if ( root is null ) return null;
		var slots = root.Slots;
		for ( int i = 0; i < slots.Count && i < 64; i++ )
			if ( slots[i].Id == id ) return slots[i];
		return null;
	}

	// "Commands  canticheat  ac.flags": names in mono, wrapping
	static void Keys( Sandbox.UI.Panel part, string title, List<string> keys )
	{
		var row = part.AddChild<Sandbox.UI.Panel>( "modules-keys" );
		row.AddChild( new Sandbox.UI.Label( title ) ).AddClass( "modules-keys-name" );
		for ( int i = 0; i < keys.Count && i < 64; i++ ) row.AddChild( new Sandbox.UI.Label( keys[i] ) ).AddClass( "modules-key" );
	}

	/// <summary>Where it is documented: its guide in the menu's Documentation section, and its author's site.</summary>
	public static void Docs( Sandbox.UI.Panel parent, Sandbox.UI.Panel anyPanel, SuperuserMenuModule module )
	{
		var docs = Slot( anyPanel, "docs" );
		var guide = docs is not null && docs.Allowed;
		if ( !guide && module.Website == "" ) return;
		var part = Part( parent, SuperuserLocale.Text( "Documentation" ) );
		if ( guide )
		{
			var id = module.Id;
			System.Action read = () => { SuperuserMenuSections.Go( anyPanel, "docs", id ); };
			part.AddChild( new SuperuserButton( SuperuserLocale.Text( "Read its guide" ), "secondary", read ) ).AddClass( "modules-guide" );
		}
		if ( module.Website != "" ) Line( part, module.Website, "" ).AddClass( "modules-website" );
	}
}
