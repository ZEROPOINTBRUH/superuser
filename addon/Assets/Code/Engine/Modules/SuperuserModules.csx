/// <summary>
/// The modules on the host: found in the loaded scripts (and again whenever scripts publish a different set), started
/// in dependency order with all-or-nothing starts, switched on and off by owners, and handed the game's events (from
/// the host and the game's adapter), which any of them may cancel. A module that throws in an event is logged and the others still run.
/// </summary>
public sealed class SuperuserModules
{
	const float ScanSeconds = 2f;
	const float FaultLogSeconds = 10f;
	const string BaseType = "SuperuserModule";

	List<SuperuserModuleEntry> _entries = new List<SuperuserModuleEntry>();
	List<SuperuserModule> _instances = new List<SuperuserModule>();
	List<float> _faultedAt = new List<float>();
	string _signature;
	float _scannedAt = -100f;

	/// <summary>The id of the module whose Start is running (the owner of what it registers); "" otherwise.</summary>
	public string Registering { get; private set; } = "";

	/// <summary>Finds the modules again when the scripts changed; restarts them all when the set did.</summary>
	public void Scan( SuperuserHostState state, SuperuserHost host )
	{
		if ( RealTime.Now - _scannedAt < ScanSeconds ) return;
		_scannedAt = RealTime.Now;
		var names = new List<string>();
		foreach ( var type in TypeLibrary.GetTypes<SuperuserModule>() )
		{
			var name = type.ToString();
			if ( name != BaseType && names.Count < SuperuserModulePlan.MaximumModules ) names.Add( name );
		}

		names.Sort( ( a, b ) => string.CompareOrdinal( a, b ) );
		var signature = string.Join( ",", names );
		if ( signature == _signature ) return;
		_signature = signature;
		Restart( state, host, names );
	}

	void Restart( SuperuserHostState state, SuperuserHost host, List<string> names )
	{
		StopAll( state );
		_entries = new List<SuperuserModuleEntry>();
		_instances = new List<SuperuserModule>();
		_faultedAt = new List<float>();
		foreach ( var name in names ) Create( name );
		Introduce( state, host );

		foreach ( var entry in SuperuserModulePlan.Order( _entries, state.Data.Modules ) )
		{
			var missing = NotRunning( entry.Requires );
			if ( missing is not null ) entry.Mark( "skipped", $"It requires '{missing}', which didn't start." );
			else Start( state, entry );
		}

		// Fresh instances never heard who is already online: each gets OnJoin for them, so every OnLeave has its OnJoin
		state.RejoinModules();

		state.Rebuild( host );
		state.CatalogsChanged();
		foreach ( var entry in _entries )
			if ( entry.State == "skipped" || entry.State == "failed" ) state.NotifyStaff( host, $"The module {Label( entry )} isn't running: {entry.Reason}" );
		Log.Info( $"Superuser: modules: {Summary()}" );
	}

	void Create( string name )
	{
		SuperuserModule module = null;
		SuperuserModuleEntry entry;
		try
		{
			module = TypeLibrary.Create<SuperuserModule>( name );
			entry = new SuperuserModuleEntry( name, module.Id(), module.Title(), module.Version(), module.Author(), module.ApiVersion(), module.Requires() );
		}
		catch ( Exception e )
		{
			entry = new SuperuserModuleEntry( name, "", name, "", "", 0, "" );
			entry.Mark( "skipped", "It couldn't be created: " + e.Message );
			module = null;
		}

		_entries.Add( entry );
		_instances.Add( module );
		_faultedAt.Add( -100f );
	}

	// Both the server and the module must allow automatic activation on first discovery.
	void Introduce( SuperuserHostState state, SuperuserHost host )
	{
		var switches = state.Data.Modules;
		for ( var i = 0; i < _entries.Count; i++ )
		{
			var entry = _entries[i];
			if ( entry.State == "skipped" || !SuperuserKey.IsValid( entry.Id ) || switches.IsKnown( entry.Id ) ) continue;
			try
			{
				switches.Set( entry.Id, switches.EnableNewModules && _instances[i].EnabledByDefault() );
			}
			catch ( Exception e )
			{
				entry.Mark( "skipped", e.Message );
				continue;
			}

			state.Data.MarkModules();
			var now = switches.IsEnabled( entry.Id ) ? "it is on" : "turn it on with /module " + entry.Id + " on";
			state.InformStaff( host, $"New module found: {Label( entry )}; {now}." );
		}
	}

