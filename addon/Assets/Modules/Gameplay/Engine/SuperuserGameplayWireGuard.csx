/// <summary>
/// Host only. Neither the inspect menu's Ignite nor Sandbox's signal RPCs have a cancellable event.
/// Sweep the relevant component indexes, including saved contraptions. Budget both components and individual
/// connections: a single output can have thousands of wires. Keep going next tick rather than skipping the tail.
/// </summary>
public sealed class SuperuserGameplayWireGuard : Component
{
	const int Budget = 128;
	const int FireBudget = 64;
	const float SweepInterval = 0.2f;
	const float FireInterval = 0.05f;

	SuperuserHost _host;
	int _version = -1;
	bool _players, _explosives, _lights, _igniters, _denied, _radius, _fires;
	bool _wirebox;
	float _next, _nextFire;
	List<Component> _work = new List<Component>();
	List<GameObject> _devices = new List<GameObject>();
	List<FireDamage> _burning = new List<FireDamage>();
	Dictionary<Guid, int> _counts = new Dictionary<Guid, int>();
	int _index, _port, _device, _fire;
	int _wire = -1;

	protected override void OnFixedUpdate()
	{
		if ( GameObject.IsDestroyed || !SuperuserHost.IsHostMachine() ) return;
		if ( !_host.IsValid() || _host.GameObject.IsDestroyed )
		{
			_host = SuperuserHost.Find( Scene );
			_version = -1;
		}
		if ( _host is null || _host.State is null || !_host.State.IsReady ) return;
		var state = _host.State;
		if ( _version != state.Settings.Version ) Configure( state );
		if ( _fires ) CheckFires( state );
		if ( !_players && !_explosives && !_lights && !_igniters && !_denied && !_radius ) return;
		if ( _index >= _work.Count && _device >= _devices.Count )
		{
			if ( RealTime.Now < _next ) return;
			Collect();
		}

		int budget = Budget;
		while ( budget > 0 && _index < _work.Count )
		{
			Component item = _work[_index];
			budget--;
			if ( item.IsValid() && !item.GameObject.IsDestroyed )
			{
				if ( item is ManualLink link ) CheckLink( state, link );
				else if ( item is CameraEntity camera ) CheckCamera( state, camera );
				else if ( item is ButtonEntity || item is SeatSignals || item is MotorEntity || item is LengthConstraintEntity )
				{
					budget = CheckOutput( state, item, budget );
					if ( _wire >= 0 ) continue;
					if ( item is SeatSignals && ++_port < 3 ) continue;
				}
				else CheckDevice( state, item );
			}
			_index++;
			_port = 0;
			_wire = -1;
		}
		while ( budget > 0 && _device < _devices.Count )
		{
			GameObject go = _devices[_device++];
			if ( go.IsValid() && !go.IsDestroyed ) SuperuserGameplayWirebox.Check( state, go, null );
			budget--;
		}
	}

	void Configure( SuperuserHostState state )
	{
		var saved = state.Data.Settings.Find( "gameplay" );
		var registry = state.Settings.Registry;
		_players = Restricted( registry, saved, SuperuserGameplayWire.Players, "true" );
		_explosives = Restricted( registry, saved, SuperuserGameplayWire.Explosives, "true" );
		_lights = Restricted( registry, saved, SuperuserGameplayWire.Lights, "true" );
		_igniters = Restricted( registry, saved, SuperuserGameplayWire.Igniters, "true" );
		_denied = Restricted( registry, saved, SuperuserGameplayWire.Denied, "" );
		_radius = Restricted( registry, saved, SuperuserGameplayWire.Radius, "0" );
		_fires = Restricted( registry, saved, SuperuserGameplayWire.Fires, "-1" );
		_version = state.Settings.Version;
		_work.Clear();
		_devices.Clear();
		_burning.Clear();
		_counts.Clear();
		_index = _port = _device = _fire = 0;
		_wire = -1;
		_next = _nextFire = 0;
	}

	static bool Restricted( SuperuserSettingRegistry registry, SuperuserSettingValues saved, string key, string standard )
		=> registry.Value( key ) != standard || (saved is not null && saved.HasOverrides( key ));

