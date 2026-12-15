/// <summary>
/// Prop driving: flying a driven prop (drive without physics), the player's own machine says where the prop is and the
/// host puts it there; and Sandbox's start-driving request doesn't check prop protection. Disallowed drives are stopped
/// cleanly without flagging (Sandbox's own Inspector menu offers Drive on others' props). Flown prop speed is measured
/// at the prop's bounds center against Sandbox's drive speed (with sprint), and blocking stops the drive cleanly.
/// </summary>
public sealed class CAnticheatDriveCheck : CAnticheatMotionCheck
{
	// The shortest stretch a speed is measured over (s)
	const double Window = 0.5;
	const int MostPlayers = 256;

	Dictionary<Guid, Guid> _driven = new Dictionary<Guid, Guid>();
	Dictionary<Guid, Vector3> _from = new Dictionary<Guid, Vector3>();
	Dictionary<Guid, double> _fromAt = new Dictionary<Guid, double>();
	Dictionary<Guid, bool> _hadNoclip = new Dictionary<Guid, bool>();
	CAnticheatDriveHook _stopper;

	public override string Id() => "drive";
	public override string Title() => "Prop driving";
	public override string Description() => "Flying a driven prop faster than the server's drive speed (with sprint) allows. Drives of props the server's rules don't let the player touch are stopped cleanly without a flag. Blocking stops the drive.";
	public override string Actions() => "log,block,kick,ban";

	public override void Define()
	{
		Setting( "slack", "integer", "Speed slack (%)", "How much faster than the drive speed with sprint a flown prop may move.", 0, 400, "50", "25", "10", false );
		Setting( "margin", "integer", "Distance margin (units)", "Distance on top of the slack in each measured stretch, for the server easing the prop after the player's game.", 0, 1024, "128", "64", "32", true );
	}

	public override void Look( Connection player, GameObject body, double now, bool excused, bool fresh )
	{
		var id = player.Id;
		var owner = body.Components.Get<Player>();
		var driven = owner is null ? null : owner.Driving;
		var prop = driven is null || !driven.IsValid() ? null : driven.Components.Get<DrivenProp>();
		if ( prop is null )
		{
			Forget( player );
			return;
		}

		var at = DriveCenter( driven );
		var started = !_driven.ContainsKey( id ) || _driven[id] != driven.Id;
		if ( started )
		{
			if ( !_driven.ContainsKey( id ) && _driven.Count >= MostPlayers ) return;
			_driven[id] = driven.Id;
			_from[id] = at;
			_fromAt[id] = now;
			_hadNoclip[id] = prop.HasPhysics && driven.Tags.Has( "noclip" );
			if ( !CAnticheatReach.MaySelect( driven.Root, player ) ) StopDrive( player, driven, prop );
			return;
		}

		// With physics the server pushes it at the drive speed it allows
		if ( prop.HasPhysics )
		{
			_hadNoclip[id] = driven.Tags.Has( "noclip" );
			_from[id] = at;
			_fromAt[id] = now;
			return;
		}

		var time = now - _fromAt[id];
		if ( time < Window ) return;
		var moved = at.Distance( _from[id] );
		_from[id] = at;
		_fromAt[id] = now;
		var top = Player.DriveSpeed * Player.DriveSprintMultiplier;
		var allowed = top * time * (1.0 + Number( "slack" ) / 100.0) + Number( "margin" );
		if ( moved <= allowed ) return;
		var name = CAnticheatReach.Name( driven );
		var facts = new CAnticheatFacts()
			.Text( "prop", name )
			.Add( "moved (units)", Math.Round( moved ) )
			.Add( "in (s)", Math.Round( time, 2 ) )
			.Add( "allowed (units)", Math.Round( allowed ) )
			.Add( "drive speed with sprint (units/s)", Math.Round( top ) );
		if ( FlagWith( player, $"flew {name} {Math.Round( moved )} units in {Math.Round( time, 1 )} s while driving it, the server's drive speed allows {Math.Round( allowed )}", facts.Json() ) )
			StopDrive( player, driven, prop );
	}

	// Matches Sandbox's _driveCenter: rotating an offset-origin or scaled prop pivots around this point with zero translation
	static Vector3 DriveCenter( GameObject driven )
	{
		var renderer = driven.Components.Get<ModelRenderer>( FindMode.EverythingInSelfAndDescendants );
		if ( renderer is null || renderer.Model is null ) return driven.WorldPosition;
		return renderer.WorldTransform.PointToWorld( renderer.Model.Bounds.Center );
	}

	void StopDrive( Connection driver, GameObject driven, DrivenProp prop )
	{
		var hadNoclip = _hadNoclip.ContainsKey( driver.Id ) && _hadNoclip[driver.Id];
		var stopper = Stopper();
		if ( stopper is not null )
		{
			stopper.Request( prop, driver, hadNoclip );
			return;
		}
		if ( !prop.HasPhysics && !hadNoclip ) driven.Tags.Remove( "noclip" );
		prop.Destroy();
		if ( driven.Network.Active ) driven.Network.Refresh();
	}

	CAnticheatDriveHook Stopper()
	{
		if ( _stopper is not null && _stopper.IsValid() ) return _stopper;
		var home = Home();
		if ( home is null ) return null;
		_stopper = home.Components.Get<CAnticheatDriveHook>();
		if ( _stopper is null )
		{
			_stopper = home.Components.Create<CAnticheatDriveHook>();
			_stopper.Flags = _stopper.Flags | ComponentFlags.NotNetworked | ComponentFlags.NotSaved;
			_stopper.Enabled = false;
		}

		return _stopper;
	}

	public override void Forget( Connection player )
	{
		_driven.Remove( player.Id );
		_from.Remove( player.Id );
		_fromAt.Remove( player.Id );
		_hadNoclip.Remove( player.Id );
	}

	public override void OnStop()
	{
		if ( _stopper is not null && _stopper.IsValid() )
		{
			_stopper.Restore();
			_stopper.Destroy();
		}

		_stopper = null;
	}
}
