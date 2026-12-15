/// <summary>
/// Spawn and dupe guard: what players bring into the world. Before a spawn: cloud packages off the allowed list, dupes
/// too big or too many in a minute. After it: objects scaled out of all proportion or at broken coordinates, and, in
/// dupes and cloud packages, components that change what everyone sees (outlines through walls, lights, sky, fog,
/// post-processing, cameras) as they arrive. Blocking stops the spawn, or removes what was flagged once it is in. Only
/// what the player brought is judged: what the game, installed addons or modules add to it later is never touched.
/// </summary>
public sealed class CAnticheatSpawnCheck : CAnticheatSandboxSpawnCheck
{
	const int MostLooked = 4096;
	const double DupeWindow = 60;

	const int MostGroups = 256;
	const int MostPending = 4096;
	const string CloudKinds = "outline,sky,fog,postprocess";

	CAnticheatRate _dupes = new CAnticheatRate();
	List<Component> _found = new List<Component>();
	List<Connection> _groups = new List<Connection>();
	List<CAnticheatFacts> _groupFacts = new List<CAnticheatFacts>();
	List<string> _groupSources = new List<string>();
	List<Component> _pending = new List<Component>();
	List<int> _pendingGroups = new List<int>();
	HashSet<string> _kinds = new HashSet<string>();

	public override string Id() => "spawn";
	public override string Title() => "Spawn and dupe guard";
	public override string Description() => "Spawns that break or blind the server: cloud packages off the allowed list, huge or rapid dupes, objects scaled out of all proportion, and dupes or packages carrying outlines, lights, sky, fog, post-processing or cameras.";
	public override string DefaultAction() => "block";

	public override void Define()
	{
		Setting( "kinds", "list", "Blocked in dupes", "Kinds of components a dupe may not bring: outline, lights, sky, fog, postprocess, cameras.", 0, 0, "", CAnticheatVisuals.Kinds, "", false );
		// Cloud lamps and signs carry lights on purpose: packages are held only to what sees through walls or blinds
		Setting( "kinds.cloud", "list", "Blocked in cloud packages", "Kinds of components a cloud package may not bring: outline, lights, sky, fog, postprocess, cameras.", 0, 0, "", CloudKinds, "", false );
		Setting( "packages", "list", "Allowed cloud packages", "Cloud packages players may spawn (org.name, or org.* for a whole organisation); empty allows every package.", 0, 0, "", "", "", false );
		Setting( "dupe.size", "integer", "Largest dupe (KB)", "A dupe whose saved form is bigger than this is refused.", 16, 8192, "2048", "1024", "512", false );
		Setting( "dupes", "integer", "Dupes per minute", "Dupes one player may spawn in a minute.", 1, 120, "20", "10", "5", false );
		Setting( "dupe.span", "integer", "Widest dupe (units)", "A dupe wider, longer or taller than this is refused.", 256, 65536, "16384", "8192", "4096", true );
		Setting( "scale", "number", "Largest scale", "An object scaled beyond this (or below its inverse) is removed.", 2, 1000, "100", "50", "20", false );
	}

	public override void Spawning( Global.ISpawnEvents.SpawnData e )
	{
		var player = e.Player;
		if ( player is null || e.Spawner is null || !Watching( player ) ) return;
		var reason = Package( e.Spawner ) ?? Dupe( player, e.Spawner );
		if ( reason is null ) return;
		if ( FlagWith( player, reason, new CAnticheatFacts().Text( "spawning", e.Spawner.DisplayName ?? "" ).Text( "source", Source( e.Spawner ) ).Json() ) ) e.Cancelled = true;
	}

	string Package( ISpawner spawner )
	{
		var ident = spawner.FullIdent;
		if ( string.IsNullOrEmpty( ident ) ) return null;
		var list = Text( "packages" );
		if ( list.Trim() == "" ) return null;
		var parts = list.Split( ',' );
		for ( int i = 0; i < parts.Length && i < 64; i++ )
		{
			var allowed = parts[i].Trim().ToLowerInvariant();
			if ( allowed == "" ) continue;
			var lower = ident.ToLowerInvariant();
			if ( lower == allowed || (allowed.EndsWith( ".*" ) && lower.StartsWith( allowed.Substring( 0, allowed.Length - 1 ) )) ) return null;
		}

		return $"spawned the cloud package {ident}, which isn't on the allowed list";
	}

	string Dupe( Connection player, ISpawner spawner )
	{
		var dupe = spawner as DuplicatorSpawner;
		if ( dupe is null ) return null;
		var size = (dupe.Json ?? "").Length / 1024.0;
		if ( size > Number( "dupe.size" ) ) return $"spawned a dupe of {Math.Round( size )} KB (largest allowed {Number( "dupe.size" )} KB)";
		var span = dupe.Bounds.Size;
		var widest = Math.Max( span.x, Math.Max( span.y, span.z ) );
		if ( widest > Number( "dupe.span" ) ) return $"spawned a dupe {Math.Round( widest )} units across (widest allowed {Number( "dupe.span" )})";
		var count = _dupes.Hit( player.Id.ToString(), RealTime.Now, DupeWindow );
		if ( count > Number( "dupes" ) ) return $"{count} dupes in a minute (allowed {Number( "dupes" )})";
		return null;
	}

