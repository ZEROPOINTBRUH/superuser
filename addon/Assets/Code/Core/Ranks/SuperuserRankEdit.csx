/// <summary>
/// One change to the rank definitions, as the journal holds it (owners only make these): a group's whole definition
/// (immunity, parents, its own allowed and denied keys) or its deletion, a permission key allowed, denied or unset
/// for one player directly, or a rank's longest ban or gag. Each carries the full result, so applying it again (the
/// journal replaying after a crash) changes nothing more. A definition that breaks the ranks (a missing parent, a
/// cycle) is refused and leaves them as they were.
/// </summary>
public sealed class SuperuserRankEdit
{
	public const string GroupType = "group";
	public const string GrantType = "grant";
	public const string LimitType = "limit";

	string _type;
	string _id;
	bool _delete;
	int _immunity;
	List<string> _parents = new List<string>();
	List<string> _allowed = new List<string>();
	List<string> _denied = new List<string>();
	string _key = "";
	SuperuserPermissionEffect _effect;
	SuperuserModerationKind _kind;
	string _length = "";

	SuperuserRankEdit( string type, string id )
	{
		_type = type;
		_id = id ?? "";
	}

	public string Type => _type;

	/// <summary>Group <paramref name="id"/> becomes exactly this (created when new).</summary>
	public static SuperuserRankEdit Define( string id, int immunity, List<string> parents, List<string> allowed, List<string> denied )
	{
		var edit = new SuperuserRankEdit( GroupType, id );
		edit._immunity = immunity;
		edit._parents = parents.ToList();
		edit._allowed = allowed.ToList();
		edit._denied = denied.ToList();
		return edit;
	}

	/// <summary>The current definition of a group, to change one part of it.</summary>
	public static SuperuserRankEdit Of( SuperuserGroup group )
	{
		var allowed = new List<string>();
		var denied = new List<string>();
		foreach ( var key in group.Permissions.Keys() )
		{
			if ( group.Permissions.Effect( key ) == SuperuserPermissionEffect.Allow ) allowed.Add( key );
			else denied.Add( key );
		}

		return Define( group.Id, group.Immunity, group.Parents(), allowed, denied );
	}

	public static SuperuserRankEdit Delete( string id )
	{
		var edit = new SuperuserRankEdit( GroupType, id );
		edit._delete = true;
		return edit;
	}

	/// <summary>Player <paramref name="steamId"/> gets <paramref name="key"/> allowed or denied directly, or loses the entry (Unset).</summary>
	public static SuperuserRankEdit Grant( string steamId, string key, SuperuserPermissionEffect effect )
	{
		var edit = new SuperuserRankEdit( GrantType, steamId );
		edit._key = key ?? "";
		edit._effect = effect;
		return edit;
	}

	/// <summary>Rank <paramref name="id"/>'s longest ban or gag becomes <paramref name="length"/> ("" for no limit).</summary>
	public static SuperuserRankEdit Limit( string id, SuperuserModerationKind kind, string length )
	{
		var edit = new SuperuserRankEdit( LimitType, id );
		edit._kind = kind;
		edit._length = length ?? "";
		return edit;
	}

	// Allowed, then denied; within each the given order
	public SuperuserRankEdit Allow( string key ) => With( key, SuperuserPermissionEffect.Allow );
	public SuperuserRankEdit Deny( string key ) => With( key, SuperuserPermissionEffect.Deny );
	public SuperuserRankEdit Unset( string key ) => With( key, SuperuserPermissionEffect.Unset );

	SuperuserRankEdit With( string key, SuperuserPermissionEffect effect )
	{
		var edit = Define( _id, _immunity, _parents, _allowed, _denied );
		edit._allowed.Remove( key );
		edit._denied.Remove( key );
		if ( effect == SuperuserPermissionEffect.Allow ) edit._allowed.Add( key );
		if ( effect == SuperuserPermissionEffect.Deny ) edit._denied.Add( key );
		return edit;
	}

	public SuperuserRankEdit WithImmunity( int immunity ) => Define( _id, immunity, _parents, _allowed, _denied );

	public SuperuserRankEdit WithParents( List<string> parents ) => Define( _id, _immunity, parents, _allowed, _denied );

