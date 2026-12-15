/// <summary>
/// One save of the ban-evasion identities spread over several calls (one a frame): the accounts walked a batch a call
/// (only new and changed ones serialized), then each changed shard and the manifest (see
/// <see cref="SuperuserShardedFile"/>). It saves the accounts as they were when the save began, changes made in place
/// since included; anything added or removed meanwhile is saved by the next save.
/// </summary>
public sealed class SuperuserEvasionIdentitiesSave
{
	public const int VisitsPerStep = 2500;

	/// <summary>Accounts serialized per call.</summary>
	public const int UnitsPerStep = 200;

	SuperuserShardedFile _file;
	List<SuperuserEvasionIdentity> _accounts;
	string _salt;
	int _visited;
	bool _walked;

	/// <summary>Starts a save of <c>identities</c> into <c>file</c>. Throws when the file can't be saved.</summary>
	public SuperuserEvasionIdentitiesSave( SuperuserEvasionIdentities identities, SuperuserShardedFile file )
	{
		if ( !file.CanWrite ) throw new Exception( file.Error ?? "The evasion identities can't be saved." );
		_file = file;
		_accounts = identities.All();
		_salt = identities.Salt;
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
			var failed = _file.SaveStep( store, SuperuserEvasionIdentitiesFormat.Head( _salt ) );
			return failed is null ? null : "Couldn't save the evasion identities: " + failed;
		}
		catch ( Exception e )
		{
			return e.Message;
		}
	}

	string Walk()
	{
		var units = 0;
		var list = _file.List( 0 );
		var end = Math.Min( _accounts.Count, _visited + VisitsPerStep );
		for ( ; _visited < end && units < UnitsPerStep; _visited++ )
		{
			var identity = _accounts[_visited];
			if ( !list.Visit( identity.SteamId, identity, identity.Changes ) ) continue;
			list.Keep( SuperuserEvasionIdentitiesFormat.IdentityText( identity ) );
			units++;
		}

		if ( _visited < _accounts.Count ) return null;
		var problem = _file.EndWalk();
		if ( problem is not null ) return "Couldn't save the evasion identities: " + problem;
		_walked = true;
		return null;
	}
}