	void Start( SuperuserHostState state, SuperuserModuleEntry entry )
	{
		var module = _instances[Index( entry.Id )];
		Registering = entry.Id;
		try
		{
			module.Start();
			entry.Mark( "running", "" );
		}
		catch ( Exception e )
		{
			Undo( state, entry.Id );
			try
			{
				module.Stop();
			}
			catch ( Exception )
			{
			}

			entry.Mark( "failed", "Its start threw: " + e.Message );
		}

		Registering = "";
	}

	/// <summary>Stops every running module (a restart, or the host's state giving way to another).</summary>
	public void StopAll( SuperuserHostState state )
	{
		for ( var i = _entries.Count - 1; i >= 0; i-- )
		{
			if ( !_entries[i].IsRunning ) continue;
			try
			{
				_instances[i].Stop();
			}
			catch ( Exception e )
			{
				Log.Warning( $"Superuser: the module {_entries[i].Id} threw while stopping: {e.Message}" );
			}

			Undo( state, _entries[i].Id );
			_entries[i].Mark( "stopped", "" );
		}
	}

	static void Undo( SuperuserHostState state, string id )
	{
		state.Dispatcher.Unregister( id );
		state.UnregisterPermissions( id );
		state.Settings.Registry.Unregister( id );
		state.Settings.Changed();
		state.Menu.UnregisterLists( id );
		state.StaffKeysChanged();
	}

	/// <summary>An owner switched a module: saved, and the modules restart on the next scan.</summary>
	public SuperuserCommandResult Toggle( SuperuserHostState state, SuperuserHost host, string id, bool enabled )
	{
		var index = Index( id );
		if ( index < 0 ) return SuperuserCommandResult.Refused( "notfound", $"There is no module '{id}'. Type /modules for the list." );
		if ( state.Data.Modules.IsEnabled( id ) == enabled ) return SuperuserCommandResult.Refused( "nochange", $"{Label( _entries[index] )} is already {(enabled ? "on" : "off")}." );
		var refused = state.Commit( SuperuserJournalChange.Module( id, enabled ) );
		if ( refused is not null ) return refused;
		_signature = null;
		_scannedAt = -100f;
		return SuperuserCommandResult.Success( $"Turned {Label( _entries[index] )} {(enabled ? "on" : "off")}." );
	}

	public SuperuserCommandResult List()
	{
		if ( _entries.Count == 0 ) return SuperuserCommandResult.Success( "No modules are installed." );
		var lines = new List<string>();
		foreach ( var entry in _entries )
			lines.Add( $"{Label( entry )} {entry.Version} by {entry.Author}: {entry.State}{(entry.Reason == "" ? "" : " (" + entry.Reason + ")")}" );
		return SuperuserCommandResult.Success( string.Join( "\n", lines ) );
	}

	/// <summary>Runs a module's command; its replies are the answer, its refusal the outcome, its undo lines the Undo.</summary>
	public SuperuserCommandResult Command( SuperuserHostState state, Connection caller, SuperuserDispatch dispatch )
	{
		var index = Index( dispatch.Owner );
		if ( index < 0 || !_entries[index].IsRunning ) return SuperuserCommandResult.Refused( "unsupported", $"The module behind /{dispatch.Command.Name} isn't running." );
		var invocation = new SuperuserInvocation( caller, dispatch.Arguments, dispatch.Targets );
		state.BeginInvocation( invocation );
		try
		{
			_instances[index].OnCommand( dispatch.Command.Name, caller );
		}
		finally
		{
			state.EndInvocation();
		}

		var replies = invocation.Replies();
		if ( invocation.Refusal != "" ) return SuperuserCommandResult.Refused( invocation.Refusal, replies );
		var answer = SuperuserCommandResult.Undoable( replies == "" ? "Done." : replies, invocation.UndoLines() );
		answer.Listing = invocation.Listing;
		return answer;
	}

