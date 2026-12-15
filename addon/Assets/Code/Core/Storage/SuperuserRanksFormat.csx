/// <summary>
/// The ranks data (kind "ranks", schema 5): a manifest {"revision":3,"defaulted":[…],"groups":…,"users":…} whose two lists are sharded
/// (<see cref="SuperuserShardedFile"/>). A group: {"id","immunity","parents":[],"allow":[],"deny":[]}; a stored player:
/// {"steamId","groups":[],"allow":[],"deny":[]}, plus "until" (UTC Unix seconds) and "restore" (groups) while their
/// groups are temporary (schema 5; older files have no temporary ranks). "defaulted" lists the module permissions whose default grant was applied
/// once (schema 2 files may have it too; schema 3 manifests and older files lack it). Schemas 1 and 2 were one file with both lists as arrays, read by
/// <see cref="SuperuserRanksReader"/> and saved sharded. Reading throws an Exception naming the bad field; the result
/// is validated.
/// </summary>
public static class SuperuserRanksFormat
{
	public const string Kind = "ranks";
	/// <summary>5: stored players may hold temporary groups ("until", "restore"); 4: the manifest's head lists the applied default grants ("defaulted"); 3's has only the revision.</summary>
	public const int Schema = 5;

	/// <summary>The first schema kept as a manifest and shards.</summary>
	public const int FirstSharded = 3;

	/// <summary>The sharded lists, in the order they load.</summary>
	public const string Lists = "groups,users";

	/// <summary>The whole ranks in one file as schemas 1 and 2 had it (to make old files in tests).</summary>
	public static JsonObject WriteSingle( SuperuserRanks ranks )
	{
		var groupArray = new JsonArray();
		foreach ( var group in ranks.Groups() ) groupArray.Add( SuperuserJson.Parse( GroupText( group ) ) );
		var userArray = new JsonArray();
		foreach ( var user in ranks.Users() ) userArray.Add( SuperuserJson.Parse( UserText( user ) ) );
		var data = new JsonObject();
		data["revision"] = JsonValue.Create( ranks.Revision );
		data["groups"] = groupArray;
		data["users"] = userArray;
		if ( ranks.DefaultedCount > 0 ) data["defaulted"] = SuperuserJson.TextArray( ranks.Defaulted() );
		return data;
	}

	/// <summary>The manifest's own fields: {"revision","defaulted"} (the lists are added by the sharded file).</summary>
	public static JsonObject Head( long revision, List<string> defaulted )
	{
		var data = new JsonObject();
		data["revision"] = JsonValue.Create( revision );
		data["defaulted"] = SuperuserJson.TextArray( defaulted );
		return data;
	}

	/// <summary>The fields a manifest or single file has besides its lists, as listed in it (with "defaulted" or without).</summary>
	public static string HeadFields( JsonObject data, string lists ) => data.ContainsKey( "defaulted" ) ? "revision,defaulted," + lists : "revision," + lists;

	/// <summary>Remembers the default grants the data lists (none when it has no "defaulted").</summary>
	public static void ReadDefaulted( JsonObject data, SuperuserRanks ranks )
	{
		if ( !data.ContainsKey( "defaulted" ) ) return;
		foreach ( var key in SuperuserJson.Texts( data, "defaulted", SuperuserRanks.MaximumDefaulted, SuperuserKey.MaximumLength, "ranks" ) ) ranks.MarkDefaulted( key );
	}

	/// <summary>One group as a shard holds it.</summary>
	public static string GroupText( SuperuserGroup group )
	{
		var json = new JsonObject();
		json["id"] = JsonValue.Create( group.Id );
		json["immunity"] = JsonValue.Create( group.Immunity );
		json["parents"] = SuperuserJson.TextArray( group.Parents() );
		WriteEntries( json, group.Permissions );
		return json.ToJsonString();
	}

