/// <summary>The host sends only display settings. Each client reads its own finished Sandbox HUD frame.</summary>
public sealed class SuperuserBetterHudNet : Component
{
	[Sync( SyncFlags.FromHost )] public bool ShowAmmo { get; set; }
	[Sync( SyncFlags.FromHost )] public bool ShowVitals { get; set; }
	[Sync( SyncFlags.FromHost )] public bool Bloom { get; set; } = true;
	[Sync( SyncFlags.FromHost )] public bool SpawnAnimation { get; set; } = true;
	[Sync( SyncFlags.FromHost )] public bool Chromatic { get; set; } = true;
	[Sync( SyncFlags.FromHost )] public float Delay { get; set; } = 4f;
	[Sync( SyncFlags.FromHost )] public float Duration { get; set; } = 2f;
	[Sync( SyncFlags.FromHost )] public float IdleOpacity { get; set; } = 0.45f;

	VitalsSection _vitals;
	SuperuserBetterHudAmmo _ammo;
	Sandbox.UI.Panel _meters;
	SuperuserBetterHudVital _hp;
	SuperuserBetterHudVital _ap;
	Guid _playerId;
	SuperuserBetterHudMotion _motion;
	PlayerInventory _inventory;

	protected override void OnPreRender()
	{
		if ( _vitals is null || !_vitals.Canvas.IsValid )
		{
			var layer = Scene.Get<HudLayer>();
			if ( !layer.IsValid() || layer.Canvas is null || !layer.Canvas.IsValid ) return;
			_vitals = layer.Canvas.Section<VitalsSection>( false );
			if ( _vitals is null ) return;
		}

		var data = _vitals.Data;
		var player = Player.FindLocalPlayer();
		var now = RealTime.Now;
		var visible = player.IsValid() && !_vitals.Hidden;
		var vitals = ShowVitals && visible && data.ShowVitals;
		var ammo = ShowAmmo && visible && data.ShowAmmo;
		var spawned = player.IsValid() && player.Id != _playerId;
		if ( spawned ) _playerId = player.Id;
		_motion ??= new SuperuserBetterHudMotion();
		_motion.Update( now, spawned, vitals || ammo, data.Health, data.Armour, data.MaxHealth, SpawnAnimation, Chromatic );
		if ( vitals )
		{
			if ( _meters is null || !_meters.IsValid ) BuildMeters();
			if ( spawned )
			{
				_hp.Conceal();
				_ap.Conceal();
			}
			_hp.Present( data.Health, data.MaxHealth, now, Delay, Duration, IdleOpacity );
			_ap.Present( data.Armour, (int)player.MaxArmour, now, Delay, Duration, IdleOpacity );
			_hp.Decorate( Bloom, _motion );
			_ap.Decorate( Bloom, _motion );
			data.ShowVitals = false;
		}
		else if ( _meters is not null && _meters.IsValid )
		{
			_hp.Conceal();
			_ap.Conceal();
		}

		if ( ammo )
		{
			if ( !_inventory.IsValid() || _inventory.Player != player )
				_inventory = player.Components.Get<PlayerInventory>();
			var item = _inventory.IsValid() ? _inventory.ActiveWeapon : null;
			ammo = item.IsValid();
			if ( ammo )
			{
				if ( _ammo is null || !_ammo.IsValid ) _ammo = _vitals.Canvas.Parent.AddChild<SuperuserBetterHudAmmo>();
				var current = data.UsesClips ? data.Clip : data.Reserve;
				_ammo.Present( item.Id, Math.Max( 0, current ), data.UsesClips ? data.ClipMaxSize : 0,
					data.UsesClips ? data.Reserve : -1, data.HasSecondary ? data.Secondary : -1, item.IsReloading, Delay, Duration, IdleOpacity );
				_ammo.Decorate( Bloom, _motion );
				data.ShowAmmo = false;
			}
		}
		if ( !ammo && _ammo is not null && _ammo.IsValid ) _ammo.Conceal();

		// Only replace the readouts we drew. Sandbox rebuilds this frame without touching saved preferences.
		if ( vitals || ammo ) _vitals.Data = data;
	}

	void BuildMeters()
	{
		_meters = _vitals.Canvas.Parent.AddChild<Sandbox.UI.Panel>( "superuser-hud-vitals" );
		_meters.Style.Position = Sandbox.UI.PositionMode.Absolute;
		_meters.Style.Left = Hud.MarginLength;
		_meters.Style.Bottom = Hud.MarginLength;
		_meters.Style.PointerEvents = Sandbox.UI.PointerEvents.None;
		_meters.Style.Set( "gap", "28px" );
		_hp = _meters.AddChild( new SuperuserBetterHudVital( false ) );
		_ap = _meters.AddChild( new SuperuserBetterHudVital( true ) );
	}

	protected override void OnDisabled()
	{
		if ( _ammo is not null && _ammo.IsValid ) _ammo.Delete( true );
		if ( _meters is not null && _meters.IsValid ) _meters.Delete( true );
		_meters = null;
		_hp = null;
		_ap = null;
		_ammo = null;
		_vitals = null;
		_inventory = null;
	}
}
