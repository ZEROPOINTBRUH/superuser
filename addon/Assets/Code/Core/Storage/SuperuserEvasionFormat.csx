/// <summary>
/// The ban-evasion settings file's data (kind "evasion", schema 1): {"weights":{"familyShareOwner":90,…every signal},
/// "review":40,"action":100,"automatic":"flag"|"kick"|"ban","ignoreBansOlderThanDays":0,"freshAccountDays":30,
/// "lowLevelBelow":2,"soonAfterBanHours":24,"allow":["7656…"]}. Reading throws an Exception naming the bad field.
/// </summary>
public static class SuperuserEvasionFormat
{
	public const string Kind = "evasion";
	public const int Schema = 1;
	const string Fields = "weights,review,action,automatic,ignoreBansOlderThanDays,freshAccountDays,lowLevelBelow,soonAfterBanHours,allow";
	const string Signals = "familyShareOwner,clientToken,ipAddress,subnet,linkedAlt,nameSimilar,friendOrParty,joinedSoonAfterBan,freshAccount,privateProfile,lowLevel";

	public static JsonObject Write( SuperuserEvasionSettings settings )
	{
		var weights = new JsonObject();
		var names = Signals.Split( ',' );
		for ( var i = 0; i < names.Length; i++ ) weights[names[i]] = JsonValue.Create( settings.Weight( (SuperuserEvasionSignal)i ) );

		var data = new JsonObject();
		data["weights"] = weights;
		data["review"] = JsonValue.Create( settings.ReviewThreshold );
		data["action"] = JsonValue.Create( settings.ActionThreshold );
		data["automatic"] = JsonValue.Create( ActionName( settings.Action ) );
		data["ignoreBansOlderThanDays"] = JsonValue.Create( settings.IgnoreBansOlderThanDays );
		data["freshAccountDays"] = JsonValue.Create( settings.FreshAccountDays );
		data["lowLevelBelow"] = JsonValue.Create( settings.LowLevelBelow );
		data["soonAfterBanHours"] = JsonValue.Create( settings.SoonAfterBanHours );
		data["allow"] = SuperuserJson.TextArray( settings.AllowList() );
		return data;
	}

	public static SuperuserEvasionSettings Read( JsonObject data )
	{
		const string where = "evasion";
		SuperuserJson.Fields( data, Fields, where );
		var settings = new SuperuserEvasionSettings();
		var weights = SuperuserJson.Object( data, "weights", where );
		SuperuserJson.Fields( weights, Signals, "evasion weights" );
		var names = Signals.Split( ',' );
		try
		{
			for ( var i = 0; i < names.Length; i++ ) settings.SetWeight( (SuperuserEvasionSignal)i, (int)Bounded( weights, names[i], SuperuserEvasionSettings.MaximumWeight ) );
			settings.SetTiers( (int)Bounded( data, "review", SuperuserEvasionSettings.MaximumThreshold ), (int)Bounded( data, "action", SuperuserEvasionSettings.MaximumThreshold ),
				ActionOf( SuperuserJson.Text( data, "automatic", SuperuserKey.MaximumLength, where ) ) );
			settings.SetWindows( (int)Bounded( data, "ignoreBansOlderThanDays", 36500 ), (int)Bounded( data, "freshAccountDays", 3650 ),
				(int)Bounded( data, "lowLevelBelow", 1000 ), (int)Bounded( data, "soonAfterBanHours", 8760 ) );
			foreach ( var id in SuperuserJson.Texts( data, "allow", SuperuserEvasionSettings.MaximumAllowList, SuperuserKey.MaximumLength, where ) ) settings.Allow( id );
		}
		catch ( Exception e )
		{
			throw new Exception( $"{where}: {e.Message}" );
		}

		return settings;
	}

	static string ActionName( SuperuserEvasionAction action )
	{
		if ( action == SuperuserEvasionAction.Kick ) return "kick";
		if ( action == SuperuserEvasionAction.Ban ) return "ban";
		return "flag";
	}

	static SuperuserEvasionAction ActionOf( string name )
	{
		if ( name == "flag" ) return SuperuserEvasionAction.FlagOnly;
		if ( name == "kick" ) return SuperuserEvasionAction.Kick;
		if ( name == "ban" ) return SuperuserEvasionAction.Ban;
		throw new Exception( $"'automatic' must be flag, kick or ban, not '{name}'." );
	}

	static long Bounded( JsonObject json, string name, long maximum )
	{
		var value = SuperuserJson.Long( json, name, "evasion" );
		if ( value < 0 || value > maximum ) throw new Exception( $"'{name}' must be 0-{maximum}." );
		return value;
	}
}
