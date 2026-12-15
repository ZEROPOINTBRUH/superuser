/// <summary>
/// Player grabs are decided on the players' own machines, which can't ask the host in time. So the host asks the
/// modules, a few pairs a frame, whether each online player may physgun each other player, and publishes the refusals
/// (<see cref="SuperuserHost.NoGrab"/>) for every machine's grab hook.
/// </summary>
public sealed class SuperuserSandboxGrabs
{
	public const int MaximumPlayers = 128;
	const float SweepSeconds = 1f;
	const int PairsPerFrame = 256;

	List<Connection> _grabbers;
	List<GameObject> _targets = new List<GameObject>();
	List<string> _targetIds = new List<string>();
	HashSet<string> _refused = new HashSet<string>();
	int _pair;
	float _sweptAt = -100f;

	/// <summary>One frame of the sweep, on the host.</summary>
	public void Sweep( SuperuserHostState state, SuperuserHost host )
	{
		if ( _grabbers is null )
		{
			if ( RealTime.Now - _sweptAt < SweepSeconds ) return;
			_sweptAt = RealTime.Now;
			if ( !state.Modules.AnyRunning() )
			{
				if ( host.NoGrab != "" ) host.NoGrab = "";
				return;
			}

			Begin( state, host.Scene );
		}

		var total = _grabbers.Count * _targets.Count;
		var asked = 0;
		while ( asked < PairsPerFrame && _pair < total )
		{
			var grabber = _grabbers[_pair / _targets.Count];
			var target = _pair % _targets.Count;
			_pair++;
			asked++;
			var grabberId = SuperuserHostState.PlayerId( grabber );
			if ( grabberId == _targetIds[target] || !_targets[target].IsValid() ) continue;
			if ( state.Modules.Grabbing( state, host.Adapter, grabber, _targets[target], false ) ) _refused.Add( grabberId + ">" + _targetIds[target] );
		}

		if ( _pair < total ) return;
		var keys = _refused.ToList();
		keys.Sort( ( a, b ) => string.CompareOrdinal( a, b ) );
		var text = string.Join( ",", keys );
		if ( host.NoGrab != text ) host.NoGrab = text;
		_grabbers = null;
	}

	void Begin( SuperuserHostState state, Scene scene )
	{
		_grabbers = state.Players();
		_targets = new List<GameObject>();
		_targetIds = new List<string>();
		foreach ( var player in scene.GetAllComponents<Player>() )
		{
			var id = SuperuserHostState.PlayerId( player.Network.Owner );
			if ( id is null || _targets.Count >= MaximumPlayers ) continue;
			_targets.Add( player.GameObject.Root );
			_targetIds.Add( id );
		}

		_pair = 0;
		_refused = new HashSet<string>();
	}

	/// <summary>On a player's machine: whether the host's modules refuse this grabber this player.</summary>
	public static bool Refused( string noGrab, Connection grabber, GameObject target )
	{
		if ( string.IsNullOrEmpty( noGrab ) || target is null ) return false;
		var grabberId = SuperuserHostState.PlayerId( grabber );
		var targetId = SuperuserHostState.PlayerId( target.Root.Network.Owner );
		return grabberId is not null && targetId is not null && ("," + noGrab + ",").Contains( "," + grabberId + ">" + targetId + "," );
	}
}
