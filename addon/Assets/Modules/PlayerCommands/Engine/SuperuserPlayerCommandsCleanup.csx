/// <summary>A single host-side cleanup. Only objects selected at the command are considered, even if new ones spawn while it drains.</summary>
public sealed class SuperuserPlayerCommandsCleanup
{
	const int Batch = 12;
	const string Permission = SuperuserPlayerCommandsCatalog.Prefix + "cleanup";
	Connection _caller;
	Connection _target;
	string _owner;
	string _label;
	List<GameObject> _pending;
	List<GameObject> _deferred;
	List<Guid> _parents;
	int _removed;
	bool _capturing;
	CleanupEvent _mapEvent;

	public void Start( Scene scene, Connection caller )
	{
		if ( _capturing || _pending is not null )
		{
			Superuser.Refuse( "conflict", "A cleanup is already running. Wait for it to finish." );
			return;
		}

		_target = null;
		_owner = "";
		_label = "map";
		_removed = 0;
		if ( Superuser.HasArg( "target" ) )
		{
			_target = Superuser.ArgConnection( "target" );
			if ( _target is null )
			{
				Superuser.Refuse( "notfound", "That player isn't online any more." );
				return;
			}
			_owner = Superuser.ArgPlayer( "target" );
			_label = _target.DisplayName;
			var owned = new List<GameObject>();
			foreach ( var ownable in scene.GetAllComponents<Ownable>() )
			{
				var owner = ownable.Owner;
				var go = ownable.GameObject;
				if ( owner is not null && owner.Id == _target.Id && go.Root.Id == go.Id && !go.IsDestroyed ) owned.Add( go );
			}
			var cleaning = new CleanupEvent { Client = _target, Objects = owned };
			scene.RunEvent<ICleanupEvents>( listener => listener.OnCleaningUp( cleaning ) );
			if ( cleaning.Cancelled )
			{
				Superuser.Refuse( "cancelled", $"Something on the server stopped the cleanup of {_label}'s things." );
				return;
			}
			if ( owned.Count == 0 )
			{
				Superuser.Refuse( "nochange", $"{_label} has nothing spawned." );
				return;
			}
			_pending = owned;
		}
		else
		{
			var cleanup = scene.GetSystem<CleanupSystem>();
			if ( cleanup is null || !cleanup.HasBaseline )
			{
				Superuser.Refuse( "unsupported", "Sandbox's cleanup isn't ready on this map yet." );
				return;
			}
			// Sandbox alone knows the baseline. Let it restore the map, notify clients and remove the first batch.
			_capturing = true;
			CleanupEvent map = null;
			List<GameObject> deferred = null;
			try
			{
				cleanup.Cleanup();
				map = _mapEvent;
				deferred = _deferred;
			}
			finally
			{
				_capturing = false;
				_mapEvent = null;
				_deferred = null;
			}
			if ( map is null || map.Cancelled )
			{
				Superuser.Refuse( "cancelled", "Sandbox didn't complete the map cleanup." );
				return;
			}
			var registry = Registry( scene );
			foreach ( var go in map.Objects )
			{
				if ( !go.IsDestroyed ) continue;
				if ( registry is not null ) registry.ForgetDestroyed( go );
				_removed++;
			}
			Record( registry, _removed );
			if ( deferred is null )
			{
				if ( registry is not null && _removed > 0 ) registry.CleanupComplete();
				Superuser.Reply( $"Map cleanup complete. Removed {_removed} objects." );
				return;
			}
			// Unlike a player's roots, the native list can include effects parented to baseline map objects.
			_parents = new List<Guid>( deferred.Count );
			foreach ( var go in deferred ) _parents.Add( go.IsValid() && go.Parent is not null ? go.Parent.Id : Guid.Empty );
			_pending = deferred;
		}

		_caller = caller;
		Superuser.Reply( $"Cleanup ({_label}): removed {_removed}, queued {_pending.Count} for cleanup in batches." );
	}

