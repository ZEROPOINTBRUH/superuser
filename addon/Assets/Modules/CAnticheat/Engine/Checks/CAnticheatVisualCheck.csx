/// <summary>
/// Visual tampering: objects a player's own machine created on the network (only for players the game lets create
/// objects, <see cref="Connection.CanSpawnObjects"/>), looked over a few at a time for components that change what
/// everyone sees (an outline through walls, a light, sky, fog, post-processing, a camera). Blocking removes them; the
/// flag names the player. The engine reports the owner as the creator of what the host spawns for a player (VM,
/// 2026-12-06: Sandbox's player body has the joiner's CreatorId), so a player the game doesn't let create objects
/// has nothing judged here: their body and everything else the server gives them are the server's.
/// </summary>
public sealed class CAnticheatVisualCheck : CAnticheatCheck
{
	const int MostRoots = 4096;
	const int MostLooked = 512;
	const int RootsPerTick = 4;
	const int MostScanned = 8192;
	const double ScanSeconds = 2;

	List<GameObject> _roots = new List<GameObject>();
	List<Connection> _owners = new List<Connection>();
	HashSet<Guid> _known = new HashSet<Guid>();
	List<Component> _found = new List<Component>();
	HashSet<string> _kinds = new HashSet<string>();
	int _cursor;
	double _scannedAt = -100;

	public override string Id() => "visual";
	public override string Title() => "Visual tampering";
	public override string Description() => "Objects a player's own machine put on the network carrying outlines through walls, lights, sky, fog, post-processing or cameras, in games that let players create objects. Things the game, installed addons and modules add are never touched where players can't create objects.";
	public override string DefaultAction() => "block";

	public override void Define()
	{
		Setting( "kinds", "list", "Kinds looked for", "Kinds of components a player's own objects may not carry: outline, lights, sky, fog, postprocess, cameras.", 0, 0, "", CAnticheatVisuals.Kinds, "", false );
	}

	public override void OnTick( int budget )
	{
		var now = RealTime.Now;
		if ( now - _scannedAt >= ScanSeconds )
		{
			_scannedAt = now;
			Created();
		}

		if ( _roots.Count == 0 ) return;
		Kinds();
		for ( int n = 0; n < RootsPerTick && _roots.Count > 0; n++ )
		{
			_cursor = (_cursor + 1) % _roots.Count;
			var root = _roots[_cursor];
			if ( root is null || !root.IsValid() || root.IsDestroyed )
			{
				Drop( _cursor );
				continue;
			}

			Look( root, _owners[_cursor] );
		}
	}

	// Networked objects a client may have created: the engine names the owner as creator of what the host spawns for
	// them too, so only players the game lets create objects are judged, and never a body (a PlayerController root)
	void Created()
	{
		var scene = Game.ActiveScene;
		if ( scene is null ) return;
		var scanned = 0;
		foreach ( var root in scene.Children )
		{
			if ( ++scanned > MostScanned || _roots.Count >= MostRoots ) return;
			if ( root is null || !root.Network.Active || _known.Contains( root.Id ) ) continue;
			var creator = Connection.Find( root.Network.CreatorId );
			if ( creator is null || creator.IsHost || !creator.CanSpawnObjects ) continue;
			if ( root.Components.Get<PlayerController>( FindMode.EverythingInSelf ) is not null ) continue;
			_known.Add( root.Id );
			_roots.Add( root );
			_owners.Add( creator );
		}
	}

	void Look( GameObject root, Connection owner )
	{
		if ( owner is null || !owner.CanSpawnObjects || !Watching( owner ) ) return;
		CAnticheatVisuals.Find( root, _kinds, false, MostLooked, _found );
		for ( int i = _found.Count - 1; i >= 0; i-- )
			if ( ComponentAllowed( _found[i] ) ) _found.RemoveAt( i );
		if ( _found.Count == 0 ) return;
		var kinds = CAnticheatVisuals.Names( _found );
		var facts = new CAnticheatFacts().Text( "object", root.Name ).Text( "made by", "the player's machine" ).Text( "kinds", kinds ).Add( "components", _found.Count ).Text( "first on", _found[0].GameObject.Name );
		if ( !FlagWith( owner, $"made {root.Name} carrying {kinds} ({_found.Count} components)", facts.Json() ) ) return;
		for ( int i = 0; i < _found.Count; i++ )
			if ( _found[i].IsValid() ) _found[i].Destroy();
	}

	void Drop( int index )
	{
		var root = _roots[index];
		if ( root is not null ) _known.Remove( root.Id );
		_roots.RemoveAt( index );
		_owners.RemoveAt( index );
		if ( _cursor >= _roots.Count ) _cursor = 0;
	}

	void Kinds()
	{
		_kinds.Clear();
		var parts = Text( "kinds" ).Split( ',' );
		for ( int i = 0; i < parts.Length && i < 16; i++ )
		{
			var kind = parts[i].Trim().ToLowerInvariant();
			if ( kind != "" ) _kinds.Add( kind );
		}
	}

	public override void OnStop()
	{
		_roots.Clear();
		_owners.Clear();
		_known.Clear();
		_cursor = 0;
	}

	public override void OnLeave( Connection player )
	{
		for ( int i = _owners.Count - 1; i >= 0; i-- )
		{
			if ( _owners[i] is null || _owners[i].Id.ToString() != player.Id.ToString() ) continue;
			var root = _roots[i];
			if ( root is not null ) _known.Remove( root.Id );
			_roots.RemoveAt( i );
			_owners.RemoveAt( i );
		}

		_cursor = 0;
	}
}
