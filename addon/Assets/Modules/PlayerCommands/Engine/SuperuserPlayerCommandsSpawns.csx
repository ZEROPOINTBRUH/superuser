/// <summary>
/// What each player spawned on the host (spawn menu, duplicator, spawners and tools that make objects), newest last,
/// so an admin can take back someone's latest spawns, also after they left. Bounded per player and in players.
/// </summary>
public sealed class SuperuserPlayerCommandsSpawns
{
	public const int MaximumPlayers = 256;
	public const int MaximumGroups = 128;
	public const int MaximumObjectsPerGroup = 512;

	List<string> _owners = new List<string>();
	List<List<List<GameObject>>> _groups = new List<List<List<GameObject>>>();

	/// <summary>One spawn by a player: the objects it made.</summary>
	public void Add( string steamId, List<GameObject> objects )
	{
		if ( objects is null || objects.Count == 0 ) return;
		var index = _owners.IndexOf( steamId );
		if ( index < 0 )
		{
			if ( _owners.Count >= MaximumPlayers )
			{
				_owners.RemoveAt( 0 );
				_groups.RemoveAt( 0 );
			}

			_owners.Add( steamId );
			_groups.Add( new List<List<GameObject>>() );
			index = _owners.Count - 1;
		}

		var groups = _groups[index];
		if ( groups.Count >= MaximumGroups ) groups.RemoveAt( 0 );
		groups.Add( objects.Take( MaximumObjectsPerGroup ).ToList() );
	}

	/// <summary>Removes the player's newest <c>count</c> spawns that still exist; the number of objects removed.</summary>
	public int Undo( string steamId, int count )
	{
		var index = _owners.IndexOf( steamId );
		if ( index < 0 ) return 0;
		var groups = _groups[index];
		var undone = 0;
		var removed = 0;
		while ( groups.Count > 0 && undone < count )
		{
			var group = groups[groups.Count - 1];
			groups.RemoveAt( groups.Count - 1 );
			var any = false;
			foreach ( var item in group )
			{
				if ( !item.IsValid() ) continue;
				item.Destroy();
				removed++;
				any = true;
			}

			if ( any ) undone++;
		}

		return removed;
	}
}