	/// <summary>Only intercept the immediate map reset started above, never other add-ons' or Sandbox's own requests.</summary>
	public void Capture( Scene scene, CleanupEvent e )
	{
		if ( !_capturing || _mapEvent is not null || e.Client is not null ) return;
		_mapEvent = e;
		if ( e.Cancelled ) return;
		var objects = e.Objects;
		if ( objects.Count > Batch )
		{
			var deferred = objects.GetRange( Batch, objects.Count - Batch );
			objects.RemoveRange( Batch, deferred.Count );
			// Listeners later in the scene's order must also be able to keep or veto the deferred objects.
			var review = new CleanupEvent { Objects = deferred };
			scene.RunEvent<ICleanupEvents>( listener => listener.OnCleaningUp( review ) );
			if ( review.Cancelled )
			{
				e.Cancelled = true;
				return;
			}
			if ( deferred.Count > 0 ) _deferred = deferred;
		}
		for ( var i = objects.Count - 1; i >= 0; i-- )
			if ( !Safe( objects[i] ) ) objects.RemoveAt( i );
	}

	bool Safe( GameObject go )
	{
		if ( !go.IsValid() || go.IsDestroyed || go.Parent is null || go.Root.IsDestroyed ) return false;
		if ( (go.Flags & (GameObjectFlags.Hidden | GameObjectFlags.DontDestroyOnLoad)) != (GameObjectFlags)0 ) return false;
		if ( go.Components.Get<Player>( FindMode.EverythingInSelfAndDescendants ) is not null
			|| go.Components.Get<PlayerData>( FindMode.EverythingInSelfAndDescendants ) is not null
			|| go.Components.Get<MapInstance>( FindMode.EverythingInSelfAndDescendants ) is not null ) return false;
		if ( _target is null ) return go.Components.Get<Player>( FindMode.Enabled | FindMode.Disabled | FindMode.InAncestors ) is null;
		if ( go.Id != go.Root.Id ) return false;
		var claim = go.Components.Get<Ownable>( FindMode.EverythingInSelf );
		if ( claim is null || claim.Owner is null || claim.Owner.Id != _target.Id ) return false;
		foreach ( var child in go.Components.GetAll<Ownable>( FindMode.Enabled | FindMode.Disabled | FindMode.InDescendants ) )
			if ( child.Owner is null || child.Owner.Id != _target.Id ) return false;
		return true;
	}

	// Prop protection is optional. If running, free its slots now instead of waiting for the periodic sweep.
	static SuperuserPropProtectionProps Registry( Scene scene )
	{
		var net = SuperuserPropProtectionNet.Find( scene );
		return net is not null && net.IsRunning ? net.State.Props : null;
	}

	static void Record( SuperuserPropProtectionProps registry, int count )
	{
		if ( registry is not null && count > 0 ) registry.Activity.Removed( SuperuserPropProtectionState.Now(), count );
	}

	public void Step( Scene scene )
	{
		if ( _pending is null || !SuperuserHost.IsHostMachine() ) return;
		if ( (_caller is not null && (Connection.Find( _caller.Id ) is null || !Superuser.Has( _caller, Permission )))
			|| (_target is not null && (Connection.Find( _target.Id ) is null || Superuser.IsHidden( _owner, _caller )
				|| (_caller is not null && !Superuser.MayAct( _caller, Permission, _owner )))) )
		{
			Finish( true );
			return;
		}
		var registry = Registry( scene );
		var before = _removed;
		for ( var i = 0; i < Batch && _pending.Count > 0; i++ )
		{
			var index = _pending.Count - 1;
			var go = _pending[index];
			_pending.RemoveAt( index );
			if ( !Safe( go ) || (_parents is not null && go.Parent.Id != _parents[index]) ) continue;
			go.Destroy();
			if ( !go.IsDestroyed ) continue;
			if ( registry is not null ) registry.ForgetDestroyed( go );
			_removed++;
		}
		Record( registry, _removed - before );
		if ( _pending.Count == 0 ) Finish( false );
	}

	public void Finish( bool cancelled )
	{
		if ( _pending is null ) return;
		_pending = null;
		_parents = null;
		if ( _removed > 0 )
		{
			var registry = Registry( Game.ActiveScene );
			if ( registry is not null ) registry.CleanupComplete();
		}
		var text = (cancelled ? "Cleanup stopped" : "Cleanup complete") + $" ({_label}): removed {_removed} objects.";
		Log.Info( "Superuser: " + text );
		if ( _caller is not null && Connection.Find( _caller.Id ) is not null ) Superuser.Notify( _caller, text );
		_caller = null;
		_target = null;
	}
}