	public override void Spawned( Global.ISpawnEvents.PostSpawnData e )
	{
		var player = e.Player;
		if ( player is null || e.Spawner is null || !Watching( player ) ) return;
		var source = Source( e.Spawner );
		for ( int i = 0; i < e.Objects.Count && i < MostLooked; i++ )
		{
			var root = e.Objects[i];
			if ( root is null || !root.IsValid() ) continue;
			if ( Broken( player, root, e.Spawner ) ) continue;
			if ( source != "local" ) Visuals( player, root, e.Spawner, source );
		}
	}

	// Scale beyond the limit, or coordinates that aren't numbers, anywhere in the object: it goes
	bool Broken( Connection player, GameObject root, ISpawner spawner )
	{
		var most = Number( "scale" );
		var looked = 0;
		foreach ( var go in root.GetAllObjects( true ) )
		{
			if ( ++looked > MostLooked ) break;
			var scale = go.WorldScale;
			var position = go.WorldPosition;
			var finite = scale.IsFinite && position.IsFinite;
			var biggest = Math.Max( Math.Abs( scale.x ), Math.Max( Math.Abs( scale.y ), Math.Abs( scale.z ) ) );
			var smallest = Math.Min( Math.Abs( scale.x ), Math.Min( Math.Abs( scale.y ), Math.Abs( scale.z ) ) );
			if ( finite && biggest <= most && smallest >= 1.0 / most ) continue;
			var reason = finite ? $"spawned {go.Name} at scale {Math.Round( biggest, 2 )} (allowed 1/{most} to {most})" : $"spawned {go.Name} at broken coordinates";
			var facts = new CAnticheatFacts().Text( "object", go.Name ).Text( "scale", scale.ToString() ).Text( "position", position.ToString() ).Text( "spawning", spawner.DisplayName ?? "" );
			if ( FlagWith( player, reason, facts.Json() ) ) root.Destroy();
			return true;
		}

		return false;
	}

	// Outlines, lights, sky, fog, post-processing or cameras a dupe or package brought in, as it arrived: judged on the
	// next tick (allowed types are read there, never inside the engine's event), so what the server adds later is never
	// among them
	void Visuals( Connection player, GameObject root, ISpawner spawner, string source )
	{
		if ( _groups.Count >= MostGroups ) return;
		Kinds( source == "dupe" ? "kinds" : "kinds.cloud" );
		CAnticheatVisuals.Find( root, _kinds, source == "dupe", MostLooked, _found );
		if ( _found.Count == 0 ) return;
		var group = _groups.Count;
		_groups.Add( player );
		_groupFacts.Add( new CAnticheatFacts().Text( "spawning", spawner.DisplayName ?? "" ).Text( "source", source ) );
		_groupSources.Add( source );
		for ( int i = 0; i < _found.Count && _pending.Count < MostPending; i++ )
		{
			_pending.Add( _found[i] );
			_pendingGroups.Add( group );
		}
	}

	public override void Scan( int budget )
	{
		for ( int group = 0; group < _groups.Count; group++ ) Judge( group );
		_groups.Clear();
		_groupFacts.Clear();
		_groupSources.Clear();
		_pending.Clear();
		_pendingGroups.Clear();
	}

	void Judge( int group )
	{
		_found.Clear();
		for ( int i = 0; i < _pending.Count; i++ )
		{
			var component = _pending[i];
			if ( _pendingGroups[i] != group || component is null || !component.IsValid() || ComponentAllowed( component ) ) continue;
			_found.Add( component );
		}

		var player = _groups[group];
		if ( _found.Count == 0 || player is null || !Watching( player ) ) return;
		var kinds = CAnticheatVisuals.Names( _found );
		var source = _groupSources[group];
		var facts = _groupFacts[group].Text( "kinds", kinds ).Add( "components", _found.Count ).Text( "first on", _found[0].GameObject.Name );
		if ( !FlagWith( player, $"spawned a {source} carrying {kinds} ({_found.Count} components)", facts.Json() ) ) return;
		for ( int i = 0; i < _found.Count; i++ )
			if ( _found[i].IsValid() ) _found[i].Destroy();
	}

	void Kinds( string setting )
	{
		_kinds.Clear();
		var parts = Text( setting ).Split( ',' );
		for ( int i = 0; i < parts.Length && i < 16; i++ )
		{
			var kind = parts[i].Trim().ToLowerInvariant();
			if ( kind != "" ) _kinds.Add( kind );
		}
	}

	public override void OnLeave( Connection player )
	{
		_dupes.Forget( player.Id.ToString() );
	}
}
