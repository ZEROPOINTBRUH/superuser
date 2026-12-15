/// <summary>
/// Finds the menu's sections and data feed among the loaded scripts (TypeLibrary: every subclass, made by name)
/// and calls into sections so that one that throws is cut off with one logged error instead of breaking the menu.
/// </summary>
public static class SuperuserMenuDiscovery
{
	const int MostTypes = 128;
	const int MostKeys = 8;

	/// <summary>One of each loaded section (a duplicate id is skipped with a warning), in rail order.</summary>
	public static List<SuperuserMenuSlot> Sections( int most )
	{
		var slots = new List<SuperuserMenuSlot>();
		var seen = 0;
		foreach ( var type in TypeLibrary.GetTypes<SuperuserMenuSection>() )
		{
			if ( ++seen > MostTypes || slots.Count >= most ) break;
			var name = type.ToString();
			if ( name == "SuperuserMenuSection" ) continue;
			var slot = Make( name );
			if ( slot is null ) continue;
			if ( Has( slots, slot.Id ) )
			{
				Log.Warning( "Superuser menu: section '" + slot.Id + "' (" + name + ") is defined twice; the second is skipped." );
				continue;
			}
			slots.Add( slot );
		}
		slots.Sort( ( a, b ) => Compare( a, b ) );
		return slots;
	}

	static SuperuserMenuSlot Make( string name )
	{
		try
		{
			var section = TypeLibrary.Create<SuperuserMenuSection>( name );
			if ( section is null ) return null;
			var id = section.Id() ?? "";
			if ( !SuperuserKey.IsValid( id ) )
			{
				Log.Warning( "Superuser menu: section " + name + " has no valid id ('" + id + "'); skipped." );
				return null;
			}
			return new SuperuserMenuSlot( section, id, section.Order() );
		}
		catch ( System.Exception e )
		{
			Log.Warning( "Superuser menu: section " + name + " couldn't be made: " + e.Message );
			return null;
		}
	}

	static bool Has( List<SuperuserMenuSlot> slots, string id )
	{
		for ( int i = 0; i < slots.Count; i++ )
			if ( slots[i].Id == id ) return true;
		return false;
	}

	static int Compare( SuperuserMenuSlot a, SuperuserMenuSlot b )
	{
		if ( a.Order != b.Order ) return a.Order < b.Order ? -1 : 1;
		return string.CompareOrdinal( a.Id, b.Id );
	}

	/// <summary>The loaded feed with the highest priority above 0; null when there is none (the data stays empty).</summary>
	public static SuperuserMenuFeed Feed()
	{
		SuperuserMenuFeed best = null;
		var bestPriority = 0;
		var seen = 0;
		foreach ( var type in TypeLibrary.GetTypes<SuperuserMenuFeed>() )
		{
			if ( ++seen > MostTypes ) break;
			var name = type.ToString();
			if ( name == "SuperuserMenuFeed" ) continue;
			try
			{
				var feed = TypeLibrary.Create<SuperuserMenuFeed>( name );
				var priority = feed is null ? 0 : feed.Priority();
				if ( priority <= bestPriority ) continue;
				best = feed;
				bestPriority = priority;
			}
			catch ( System.Exception e )
			{
				Log.Warning( "Superuser menu: data feed " + name + " couldn't be made: " + e.Message );
			}
		}
		return best;
	}

	/// <summary>Whether the admin may see the section now: its permission, and its module running.</summary>
	public static bool Allowed( SuperuserMenuSlot slot, SuperuserMenuData data )
	{
		try
		{
			if ( !HasAny( data, slot.Section.Permission() ?? "" ) ) return false;
			var module = slot.Section.Module() ?? "";
			if ( module == "" ) return true;
			var modules = data.Modules();
			for ( int i = 0; i < modules.Count; i++ )
				if ( modules[i].Id == module ) return modules[i].Running;
			return false;
		}
		catch ( System.Exception e )
		{
			Cut( slot, e );
			return false;
		}
	}

	// "" is any admin; otherwise any one of the keys between '|' (at most 8)
	static bool HasAny( SuperuserMenuData data, string permission )
	{
		if ( !data.IsAdmin() ) return false;
		if ( permission == "" ) return true;
		var keys = permission.Split( '|' );
		for ( int i = 0; i < keys.Length && i < MostKeys; i++ )
			if ( keys[i].Trim() != "" && data.Has( keys[i].Trim() ) ) return true;
		return false;
	}

	/// <summary>Builds the section's panel the first time; false when it is broken.</summary>
	public static bool Ensure( SuperuserMenuSlot slot )
	{
		if ( slot.Broken ) return slot.Body is not null;
		if ( slot.Body is not null ) return true;
		var body = new Sandbox.UI.Panel();
		body.AddClass( "menu-section" );
		body.AddClass( "section-" + slot.Id );
		slot.Body = body;
		try
		{
			slot.Section.Build( body );
			return true;
		}
		catch ( System.Exception e )
		{
			Cut( slot, e );
			return false;
		}
	}

	/// <summary>Tells the section "shown", "hidden" or "update".</summary>
	public static void Call( SuperuserMenuSlot slot, string what )
	{
		if ( slot.Broken ) return;
		try
		{
			if ( what == "update" ) slot.Section.Update();
			else if ( what == "shown" ) slot.Section.Shown();
			else slot.Section.Hidden();
		}
		catch ( System.Exception e )
		{
			Cut( slot, e );
		}
	}

	public static void Open( SuperuserMenuSlot slot, string key )
	{
		if ( slot.Broken ) return;
		try
		{
			slot.Section.Open( key );
		}
		catch ( System.Exception e )
		{
			Cut( slot, e );
		}
	}

	public static bool Back( SuperuserMenuSlot slot )
	{
		if ( slot.Broken ) return false;
		try
		{
			return slot.Section.Back();
		}
		catch ( System.Exception e )
		{
			Cut( slot, e );
			return false;
		}
	}

	// A section that threw stops: its panel says so plainly, the rest of the menu goes on
	static void Cut( SuperuserMenuSlot slot, System.Exception e )
	{
		slot.Broken = true;
		Log.Error( "Superuser menu: section '" + slot.Id + "' failed and was stopped: " + e.Message );
		var body = slot.Body;
		if ( body is null || !body.IsValid() ) return;
		body.DeleteChildren( true );
		var state = body.AddChild<Sandbox.UI.Panel>( "menu-state" );
		state.AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( "This section stopped working" ) ) ).AddClass( "menu-state-title" );
		state.AddChild( new Sandbox.UI.Label( "It hit an error (" + e.Message + "). The rest of the menu works; the console has the details." ) ).AddClass( "menu-state-text" );
	}
}