	/// <summary>Why the file this edit changes can't be saved now (a newer Superuser's file, or no good copy), or null.</summary>
	public string WriteProblem( SuperuserData data ) =>
		data.WriteProblem( _type == LimitType ? SuperuserPunishmentFormat.Kind : SuperuserRanksFormat.Kind );

	/// <summary>Why <see cref="Apply"/> would refuse now, or null; changes nothing (a trial is undone).</summary>
	public string Check( SuperuserData data )
	{
		var unsaved = WriteProblem( data );
		if ( unsaved is not null ) return unsaved;
		if ( _type == LimitType ) return data.Ranks.Group( _id ) is null ? $"There is no rank '{_id}'." : Length() is null && _length != "" ? $"'{_length}' isn't a length." : null;
		if ( _type == GrantType ) return CheckGrant( data.Ranks );
		if ( _id == SuperuserGroup.OwnerId || !SuperuserKey.IsValid( _id ) ) return $"'{_id}' can't be a rank's id.";
		if ( _delete ) return data.Ranks.Group( _id ) is null ? $"There is no rank '{_id}'." : _id == SuperuserRanks.PlayerGroup ? "The player rank can't be deleted." : Used( data.Ranks );
		var before = data.Ranks.Group( _id );
		var undo = before is null ? Delete( _id ) : Of( before );
		var problem = ApplyGroup( data.Ranks );
		if ( problem is null ) undo.ApplyGroup( data.Ranks );
		return problem;
	}

	string CheckGrant( SuperuserRanks ranks )
	{
		if ( !SuperuserSteamId.IsValid( _id ) ) return $"'{_id}' isn't a Steam ID.";
		if ( !SuperuserKey.IsValid( _key ) ) return $"'{_key}' isn't a permission key.";
		if ( ranks.User( _id ) is null && _effect != SuperuserPermissionEffect.Unset && ranks.Users().Count >= SuperuserRanks.MaximumUsers )
			return $"At most {SuperuserRanks.MaximumUsers} stored players.";
		return null;
	}

	string Used( SuperuserRanks ranks )
	{
		foreach ( var group in ranks.Groups() )
			if ( group.Parents().Contains( _id ) ) return $"Rank '{group.Id}' inherits '{_id}'; change that first.";
		foreach ( var user in ranks.Users() )
			if ( user.Groups().Contains( _id ) ) return $"Players still hold '{_id}'; give them another rank first.";
		return null;
	}

	/// <summary>Makes the change and marks what it changed for saving. Null when done or already in place, else why not (nothing changed).</summary>
	public string Apply( SuperuserData data )
	{
		try
		{
			if ( _type == LimitType ) return ApplyLimit( data );
			var problem = _type == GrantType ? ApplyGrant( data.Ranks ) : ApplyGroup( data.Ranks );
			if ( problem is null ) data.MarkRanks();
			return problem;
		}
		catch ( Exception e )
		{
			return e.Message;
		}
	}

	string ApplyLimit( SuperuserData data )
	{
		var limits = data.Punishment.Limits;
		var length = Length();
		if ( _length == "" ) limits.Clear( _id, _kind );
		else if ( length is null ) return $"'{_length}' isn't a length.";
		else limits.Set( _id, _kind, length );
		data.MarkPunishment();
		return null;
	}

	SuperuserDuration Length()
	{
		try
		{
			return SuperuserDuration.Parse( _length );
		}
		catch ( Exception )
		{
			return null;
		}
	}

	string ApplyGrant( SuperuserRanks ranks )
	{
		var user = ranks.User( _id );
		if ( user is null )
		{
			if ( _effect == SuperuserPermissionEffect.Unset ) return null;
			user = new SuperuserRankUser( _id );
			ranks.AddUser( user );
		}

		user.Permissions.Set( _key, _effect );
		return ranks.Validate();
	}

	// The group becomes exactly this definition, or stays as it was when the ranks would break
	string ApplyGroup( SuperuserRanks ranks )
	{
		var group = ranks.Group( _id );
		if ( _delete )
		{
			if ( group is null ) return null;
			var refused = ranks.RemoveGroup( _id );
			return refused ?? ranks.Validate();
		}

		var before = group is null ? null : Of( group );
		if ( group is null )
		{
			group = new SuperuserGroup( _id, _immunity );
			ranks.AddGroup( group );
		}

		Shape( group );
		var problem = ranks.Validate();
		if ( problem is null ) return null;
		if ( before is null ) ranks.RemoveGroup( _id );
		else before.Shape( group );
		ranks.Validate();
		return problem;
	}

