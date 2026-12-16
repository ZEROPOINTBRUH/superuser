/// <summary>
/// Hooks objects on this machine: on the host every owned object's root is owned in the state, which gives it its
/// networked hook (the spawn event owns most at once; this catches the rest, such as tool-made lights); other machines
/// put a local <see cref="SuperuserPropProtectionHook"/> on owned roots the host's hasn't reached yet. The host also
/// hooks every other prop, for prop kills. The scene is listed now and then and worked through a slice a frame.
/// </summary>
public sealed class SuperuserPropProtectionHooks
{
	const float OwnedSeconds = 2f;
	const float PropSeconds = 10f;
	const int PerFrame = 64;

	List<GameObject> _roots = new List<GameObject>();
	List<Ownable> _owned = new List<Ownable>();
	float _ownedAt = -100f;
	float _propsAt = -100f;

	public void Step( Scene scene, SuperuserPropProtectionState state, bool active )
	{
		var running = state is not null && state.Running;
		if ( _owned.Count == 0 && _roots.Count == 0 )
		{
			if ( !active ) return;
			if ( RealTime.Now - _ownedAt >= OwnedSeconds ) ListOwned( scene, state, running );
			else if ( running && RealTime.Now - _propsAt >= PropSeconds ) ListProps( scene );
			return;
		}

		var count = Math.Min( PerFrame, _owned.Count );
		for ( var i = _owned.Count - count; i < _owned.Count; i++ )
		{
			var ownable = _owned[i];
			if ( !ownable.IsValid() ) continue;
			var root = ownable.GameObject;
			if ( root.IsDestroyed || SuperuserPropProtectionProps.IsWeapon( root ) ) continue;
			var owner = ownable.Owner;
			if ( running && owner is not null && state.Own( root, owner ) is not null ) continue;
			SuperuserPropProtectionHook.Attach( root );
		}

		_owned.RemoveRange( _owned.Count - count, count );
		count = Math.Min( PerFrame, _roots.Count );
		for ( var i = _roots.Count - count; i < _roots.Count; i++ ) SuperuserPropProtectionHook.Attach( _roots[i] );
		_roots.RemoveRange( _roots.Count - count, count );
	}

	// The host skips roots it already owns (hooked when they were owned); other machines hook every owned root
	void ListOwned( Scene scene, SuperuserPropProtectionState state, bool running )
	{
		_ownedAt = RealTime.Now;
		if ( running ) state.Props.Prune();
		foreach ( var ownable in scene.GetAllComponents<Ownable>() )
		{
			if ( _owned.Count >= SuperuserPropProtectionProps.MaximumProps ) return;
			var root = ownable.GameObject;
			if ( root.IsDestroyed || root.Root.Id != root.Id ) continue;
			var record = running ? state.Props.Get( root ) : null;
			if ( record is null || !record.IsOwned ) _owned.Add( ownable );
		}
	}

	void ListProps( Scene scene )
	{
		_propsAt = RealTime.Now;
		foreach ( var prop in scene.GetAllComponents<Prop>() )
		{
			if ( _roots.Count >= SuperuserPropProtectionProps.MaximumProps ) return;
			_roots.Add( prop.GameObject );
		}
	}
}