	/// <summary>One stored player as a shard holds it.</summary>
	public static string UserText( SuperuserRankUser user )
	{
		var json = new JsonObject();
		json["steamId"] = JsonValue.Create( user.SteamId );
		json["groups"] = SuperuserJson.TextArray( user.Groups() );
		WriteEntries( json, user.Permissions );
		if ( !user.IsTemporary ) return json.ToJsonString();
		json["until"] = JsonValue.Create( user.Until );
		json["restore"] = SuperuserJson.TextArray( user.Restore() );
		return json.ToJsonString();
	}

	/// <summary>Reads one group of the file (see <see cref="SuperuserRanksReader"/>); throws naming the bad field.</summary>
	public static SuperuserGroup ReadGroup( JsonObject json, string where )
	{
		SuperuserJson.Fields( json, "id,immunity,parents,allow,deny", where );
		var immunity = SuperuserJson.Long( json, "immunity", where );
		if ( immunity < 0 || immunity > SuperuserGroup.MaximumImmunity ) throw new Exception( $"{where}: immunity must be 0-{SuperuserGroup.MaximumImmunity}." );
		var group = new SuperuserGroup( SuperuserJson.Text( json, "id", SuperuserKey.MaximumLength, where ), (int)immunity );
		foreach ( var parent in SuperuserJson.Texts( json, "parents", SuperuserGroup.MaximumParents, SuperuserKey.MaximumLength, where ) ) group.Inherit( parent );
		ReadEntries( json, group.Permissions, where );
		return group;
	}

	/// <summary>Reads one stored player of the file; throws naming the bad field.</summary>
	public static SuperuserRankUser ReadUser( JsonObject json, string where )
	{
		var temporary = json.ContainsKey( "until" );
		SuperuserJson.Fields( json, temporary ? "steamId,groups,allow,deny,until,restore" : "steamId,groups,allow,deny", where );
		var user = new SuperuserRankUser( SuperuserJson.Text( json, "steamId", SuperuserKey.MaximumLength, where ) );
		foreach ( var groupId in SuperuserJson.Texts( json, "groups", SuperuserRankUser.MaximumGroups, SuperuserKey.MaximumLength, where ) ) user.Join( groupId );
		ReadEntries( json, user.Permissions, where );
		if ( !temporary ) return user;
		var until = SuperuserJson.Long( json, "until", where );
		if ( until <= 0 || until > SuperuserUtc.MaximumSeconds ) throw new Exception( $"{where}: 'until' must be a time." );
		user.Temporary( until, SuperuserJson.Texts( json, "restore", SuperuserRankUser.MaximumGroups, SuperuserKey.MaximumLength, where ) );
		return user;
	}

	static void WriteEntries( JsonObject json, SuperuserPermissionEntries entries )
	{
		var allow = new List<string>();
		var deny = new List<string>();
		foreach ( var key in entries.Keys() )
		{
			if ( entries.Effect( key ) == SuperuserPermissionEffect.Allow ) allow.Add( key );
			else deny.Add( key );
		}

		json["allow"] = SuperuserJson.TextArray( allow );
		json["deny"] = SuperuserJson.TextArray( deny );
	}

	static void ReadEntries( JsonObject json, SuperuserPermissionEntries entries, string where )
	{
		var max = SuperuserPermissionEntries.MaximumEntries;
		var allow = SuperuserJson.Texts( json, "allow", max, SuperuserKey.MaximumLength, where );
		var deny = SuperuserJson.Texts( json, "deny", max, SuperuserKey.MaximumLength, where );
		if ( allow.Count + deny.Count > max ) throw new Exception( $"{where}: more than {max} permission entries." );
		foreach ( var key in allow ) entries.Set( key, SuperuserPermissionEffect.Allow );
		foreach ( var key in deny )
		{
			if ( entries.Effect( key ) != SuperuserPermissionEffect.Unset ) throw new Exception( $"{where}: '{key}' is both allowed and denied." );
			entries.Set( key, SuperuserPermissionEffect.Deny );
		}
	}
}