	void Collect()
	{
		_next = RealTime.Now + SweepInterval;
		_work.Clear();
		_devices.Clear();
		_index = _device = 0;
		_wirebox = TypeLibrary.GetType( "WireNode" ) is not null;
		if ( _players || _explosives || _lights || _denied )
		{
			_work.AddRange( Scene.GetAllComponents<ManualLink>() );
			// Welded and same-root connections need no ManualLink. Sandbox's six public signal outputs:
			_work.AddRange( Scene.GetAllComponents<ButtonEntity>() );
			_work.AddRange( Scene.GetAllComponents<SeatSignals>() );
			_work.AddRange( Scene.GetAllComponents<MotorEntity>() );
			_work.AddRange( Scene.GetAllComponents<LengthConstraintEntity>() );
		}
		if ( _players ) _work.AddRange( Scene.GetAllComponents<CameraEntity>() );
		if ( _radius || (_wirebox && (_lights || _denied)) )
		{
			_work.AddRange( Scene.GetAllComponents<PointLightEntity>() );
			_work.AddRange( Scene.GetAllComponents<SpotLightEntity>() );
		}
		if ( !_wirebox ) return;
		if ( _explosives || _denied )
		{
			_work.AddRange( Scene.GetAllComponents<HandGrenadeWeapon>() );
			_work.AddRange( Scene.GetAllComponents<RpgWeapon>() );
			_work.AddRange( Scene.GetAllComponents<Mp5Weapon>() );
			_work.AddRange( Scene.GetAllComponents<DynamiteEntity>() );
		}
		_devices.AddRange( Scene.FindAllWithTag( "wire" ) );
	}

	public static Connection DeviceOwner( GameObject go )
	{
		var ownable = go.Components.Get<Ownable>( FindMode.Enabled | FindMode.Disabled | FindMode.InSelf | FindMode.InAncestors );
		return ownable is null ? null : ownable.Owner;
	}

	public static bool Refuses( SuperuserHostState state, Component source, Component target, string input )
	{
		if ( !target.IsValid() || string.IsNullOrEmpty( input ) ) return false;
		var owner = source.IsValid() ? DeviceOwner( source.GameObject ) : null;
		var ranks = state.Settings.Ranks( state, owner ?? DeviceOwner( target.GameObject ) );
		var registry = state.Settings.Registry;
		string device = target.ToString();
		if ( SuperuserGameplayWireRules.Listed( registry.ValueFor( SuperuserGameplayWire.Denied, ranks ), device, input ) ) return true;
		if ( registry.ValueFor( SuperuserGameplayWire.Players, ranks ) == "false"
			&& target.Components.Get<Player>( FindMode.Enabled | FindMode.Disabled | FindMode.InSelf | FindMode.InAncestors ) is not null ) return true;
		if ( SuperuserGameplayWireRules.Explosive( device, input ) ) return registry.ValueFor( SuperuserGameplayWire.Explosives, ranks ) == "false";
		if ( SuperuserGameplayWireRules.LightInput( device, input ) ) return registry.ValueFor( SuperuserGameplayWire.Lights, ranks ) == "false";
		return device == "WireIgniter" && input == "A" && registry.ValueFor( SuperuserGameplayWire.Igniters, ranks ) == "false";
	}

	// The game stamps both carrier children. Destroy just one, letting ManualLink.OnDestroy disconnect the
	// specific port, release its input, replicate the output and remove the paired child. Never remove an endpoint.
	static void CheckLink( SuperuserHostState state, ManualLink link )
	{
		var source = link.SignalSource;
		var target = link.SignalTarget;
		if ( !source.IsValid() || !target.IsValid() || !link.Body.IsValid() || link.Body.IsDestroyed ) return;
		if ( link.GameObject.Parent != source.GameObject.Root || link.Body.Parent != target.GameObject.Root ) return;
		if ( link.GameObject == source.GameObject || link.Body == target.GameObject ) return;
		var other = link.Body.Components.Get<ManualLink>( true );
		if ( other is null || other.Body != link.GameObject ) return;
		if ( Refuses( state, source, target, link.SignalInputId ) ) link.GameObject.Destroy();
	}

