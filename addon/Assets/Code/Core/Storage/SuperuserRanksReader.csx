/// <summary>
/// Reads the ranks across frames: groups first, then stored players, then validates the whole graph; from the shards of
/// a <see cref="SuperuserShardedFile"/> (one shard file opened a frame, each item remembered with its text so the next
/// save writes only what changed), or from a single file of schema 1 or 2.
/// </summary>
public sealed class SuperuserRanksReader : SuperuserStepReader
{
	// A permission key costs about half a unit to check
	const int KeysPerUnit = 2;

	SuperuserShardedFile _file;
	JsonArray _groups;
	JsonArray _users;

	/// <summary>The ranks; complete and validated once <see cref="SuperuserStepReader.IsDone"/> with no error.</summary>
	public SuperuserRanks Ranks { get; private set; }

	/// <summary>The ranks in <c>file</c>: its shards, or the single file it loaded.</summary>
	public SuperuserRanksReader( SuperuserShardedFile file )
	{
		Ranks = new SuperuserRanks( 0 );
		_file = file;
		try
		{
			if ( file.IsSingleFile ) Single( file.Data );
			else
			{
				SuperuserJson.Fields( file.Data, SuperuserRanksFormat.HeadFields( file.Data, SuperuserRanksFormat.Lists ), "ranks" );
				Ranks = new SuperuserRanks( SuperuserJson.Long( file.Data, "revision", "ranks" ) );
				SuperuserRanksFormat.ReadDefaulted( file.Data, Ranks );
				Begin( file.Total );
			}
		}
		catch ( Exception e )
		{
			Fail( e.Message );
		}
	}

	/// <summary>A single file's data (schema 1 or 2).</summary>
	public SuperuserRanksReader( JsonObject data )
	{
		Ranks = new SuperuserRanks( 0 );
		try
		{
			Single( data );
		}
		catch ( Exception e )
		{
			Fail( e.Message );
		}
	}

	void Single( JsonObject data )
	{
		// A schema 2 file may list the module permissions whose default grant was applied ("defaulted")
		SuperuserJson.Fields( data, SuperuserRanksFormat.HeadFields( data, "groups,users" ), "ranks" );
		Ranks = new SuperuserRanks( SuperuserJson.Long( data, "revision", "ranks" ) );
		SuperuserRanksFormat.ReadDefaulted( data, Ranks );
		_groups = SuperuserJson.Array( data, "groups", SuperuserRanks.MaximumGroups, "ranks" );
		_users = SuperuserJson.Array( data, "users", SuperuserRanks.MaximumUsers, "ranks" );
		_file = null;
		Begin( _groups.Count + _users.Count );
	}

	protected override int ReadItem( int index )
	{
		if ( _file is null ) return ReadSingle( index );
		var json = _file.NextItem();
		if ( json is null ) throw new Exception( "ranks: the shards hold fewer items than the manifest says." );
		var opened = _file.OpenedShard ? UnitsPerStep : 0;
		var list = _file.List( _file.CurrentList );
		var where = $"ranks {list.Name}-{_file.CurrentShard.Id} item {index + 1}";
		if ( _file.CurrentList == 0 )
		{
			var group = SuperuserRanksFormat.ReadGroup( json, where );
			if ( list.Loaded( _file.CurrentShard, group.Id, group, group.Changes, json.ToJsonString() ) ) Ranks.AddGroup( group );
			else _file.LeftOut( group.Id );
			return opened + 2 + group.Permissions.Count / KeysPerUnit;
		}

		var user = SuperuserRanksFormat.ReadUser( json, where );
		if ( list.Loaded( _file.CurrentShard, user.SteamId, user, user.Changes, json.ToJsonString() ) ) Ranks.AddUser( user );
		else _file.LeftOut( user.SteamId );
		return opened + 2 + user.Permissions.Count / KeysPerUnit;
	}

	int ReadSingle( int index )
	{
		if ( index < _groups.Count )
		{
			var where = $"ranks group {index + 1}";
			var group = SuperuserRanksFormat.ReadGroup( SuperuserJson.Item( _groups, index, where ), where );
			Ranks.AddGroup( group );
			return 1 + group.Permissions.Count / KeysPerUnit;
		}

		var userIndex = index - _groups.Count;
		var at = $"ranks player {userIndex + 1}";
		var user = SuperuserRanksFormat.ReadUser( SuperuserJson.Item( _users, userIndex, at ), at );
		Ranks.AddUser( user );
		return 1 + user.Permissions.Count / KeysPerUnit;
	}

	protected override void Finish()
	{
		var problem = Ranks.Validate();
		if ( problem is not null ) throw new Exception( "ranks: " + problem );
	}
}
