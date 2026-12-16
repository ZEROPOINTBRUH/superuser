/// <summary>Counts only player placements. Poll a bounded slice for undo, cleanup, ownership changes and moved props.</summary>
public sealed class SuperuserGameplayPlaced
{
	const int Slice = 64;
	const int Maximum = 32768;
	Dictionary<Guid, SuperuserGameplayBudget> _budgets = new Dictionary<Guid, SuperuserGameplayBudget>();
	HashSet<Guid> _known = new HashSet<Guid>();
	List<SuperuserGameplayPlacement> _live = new List<SuperuserGameplayPlacement>();
	List<SuperuserGameplayPlacement> _batch = new List<SuperuserGameplayPlacement>();
	List<GameObject> _stack = new List<GameObject>();
	HashSet<Guid> _seen = new HashSet<Guid>();
	HashSet<Guid> _roots = new HashSet<Guid>();
	Dictionary<Guid, float> _scales = new Dictionary<Guid, float>();
	int _cursor;
	float _next;
	public int[] Pending { get; private set; } = new int[SuperuserGameplayBudget.Kinds];

	public SuperuserGameplayBudget Budget( Connection player )
	{
		if ( !_budgets.ContainsKey( player.Id ) ) _budgets[player.Id] = new SuperuserGameplayBudget();
		return _budgets[player.Id];
	}

	public void Restore( Scene scene )
	{
		_live.Clear();
		_known.Clear();
		_budgets.Clear();
		_cursor = 0;
		foreach ( var owned in scene.GetAllComponents<Ownable>() )
		{
			if ( _live.Count >= Maximum ) break;
			var go = owned.GameObject;
			var player = owned.Owner;
			if ( player is null || go.IsDestroyed || _known.Contains( go.Id ) ) continue;
			var kind = SuperuserGameplayPlacement.KindOf( go, go.IsNetworkRoot );
			if ( kind >= 0 ) Add( new SuperuserGameplayPlacement( go, kind ), player );
		}
	}

	public string Prepare( List<GameObject> roots, int max, SuperuserGameplayZones zones )
	{
		_stack.Clear();
		_seen.Clear();
		_batch.Clear();
		for ( int i = 0; i < Pending.Length; i++ ) Pending[i] = 0;
		if ( roots.Count > max ) return "Too many objects in one placement.";
		_roots.Clear();
		foreach ( var root in roots )
		{
			if ( !root.IsValid() ) continue;
			_roots.Add( root.Id );
			_stack.Add( root );
		}
		while ( _stack.Count > 0 )
		{
			var go = _stack[_stack.Count - 1];
			_stack.RemoveAt( _stack.Count - 1 );
			if ( go is null || !go.IsValid() || go.IsDestroyed || !_seen.Add( go.Id ) ) continue;
			if ( _seen.Count > max ) return "Too many objects in one placement.";
			if ( _known.Contains( go.Id ) ) continue;
			var kind = SuperuserGameplayPlacement.KindOf( go, _roots.Contains( go.Id ) );
			if ( kind >= 0 )
			{
				if ( _live.Count + _batch.Count >= Maximum ) return "The server placement limit has been reached.";
				var entry = new SuperuserGameplayPlacement( go, kind );
				if ( entry.IsProp && zones.Overlaps( go ) ) return "This area is prop-free.";
				_batch.Add( entry );
				Pending[kind]++;
			}
			if ( go.Children.Count + _stack.Count > max ) return "Too many objects in one placement.";
			foreach ( var child in go.Children ) _stack.Add( child );
		}
		return null;
	}

	public void Accept( Connection player )
	{
		var scale = SuperuserGameplayLimits.Scale( player, false );
		foreach ( var entry in _batch )
		{
			SuperuserGameplayLimits.ClampScale( entry.Object, scale );
			entry.LastOutside = entry.Object.WorldPosition;
			entry.HasOutside = true;
			Add( entry, player );
		}
		_batch.Clear();
	}

	void Add( SuperuserGameplayPlacement entry, Connection player )
	{
		entry.Owner = player;
		_known.Add( entry.Key );
		_live.Add( entry );
		Budget( player ).Track( entry.Kind, 1 );
	}

	public void Left( Connection player )
	{
		if ( player is not null ) _budgets.Remove( player.Id );
	}

	public void Tick( SuperuserGameplayZones zones )
	{
		if ( _live.Count == 0 || RealTime.Now < _next ) return;
		_scales.Clear();
		var steps = Math.Min( Slice, _live.Count );
		for ( int i = 0; i < steps && _live.Count > 0; i++ )
		{
			if ( _cursor >= _live.Count ) _cursor = 0;
			var entry = _live[_cursor];
			var go = entry.Object;
			if ( !go.IsValid() || go.IsDestroyed )
			{
				if ( _budgets.ContainsKey( entry.Owner.Id ) ) _budgets[entry.Owner.Id].Track( entry.Kind, -1 );
				_known.Remove( entry.Key );
				_live[_cursor] = _live[_live.Count - 1];
				_live.RemoveAt( _live.Count - 1 );
				continue;
			}
			_cursor++;
			var ownable = go.Components.Get<Ownable>();
			var owner = ownable is null ? null : ownable.Owner;
			if ( owner is not null && owner != entry.Owner )
			{
				if ( _budgets.ContainsKey( entry.Owner.Id ) ) _budgets[entry.Owner.Id].Track( entry.Kind, -1 );
				entry.Owner = owner;
				Budget( owner ).Track( entry.Kind, 1 );
			}
			if ( _budgets.ContainsKey( entry.Owner.Id ) )
			{
				if ( !_scales.ContainsKey( entry.Owner.Id ) ) _scales[entry.Owner.Id] = SuperuserGameplayLimits.Scale( entry.Owner, false );
				SuperuserGameplayLimits.ClampScale( go, _scales[entry.Owner.Id] );
			}
			if ( entry.IsProp ) zones.Guard( entry );
		}
		if ( _cursor >= _live.Count ) _next = RealTime.Now + 0.1f;
	}
}