	int CheckOutput( SuperuserHostState state, Component source, int budget )
	{
		SignalOutput output = null;
		if ( source is ButtonEntity button ) output = button.Pressed;
		if ( source is MotorEntity motor ) output = motor.AngleOutput;
		if ( source is LengthConstraintEntity hydraulic ) output = hydraulic.Position;
		if ( source is SeatSignals seat ) output = _port == 0 ? seat.Entered : _port == 1 ? seat.Exited : seat.Occupied;
		if ( output is null || output.Connections is null )
		{
			_wire = -1;
			return budget;
		}
		var wires = output.Connections;
		if ( _wire < 0 || _wire >= wires.Count ) _wire = wires.Count - 1;
		bool changed = false;
		while ( budget > 0 && _wire >= 0 )
		{
			SignalConnection wire = wires[_wire];
			budget--;
			if ( wire is not null && Refuses( state, source, wire.Target, wire.Input ) )
			{
				// Remove in place. The delayed-signal queue checks this same list before delivery.
				wires.RemoveAt( _wire );
				if ( wire.Target is PointLightEntity light && string.Equals( wire.Input, "Toggle", System.StringComparison.OrdinalIgnoreCase ) ) light.ToggleSignal( false );
				changed = true;
			}
			_wire--;
		}
		if ( changed && source.Network.Active ) source.GameObject.Network.Refresh( source );
		return budget;
	}

	static void CheckCamera( SuperuserHostState state, CameraEntity camera )
	{
		if ( !camera.Tracking || camera.TrackingTarget == CameraTrackingTarget.Owner || camera.TrackingTarget == CameraTrackingTarget.NearestNpc ) return;
		var owner = DeviceOwner( camera.GameObject );
		if ( owner is null || state.Settings.Registry.ValueFor( SuperuserGameplayWire.Players, state.Settings.Ranks( state, owner ) ) != "false" ) return;
		if ( camera.TrackingTarget == CameraTrackingTarget.NearestPlayer ) camera.Tracking = false;
		else camera.TrackingTarget = CameraTrackingTarget.NearestNpc;
		if ( camera.Network.Active ) camera.GameObject.Network.Refresh( camera );
	}

	void CheckDevice( SuperuserHostState state, Component device )
	{
		if ( _radius && (device is PointLightEntity || device is SpotLightEntity) )
		{
			var owner = DeviceOwner( device.GameObject );
			if ( owner is not null )
			{
				var cap = (float)state.Settings.Registry.NumberFor( SuperuserGameplayWire.Radius, state.Settings.Ranks( state, owner ) );
				if ( cap > 0 && device is PointLightEntity point && !(point.Radius <= cap) ) point.Radius = cap;
				if ( cap > 0 && device is SpotLightEntity spot && !(spot.Radius <= cap) ) spot.Radius = cap;
			}
		}
		if ( device is BaseSandboxWeapon weapon && weapon.HasOwner ) return;
		if ( _wirebox && (_lights || _explosives || _denied) ) SuperuserGameplayWirebox.Check( state, device.GameObject.Root, device );
	}

	// As in GameManager.ExtinguishInspectedObject, destroy the ignite *child*, not the prop. Leave other
	// damage components, player-command fires and burns attributed to a combat attacker alone.
	void CheckFires( SuperuserHostState state )
	{
		if ( _fire >= _burning.Count )
		{
			if ( RealTime.Now < _nextFire ) return;
			_nextFire = RealTime.Now + FireInterval;
			_burning.Clear();
			Scene.GetAll<FireDamage>( _burning );
			_counts.Clear();
			_fire = 0;
		}
		var end = Math.Min( _fire + FireBudget, _burning.Count );
		while ( _fire < end )
		{
			FireDamage fire = _burning[_fire++];
			if ( !fire.IsValid() || !fire.Enabled ) continue;
			var child = fire.GameObject;
			var parent = child.Parent;
			if ( child.IsDestroyed || !parent.IsValid() || child.Root == child || parent.Tags.Has( "player" ) ) continue;
			var prefab = child.PrefabInstanceSource;
			if ( prefab != "prefabs/engine/ignite.prefab" && prefab != "/prefabs/engine/ignite.prefab" && child.Name != "ignite" ) continue;
			var prop = parent.Components.Get<Prop>( true );
			if ( prop is not null && prop.LastAttacker.IsValid() ) continue;
			var owner = DeviceOwner( parent );
			var limit = state.Settings.Registry.NumberFor( SuperuserGameplayWire.Fires, state.Settings.Ranks( state, owner ) );
			if ( limit < 0 ) continue;
			var id = owner is null ? Guid.Empty : owner.Id;
			var count = _counts.ContainsKey( id ) ? _counts[id] : 0;
			if ( count < limit )
			{
				_counts[id] = count + 1;
				continue;
			}
			child.Destroy();
			if ( parent.Network.Active ) parent.Network.Refresh( child );
		}
	}
}
