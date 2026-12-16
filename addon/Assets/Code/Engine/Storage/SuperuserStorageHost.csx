/// <summary>Only the original host can select local storage. A successor continues using the existing in-memory handoff.</summary>
public sealed class SuperuserStorageHost
{
	const float Interval = 45f;
	SuperuserDataStore _local;
	SuperuserStorageMigration _migration;
	string _failure;
	string _lastWarning;
	float _due;
	public SuperuserBufferedStore Buffered { get; private set; }

	public void Begin( SuperuserHostState state, SuperuserStore store )
	{
		_local = store as SuperuserDataStore;
		if ( store is SuperuserBufferedStore buffered ) Use( state, buffered );
	}

	void Use( SuperuserHostState state, SuperuserBufferedStore store )
	{
		Buffered = store;
		_due = RealTime.Now + Interval;
		state.Data.Audit.Daily = entry => store.Logs.Append( entry );
	}

	public SuperuserCommandResult Run( SuperuserHostState state, string actor, string action )
	{
		if ( !state.Resolver.MayEditRanks( actor ).IsAllowed ) return SuperuserCommandResult.Refused( "denied", "Only owners manage storage." );
		if ( action == "status" )
		{
			if ( _failure is not null ) return SuperuserCommandResult.Refused( "failed", _failure );
			var mode = state.IsMigrated ? "session" : Buffered is not null ? "sharded" : _local is null ? "custom" : _migration is null ? "legacy" : "converting";
			return SuperuserCommandResult.Success( mode );
		}
		if ( action == "flush" )
		{
			if ( Buffered is null ) return SuperuserCommandResult.Refused( "nochange", "Manual flush requires sharded storage." );
			var error = state.Checkpoint();
			return error is null ? SuperuserCommandResult.Success( "Pending changes saved." ) : SuperuserCommandResult.Refused( "storage", error );
		}
		if ( action != "convert" || Buffered is not null || _local is null || _migration is not null )
			return SuperuserCommandResult.Refused( "nochange", "Only an original host using legacy local storage can convert once." );
		if ( !state.Menu.CanConvert || !state.Journal.CanConvert )
			return SuperuserCommandResult.Refused( "storage", "Wait for player and audit data to finish loading and resolve any player or journal errors first." );
		_failure = null;
		_migration = new SuperuserStorageMigration( _local );
		return SuperuserCommandResult.Success( "converting" );
	}

	public void Update( SuperuserHostState state, SuperuserHost host, float now )
	{
		if ( _migration is not null )
		{
			try
			{
				if ( !_migration.Step( state ) ) return;
			}
			catch ( Exception e )
			{
				_migration = null;
				_failure = "Conversion failed: " + e.Message;
				state.NotifyStaff( host, _failure );
				return;
			}
			state.Handoff.SwitchTo( _migration.Target );
			Use( state, _migration.Target );
			_migration = null;
			state.Menu.Audit.Converted( state );
			state.Menu.Changed();
			Log.Info( "Superuser: conversion complete. Sharded storage active." );
		}
		if ( Buffered is null || now < _due ) return;
		var problem = state.Checkpoint();
		_due = now + (problem is null ? Interval : 5f);
		if ( problem is not null && problem != _lastWarning ) state.NotifyStaff( host, "Storage flush failed; retrying: " + problem );
		_lastWarning = problem;
	}
}