	void Shape( SuperuserGroup group )
	{
		if ( group.Immunity != _immunity ) group.SetImmunity( _immunity );
		foreach ( var parent in group.Parents() )
			if ( !_parents.Contains( parent ) ) group.RemoveParent( parent );
		foreach ( var parent in _parents ) group.Inherit( parent );
		foreach ( var key in group.Permissions.Keys() )
			if ( !_allowed.Contains( key ) && !_denied.Contains( key ) ) group.Permissions.Set( key, SuperuserPermissionEffect.Unset );
		foreach ( var key in _allowed )
			if ( group.Permissions.Effect( key ) != SuperuserPermissionEffect.Allow ) group.Allow( key );
		foreach ( var key in _denied )
			if ( group.Permissions.Effect( key ) != SuperuserPermissionEffect.Deny ) group.Deny( key );
	}

	public JsonObject Write()
	{
		var json = new JsonObject();
		json["type"] = JsonValue.Create( _type );
		json["id"] = JsonValue.Create( _id );
		if ( _type == GroupType )
		{
			json["delete"] = JsonValue.Create( _delete ? 1 : 0 );
			json["immunity"] = JsonValue.Create( _immunity );
			json["parents"] = SuperuserJson.TextArray( _parents );
			json["allowed"] = SuperuserJson.TextArray( _allowed );
			json["denied"] = SuperuserJson.TextArray( _denied );
		}

		if ( _type == GrantType )
		{
			json["key"] = JsonValue.Create( _key );
			json["effect"] = JsonValue.Create( _effect == SuperuserPermissionEffect.Allow ? "allow" : _effect == SuperuserPermissionEffect.Deny ? "deny" : "unset" );
		}

		if ( _type == LimitType )
		{
			json["kind"] = JsonValue.Create( SuperuserModerationFormat.KindName( _kind ) );
			json["length"] = JsonValue.Create( _length );
		}

		return json;
	}

	/// <summary>Reads an edit the journal holds; throws naming what is wrong.</summary>
	public static SuperuserRankEdit Read( JsonObject json, string where )
	{
		var type = SuperuserJson.Text( json, "type", SuperuserKey.MaximumLength, where );
		var id = SuperuserJson.Text( json, "id", SuperuserKey.MaximumLength, where );
		var most = SuperuserPermissionEntries.MaximumEntries;
		switch ( type )
		{
			case GroupType:
				SuperuserJson.Fields( json, "type,id,delete,immunity,parents,allowed,denied", where );
				if ( SuperuserJson.Long( json, "delete", where ) == 1 ) return Delete( id );
				var immunity = SuperuserJson.Long( json, "immunity", where );
				if ( immunity < 0 || immunity > SuperuserGroup.MaximumImmunity ) throw new Exception( $"{where}: 'immunity' is out of range." );
				return Define( id, (int)immunity,
					SuperuserJson.Texts( json, "parents", SuperuserGroup.MaximumParents, SuperuserKey.MaximumLength, where ),
					SuperuserJson.Texts( json, "allowed", most, SuperuserKey.MaximumLength, where ), SuperuserJson.Texts( json, "denied", most, SuperuserKey.MaximumLength, where ) );
			case GrantType:
				SuperuserJson.Fields( json, "type,id,key,effect", where );
				var effect = SuperuserJson.Text( json, "effect", 8, where );
				return Grant( id, SuperuserJson.Text( json, "key", SuperuserKey.MaximumLength, where ),
					effect == "allow" ? SuperuserPermissionEffect.Allow : effect == "deny" ? SuperuserPermissionEffect.Deny : SuperuserPermissionEffect.Unset );
			case LimitType:
				SuperuserJson.Fields( json, "type,id,kind,length", where );
				return Limit( id, SuperuserModerationFormat.KindOf( SuperuserJson.Text( json, "kind", SuperuserKey.MaximumLength, where ), where ),
					SuperuserJson.Text( json, "length", SuperuserKey.MaximumLength, where ) );
		}

		throw new Exception( $"{where}: unknown rank edit '{type}'." );
	}
}
