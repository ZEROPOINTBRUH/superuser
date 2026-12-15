/// <summary>
/// Journal changes for ban evasion and the punishment rules, as the journal holds them (JSON with a "type"):
/// "identity" (what one join showed: {"steamId","name","owner","token","ip","subnet","time"}, hashes only),
/// "evasion-link" (staff confirm, dismiss or forget a tie: {"player","account","decision":"link"|"unlink"|"reset"}) and "punishment" (the whole
/// punishment rules after an owner's edit: {"settings":{…}} in <see cref="SuperuserPunishmentFormat"/>). Applying one
/// again changes nothing more, so a replay is safe.
/// </summary>
public static class SuperuserEvasionChanges
{
	public const string IdentityType = "identity";
	public const string LinkType = "evasion-link";
	public const string PunishmentType = "punishment";

	/// <summary>Whether the journal type is one of these.</summary>
	public static bool Owns( string type ) => type == IdentityType || type == LinkType || type == PunishmentType;

	/// <summary>A join seen at <c>time</c>: the name, the family-share owner ("" none), and the token and hashes ("" unknown).</summary>
	public static JsonObject Identity( string steamId, string name, string owner, string token, string ip, string subnet, long time )
	{
		var json = Typed( IdentityType );
		json["steamId"] = JsonValue.Create( steamId ?? "" );
		json["name"] = JsonValue.Create( Cut( name ?? "", SuperuserEvasionIdentity.MaximumNameLength ) );
		json["owner"] = JsonValue.Create( owner ?? "" );
		json["token"] = JsonValue.Create( token ?? "" );
		json["ip"] = JsonValue.Create( ip ?? "" );
		json["subnet"] = JsonValue.Create( subnet ?? "" );
		json["time"] = JsonValue.Create( time );
		return json;
	}

	/// <summary>Staff tie <c>player</c> to <c>account</c> ("link"), rule the tie out ("unlink": dismissed), or forget either ("reset").</summary>
	public static JsonObject Link( string player, string account, string decision )
	{
		var json = Typed( LinkType );
		json["player"] = JsonValue.Create( player ?? "" );
		json["account"] = JsonValue.Create( account ?? "" );
		json["decision"] = JsonValue.Create( decision ?? "" );
		return json;
	}

	/// <summary>The punishment rules as they become.</summary>
	public static JsonObject Punishment( SuperuserPunishmentSettings settings )
	{
		var json = Typed( PunishmentType );
		// As text reads it back: the change applies the same live and when replayed
		json["settings"] = SuperuserJson.Parse( SuperuserPunishmentFormat.Write( settings ).ToJsonString() );
		return json;
	}

	/// <summary>Checks a change read from the journal (throws naming what is wrong) and returns a copy.</summary>
	public static JsonObject Read( JsonObject json, string where )
	{
		var type = SuperuserJson.Text( json, "type", SuperuserKey.MaximumLength, where );
		if ( type == IdentityType )
		{
			SuperuserJson.Fields( json, "type,steamId,name,owner,token,ip,subnet,time", where );
			Account( json, "steamId", where );
			SuperuserJson.Text( json, "name", SuperuserEvasionIdentity.MaximumNameLength, where );
			foreach ( var name in new[] { "owner", "token", "ip", "subnet" } ) SuperuserJson.Text( json, name, SuperuserEvasionProfile.MaximumIdentifierLength, where );
			SuperuserJson.Long( json, "time", where );
		}
		else if ( type == LinkType )
		{
			SuperuserJson.Fields( json, "type,player,account,decision", where );
			Account( json, "player", where );
			Account( json, "account", where );
			var decision = SuperuserJson.Text( json, "decision", SuperuserKey.MaximumLength, where );
			if ( decision != "link" && decision != "unlink" && decision != "reset" ) throw new Exception( $"{where}: decision must be link, unlink or reset." );
		}
		else
		{
			SuperuserJson.Fields( json, "type,settings", where );
			SuperuserPunishmentFormat.Read( SuperuserJson.Object( json, "settings", where ) );
		}

		return (JsonObject)json.DeepClone();
	}

	/// <summary>Why the change can't be saved or applied now, or null; changes nothing.</summary>
	public static string Check( JsonObject change, SuperuserData data )
	{
		var problem = WriteProblem( change, data );
		if ( problem is not null ) return problem;
		var type = Type( change );
		if ( type == PunishmentType ) return null;
		if ( type == LinkType && Text( change, "player" ) == Text( change, "account" ) ) return "An account can't be linked to itself.";
		if ( type == LinkType && !SuperuserSteamId.IsValid( Text( change, "account" ) ) ) return $"'{Text( change, "account" )}' isn't a Steam ID.";
		var id = type == IdentityType ? Text( change, "steamId" ) : Text( change, "player" );
		return SuperuserSteamId.IsValid( id ) ? null : $"'{id}' isn't a Steam ID.";
	}

	public static string WriteProblem( JsonObject change, SuperuserData data )
		=> data.WriteProblem( Type( change ) == PunishmentType ? SuperuserPunishmentFormat.Kind : SuperuserEvasionIdentitiesFormat.Kind );

	/// <summary>Makes the change and marks what it changed for saving. Null when done or already in place, else why not.</summary>
	public static string Apply( JsonObject change, SuperuserData data )
	{
		var type = Type( change );
		if ( type == PunishmentType )
		{
			data.UsePunishment( SuperuserPunishmentFormat.Read( SuperuserJson.Object( change, "settings", "change" ) ) );
			return null;
		}

		if ( type == IdentityType ) return Seen( change, data );
		var player = data.Identities.Known( Text( change, "player" ) );
		var account = data.Identities.Known( Text( change, "account" ) );
		if ( player is null || account is null ) return $"Every one of the {SuperuserEvasionIdentities.MaximumAccounts} identities kept belongs to a banned account; unban or wait for some to expire.";
		var decision = Text( change, "decision" );
		if ( decision == "link" )
		{
			player.AddLink( account.SteamId );
			account.AddLink( player.SteamId );
		}
		else if ( decision == "unlink" )
		{
			player.Dismiss( account.SteamId );
			account.RemoveLink( player.SteamId );
		}
		else
		{
			player.Forget( account.SteamId );
			account.RemoveLink( player.SteamId );
		}

		data.MarkIdentities();
		return null;
	}

	static string Seen( JsonObject change, SuperuserData data )
	{
		var identity = data.Identities.Seen( Text( change, "steamId" ), SuperuserJson.Long( change, "time", "change" ) );
		data.IdentitiesFull( identity is null );
		if ( identity is null ) return null;
		identity.AddName( Text( change, "name" ) );
		identity.AddFamilyOwner( Text( change, "owner" ) );
		identity.AddToken( Text( change, "token" ) );
		identity.AddIp( Text( change, "ip" ) );
		identity.AddSubnet( Text( change, "subnet" ) );
		data.MarkIdentities();
		return null;
	}

	static string Type( JsonObject change ) => Text( change, "type" );

	static string Text( JsonObject change, string name ) => SuperuserJson.Text( change, name, SuperuserModerationRecord.MaximumReasonLength, "change" );

	static void Account( JsonObject json, string name, string where )
	{
		var id = SuperuserJson.Text( json, name, SuperuserKey.MaximumLength, where );
		if ( !SuperuserSteamId.IsValid( id ) ) throw new Exception( $"{where}: '{name}' isn't a Steam ID." );
	}

	static JsonObject Typed( string type )
	{
		var json = new JsonObject();
		json["type"] = JsonValue.Create( type );
		return json;
	}

	static string Cut( string text, int length ) => text.Length > length ? text.Substring( 0, length ) : text;
}
