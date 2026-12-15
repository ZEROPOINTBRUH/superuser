/// <summary>
/// Ends a player's prop drive cleanly through Sandbox's own <see cref="DrivenProp"/> update path (clearing
/// <see cref="Player.Driving"/> and restoring any pre-existing noclip tag) without disturbing other drivers. Lives on
/// CAnticheat's host-only object and stays disabled except for the frame or two a stop is in flight.
/// </summary>
public sealed class CAnticheatDriveHook : Component
{
	const int MostPending = 64;
	const int MostPaused = 64;
	const int WaitFrames = 3;

	List<DrivenProp> _props = new List<DrivenProp>();
	List<bool> _hadNoclip = new List<bool>();
	List<int> _frames = new List<int>();
	List<DrivenProp> _paused = new List<DrivenProp>();
	bool _toggled;

	/// <summary>Stops <paramref name="prop"/> cleanly so Sandbox releases <see cref="Player.Driving"/> and restores noclip state.</summary>
	public void Request( DrivenProp prop, Connection driver, bool hadNoclip )
	{
		if ( prop is null || !prop.IsValid() ) return;
		if ( !Player.AllowDrive || (driver is not null && Permissions.Has( driver, Player.DriveProps )) )
		{
			ForceEnd( prop, hadNoclip );
			return;
		}

		for ( int i = 0; i < _props.Count; i++ )
			if ( _props[i] == prop ) return;
		if ( _props.Count >= MostPending )
		{
			ForceEnd( prop, hadNoclip );
			return;
		}

		if ( _paused.Remove( prop ) ) prop.Enabled = true;
		_props.Add( prop );
		_hadNoclip.Add( hadNoclip );
		_frames.Add( 0 );
		PauseOthers();
		if ( !_toggled )
		{
			Player.AllowDrive = false;
			_toggled = true;
		}

		Enabled = true;
	}

	void PauseOthers()
	{
		var seen = 0;
		foreach ( var other in Scene.GetAllComponents<DrivenProp>() )
		{
			if ( ++seen > MostPaused ) break;
			if ( !other.Enabled || _props.Contains( other ) || _paused.Contains( other ) ) continue;
			other.Enabled = false;
			_paused.Add( other );
		}
	}

	protected override void OnUpdate()
	{
		if ( _props.Count == 0 )
		{
			Restore();
			Enabled = false;
			return;
		}

		for ( int i = _props.Count - 1; i >= 0; i-- )
		{
			var prop = _props[i];
			if ( prop is null || !prop.IsValid() )
			{
				Remove( i );
				continue;
			}

			_frames[i]++;
			if ( _frames[i] < WaitFrames ) continue;
			ForceEnd( prop, _hadNoclip[i] );
			Remove( i );
		}

		if ( _props.Count == 0 )
		{
			Restore();
			Enabled = false;
		}
	}

	void Remove( int i )
	{
		_props.RemoveAt( i );
		_hadNoclip.RemoveAt( i );
		_frames.RemoveAt( i );
	}

	/// <summary>Restores <see cref="Player.AllowDrive"/> and any paused honest drives.</summary>
	public void Restore()
	{
		if ( _toggled )
		{
			Player.AllowDrive = true;
			_toggled = false;
		}

		for ( int i = 0; i < _paused.Count; i++ )
			if ( _paused[i] is not null && _paused[i].IsValid() ) _paused[i].Enabled = true;
		_paused.Clear();
	}

	protected override void OnDestroy()
	{
		Restore();
		_props.Clear();
		_hadNoclip.Clear();
		_frames.Clear();
	}

	static void ForceEnd( DrivenProp prop, bool hadNoclip )
	{
		if ( prop is null || !prop.IsValid() ) return;
		var driven = prop.GameObject;
		if ( !prop.HasPhysics && !hadNoclip && driven is not null && driven.IsValid() ) driven.Tags.Remove( "noclip" );
		prop.Destroy();
		if ( driven is not null && driven.IsValid() && driven.Network.Active ) driven.Network.Refresh();
	}
}