	// ---- Events (on the host). Each module's call is guarded; a cancel counts even when the module throws after it.

	public void Damaging( SuperuserHostState state, Component.IDamageable.DamageEvent e )
	{
		for ( var i = 0; i < _entries.Count && !e.Cancelled; i++ )
		{
			if ( !_entries[i].IsRunning ) continue;
			state.BeginEvent();
			try
			{
				_instances[i].OnDamage( e.Victim, e.Instigator );
			}
			catch ( Exception ex )
			{
				Fault( i, "OnDamage", ex );
			}

			if ( state.Cancelled ) e.Cancelled = true;
		}
	}

	/// <summary>A player is about to spawn something; true when it is refused (a vanished player) or a module cancelled it.</summary>
	public bool Spawning( SuperuserHostState state, Connection player )
	{
		if ( state.Vanish.Quiets( player ) ) return true;
		for ( var i = 0; i < _entries.Count; i++ )
		{
			if ( !_entries[i].IsRunning ) continue;
			state.BeginEvent();
			try
			{
				_instances[i].OnSpawn( player );
			}
			catch ( Exception ex )
			{
				Fault( i, "OnSpawn", ex );
			}

			if ( state.Cancelled ) return true;
		}

		return false;
	}

	/// <summary>A player's tool is about to act; true when it is refused (a vanished player) or a module cancelled it.</summary>
	public bool Tooling( SuperuserHostState state, Connection player, GameObject tool )
	{
		if ( state.Vanish.Quiets( player ) ) return true;
		for ( var i = 0; i < _entries.Count; i++ )
		{
			if ( !_entries[i].IsRunning ) continue;
			state.BeginEvent();
			try
			{
				_instances[i].OnTool( player, tool );
			}
			catch ( Exception ex )
			{
				Fault( i, "OnTool", ex );
			}

			if ( state.Cancelled ) return true;
		}

		return false;
	}

	/// <summary>
	/// A physgun grab (<c>carry</c> false) or a hand pickup; true when vanish refuses it (a vanished grabber, or a
	/// vanished player grabbed by someone who can't see them) or a module cancelled it.
	/// </summary>
	public bool Grabbing( SuperuserHostState state, SuperuserGameAdapter adapter, Connection player, GameObject target, bool carry )
	{
		if ( state.Vanish.RefusesGrab( adapter, player, target ) ) return true;
		for ( var i = 0; i < _entries.Count; i++ )
		{
			if ( !_entries[i].IsRunning ) continue;
			state.BeginEvent();
			try
			{
				if ( carry ) _instances[i].OnCarry( player, target );
				else _instances[i].OnPhysgunGrab( player, target );
			}
			catch ( Exception ex )
			{
				Fault( i, carry ? "OnCarry" : "OnPhysgunGrab", ex );
			}

			if ( state.Cancelled ) return true;
		}

		return false;
	}

	/// <summary>A player's request arrived (before the rate limit): every running module hears it; one that throws is logged and changes nothing.</summary>
	public void Requested( Connection player )
	{
		for ( var i = 0; i < _entries.Count; i++ )
		{
			if ( !_entries[i].IsRunning ) continue;
			try
			{
				_instances[i].OnRequest( player );
			}
			catch ( Exception ex )
			{
				Fault( i, "OnRequest", ex );
			}
		}
	}

	public void Moved( Connection player )
	{
		for ( var i = 0; i < _entries.Count; i++ )
		{
			if ( !_entries[i].IsRunning ) continue;
			try
			{
				_instances[i].OnMoved( player );
			}
			catch ( Exception ex )
			{
				Fault( i, "OnMoved", ex );
			}
		}
	}

