/// <summary>
/// Reads the ban-evasion identities across frames (see <see cref="SuperuserStepReader"/>): from the shards of a
/// <see cref="SuperuserShardedFile"/> (one shard file opened a frame, each account remembered with its text so the next
/// save writes only what changed), or from a single schema 1 file's data.
/// </summary>
public sealed class SuperuserEvasionIdentitiesReader : SuperuserStepReader
{
	// An account checks up to about 60 values and normalizes up to 8 names: eight units
	const int UnitsPerAccount = 8;

	SuperuserShardedFile _file;
	JsonArray _accounts;

	/// <summary>The identities; complete once <see cref="SuperuserStepReader.IsDone"/> with no error.</summary>
	public SuperuserEvasionIdentities Identities { get; private set; }

	/// <summary>The identities in <c>file</c>: its shards, or the single file it loaded.</summary>
	public SuperuserEvasionIdentitiesReader( SuperuserShardedFile file )
	{
		try
		{
			if ( file.IsSingleFile )
			{
				Single( file.Data );
				return;
			}

			_file = file;
			SuperuserJson.Fields( file.Data, "salt," + SuperuserEvasionIdentitiesFormat.Lists, "evasion identities" );
			Identities = new SuperuserEvasionIdentities( SuperuserEvasionIdentitiesFormat.Salt( file.Data ) );
			if ( file.Total > SuperuserEvasionIdentities.MaximumAccounts ) throw new Exception( $"evasion identities: more than {SuperuserEvasionIdentities.MaximumAccounts} accounts." );
			Begin( file.Total );
		}
		catch ( Exception e )
		{
			Fail( e.Message );
		}
	}

	/// <summary>A single schema 1 file's data.</summary>
	public SuperuserEvasionIdentitiesReader( JsonObject data )
	{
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
		SuperuserJson.Fields( data, "salt,accounts", "evasion identities" );
		Identities = new SuperuserEvasionIdentities( SuperuserEvasionIdentitiesFormat.Salt( data ) );
		_accounts = SuperuserJson.Array( data, "accounts", SuperuserEvasionIdentities.MaximumAccounts, "evasion identities" );
		Begin( _accounts.Count );
	}

	protected override int ReadItem( int index )
	{
		if ( _file is null )
		{
			var at = $"evasion identity {index + 1}";
			Add( SuperuserEvasionIdentitiesFormat.ReadIdentity( SuperuserJson.Item( _accounts, index, at ), at ), at );
			return UnitsPerAccount;
		}

		var json = _file.NextItem();
		if ( json is null ) throw new Exception( "evasion identities: the shards hold fewer accounts than the manifest says." );
		var opened = _file.OpenedShard ? UnitsPerStep : 0;
		var list = _file.List( 0 );
		var where = $"evasion identities {list.Name}-{_file.CurrentShard.Id} item {index + 1}";
		var identity = SuperuserEvasionIdentitiesFormat.ReadIdentity( json, where );
		if ( list.Loaded( _file.CurrentShard, identity.SteamId, identity, identity.Changes, json.ToJsonString() ) ) Add( identity, where );
		else _file.LeftOut( identity.SteamId );
		return opened + UnitsPerAccount;
	}

	void Add( SuperuserEvasionIdentity identity, string where )
	{
		var problem = Identities.Restore( identity );
		if ( problem is not null ) throw new Exception( $"{where}: {problem}" );
	}
}
