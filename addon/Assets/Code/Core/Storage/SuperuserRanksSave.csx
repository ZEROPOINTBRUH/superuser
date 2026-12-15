/// <summary>
/// One save of the ranks spread over several calls (one a frame): groups and stored players walked a batch a call
/// (only new and changed ones serialized), then each changed shard and the manifest (see
/// <see cref="SuperuserShardedFile"/>). It saves the ranks as they were when the save began, edits made in place since
/// included; anything changed meanwhile is saved by the next save.
/// </summary>
public sealed class SuperuserRanksSave
{
	public const int VisitsPerStep = 2500;

	/// <summary>Units of serializing per call: a player is one, a group one plus a unit per 16 permission keys.</summary>
	public const int UnitsPerStep = 200;

	SuperuserShardedFile _file;
	List<SuperuserGroup> _groups;
	List<SuperuserRankUser> _users;
	long _revision;
	List<string> _defaulted;
	int _visited;
	bool _walked;

	/// <summary>Starts a save of <c>ranks</c> into <c>file</c>. Throws when the file can't be saved.</summary>
	public SuperuserRanksSave( SuperuserRanks ranks, SuperuserShardedFile file )
	{
		if ( !file.CanWrite ) throw new Exception( file.Error ?? "The ranks can't be saved." );
		_file = file;
		_groups = ranks.Groups();
		_users = ranks.Users();
		_revision = ranks.Revision;
		_defaulted = ranks.Defaulted();
		file.BeginWalk();
	}

	/// <summary>True once the manifest is written and read back.</summary>
	public bool IsDone => _file.IsSaved && _walked;

	/// <summary>Does the next part. Null when it went well (see <see cref="IsDone"/>), else why it failed: start a new save.</summary>
	public string Step( SuperuserStore store )
	{
		try
		{
			if ( !_walked ) return Walk();
			var failed = _file.SaveStep( store, SuperuserRanksFormat.Head( _revision, _defaulted ) );
			return failed is null ? null : "Couldn't save the ranks: " + failed;
		}
		catch ( Exception e )
		{
			return e.Message;
		}
	}

	string Walk()
	{
		var units = 0;
		var total = _groups.Count + _users.Count;
		var end = Math.Min( total, _visited + VisitsPerStep );
		for ( ; _visited < end && units < UnitsPerStep; _visited++ )
		{
			if ( _visited < _groups.Count )
			{
				var group = _groups[_visited];
				if ( !_file.List( 0 ).Visit( group.Id, group, group.Changes ) ) continue;
				_file.List( 0 ).Keep( SuperuserRanksFormat.GroupText( group ) );
				units += 1 + group.Permissions.Count / 16;
				continue;
			}

			var user = _users[_visited - _groups.Count];
			if ( !_file.List( 1 ).Visit( user.SteamId, user, user.Changes ) ) continue;
			_file.List( 1 ).Keep( SuperuserRanksFormat.UserText( user ) );
			units += 1 + user.Permissions.Count / 16;
		}

		if ( _visited < total ) return null;
		var problem = _file.EndWalk();
		if ( problem is not null ) return "Couldn't save the ranks: " + problem;
		_walked = true;
		return null;
	}
}