	public void Join( SuperuserHostState state, Connection player )
	{
		for ( var i = 0; i < _entries.Count; i++ )
		{
			if ( !_entries[i].IsRunning ) continue;
			try
			{
				_instances[i].OnJoin( player );
			}
			catch ( Exception ex )
			{
				Fault( i, "OnJoin", ex );
			}
		}
	}

	public void Leave( SuperuserHostState state, Connection player )
	{
		for ( var i = 0; i < _entries.Count; i++ )
		{
			if ( !_entries[i].IsRunning ) continue;
			try
			{
				_instances[i].OnLeave( player );
			}
			catch ( Exception ex )
			{
				Fault( i, "OnLeave", ex );
			}
		}
	}

	/// <summary>Tells a running module one of its settings changed.</summary>
	public void SettingChanged( string id, string key )
	{
		var index = Index( id );
		if ( index < 0 || !_entries[index].IsRunning ) return;
		try
		{
			_instances[index].OnSettingChanged( key );
		}
		catch ( Exception ex )
		{
			Fault( index, "OnSettingChanged", ex );
		}
	}

	/// <summary>Whether a module with this id is installed (running or not).</summary>
	public bool Has( string id ) => id is not null && Index( id ) >= 0;

	/// <summary>Whether any module is running (nothing to ask otherwise).</summary>
	public bool AnyRunning()
	{
		foreach ( var entry in _entries )
			if ( entry.IsRunning ) return true;
		return false;
	}

	/// <summary>Every module found, in the order they were found (a copy).</summary>
	public List<SuperuserModuleEntry> Entries() => _entries.ToList();

	/// <summary>A module's own description ("" when it gives none or throws).</summary>
	public string Describe( string id )
	{
		var index = Index( id );
		if ( index < 0 || _instances[index] is null ) return "";
		try
		{
			var text = _instances[index].Description() ?? "";
			return text.Length > SuperuserModuleEntry.MaximumTextLength ? text.Substring( 0, SuperuserModuleEntry.MaximumTextLength ) : text;
		}
		catch ( Exception )
		{
			return "";
		}
	}

	/// <summary>Why a module isn't running, as its errors list (empty when it runs).</summary>
	public List<string> Errors( string id )
	{
		var errors = new List<string>();
		var index = Index( id );
		if ( index >= 0 && !_entries[index].IsRunning && _entries[index].Reason != "" ) errors.Add( _entries[index].Reason );
		return errors;
	}

	/// <summary>Asks a running module for a page of one of its menu lists; null when it isn't running, gave none or threw.</summary>
	public string MenuPage( string id, Connection caller, string list, string key, string search, int page )
	{
		var index = Index( id );
		if ( index < 0 || !_entries[index].IsRunning ) return null;
		try
		{
			return _instances[index].MenuPage( caller, list, key, search, page );
		}
		catch ( Exception e )
		{
			Fault( index, "MenuPage", e );
			return null;
		}
	}

	void Fault( int index, string where, Exception e )
	{
		if ( RealTime.Now - _faultedAt[index] < FaultLogSeconds ) return;
		_faultedAt[index] = RealTime.Now;
		Log.Warning( $"Superuser: the module {_entries[index].Id} threw in {where}: {e.Message}" );
	}

	string NotRunning( List<string> ids )
	{
		foreach ( var id in ids )
			if ( !IsRunning( id ) ) return id;
		return null;
	}

	bool IsRunning( string id )
	{
		var index = Index( id );
		return index >= 0 && _entries[index].IsRunning;
	}

	int Index( string id )
	{
		for ( var i = 0; i < _entries.Count; i++ )
			if ( _entries[i].Id == id ) return i;
		return -1;
	}

	string Summary()
	{
		if ( _entries.Count == 0 ) return "none";
		var parts = new List<string>();
		foreach ( var entry in _entries ) parts.Add( $"{(entry.Id == "" ? entry.TypeName : entry.Id)} {entry.State}" );
		return string.Join( ", ", parts );
	}

	static string Label( SuperuserModuleEntry entry ) => entry.Title == "" || entry.Title == entry.Id ? entry.Id : $"{entry.Title} ({entry.Id})";
}
