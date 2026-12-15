/// <summary>
/// sPromote: ranks earned by playtime. Owners and admins (spromote.manage) set rules such as "member at 10h" with
/// /promotion add|remove or on its Modules page; once a player's total playtime (sTime) reaches a rule's time they are
/// given its rank, if it is above the one they hold. It never demotes, never touches owners or temporary ranks, and
/// never promotes a player again by a rule they already passed.
/// </summary>
public sealed class SuperuserSPromoteModule : SuperuserModule
{
	public const string ManagePermission = "spromote.manage";
	public const string NotifySetting = "spromote.notify";
	public const string AnnounceSetting = "spromote.announce";
	public const string RulesList = "spromote.rules";
	public const string RanksList = "spromote.ranks";

	public override string Id() => "spromote";
	public override string Title() => "sPromote";
	public override string Description() => "Give players a rank automatically once their playtime reaches a set time.";
	public override string Author() => "chomnr";
	public override string Version() => "1.0";
	public override string Requires() => "stime";

	public override void Start()
	{
		Superuser.Permission( ManagePermission, "Playtime promotions", "Add and remove the rules that give ranks for playtime.", "admin" );
		var actions = new List<string> { "add", "remove" };
		Superuser.Command( new SuperuserCommandDescriptor( "promotion", ManagePermission, "Add or remove a rule giving a rank once a player's playtime reaches a time.", SuperuserExecutionPolicy.ChangesState )
			.Argument( SuperuserArgumentDescriptor.Choice( "action", "add or remove.", actions ) )
			.Argument( SuperuserArgumentDescriptor.Text( "rank", "The rank the rule gives." ) )
			.Argument( SuperuserArgumentDescriptor.Duration( "time", "After add: the playtime it takes, such as 10h, 90m or 2d." ).Optional() ) );
		Superuser.Command( new SuperuserCommandDescriptor( "promotions", ManagePermission, "List the rules that give ranks for playtime.", SuperuserExecutionPolicy.ReadOnly ) );
		Superuser.Setting( NotifySetting, "bool", "true", 0.0, 0.0, "", "Messages", "", "Tell the player",
			"A chat line to the player when they are promoted.", false );
		Superuser.Setting( AnnounceSetting, "bool", "false", 0.0, 0.0, "", "Messages", "", "Tell everyone",
			"A chat line to everyone else when a player is promoted.", false );
		Superuser.MenuList( RulesList, ManagePermission );
		Superuser.MenuList( RanksList, ManagePermission );
		SuperuserSPromoteHost.Ensure( Game.ActiveScene );
	}

	public override void Stop()
	{
		var host = SuperuserSPromoteHost.Find( Game.ActiveScene );
		if ( host is not null ) host.GameObject.Destroy();
		Superuser.MenuProblemClear( "spromote.files" );
	}

	public override void OnJoin( Connection player )
	{
		var host = SuperuserSPromoteHost.Find( Game.ActiveScene );
		if ( host is not null ) host.CheckSoon();
	}

	public override void OnCommand( string command, Connection caller )
	{
		var host = SuperuserSPromoteHost.Find( Game.ActiveScene );
		if ( host is null || host.IsBroken )
		{
			Superuser.Refuse( "unsupported", host is null ? "sPromote is still starting; try again in a moment." : "sPromote can't read its rules; see the server's log." );
			return;
		}

		if ( command == "promotions" ) List( host.Rules );
		else if ( Superuser.ArgText( "action" ) == "add" ) Add( host );
		else Remove( host );
	}

	static void List( SuperuserSPromoteRules rules )
	{
		if ( rules.Count == 0 )
		{
			Superuser.Reply( "No rules yet: add one with /promotion add <rank> <time>." );
			return;
		}

		for ( var i = 0; i < rules.Count; i++ ) Superuser.Reply( $"{rules.Rank( i )} at {SuperuserSPromoteRules.Words( rules.Minutes( i ) )}" );
	}

	static void Add( SuperuserSPromoteHost host )
	{
		var rank = Superuser.ArgText( "rank" ).Trim().ToLowerInvariant();
		if ( !Superuser.HasArg( "time" ) )
		{
			Superuser.Refuse( "invalid", "Say how much playtime it takes, such as 10h." );
			return;
		}

		var seconds = Superuser.ArgSeconds( "time" );
		if ( rank == "owner" || rank == "player" || !Superuser.IsRank( rank ) )
		{
			Superuser.Refuse( "invalid", $"'{rank}' isn't a rank sPromote can give: name one of the server's groups (not owner or player)." );
			return;
		}

		if ( seconds < 60L )
		{
			Superuser.Refuse( "invalid", "The time must be at least 1 minute." );
			return;
		}

		var rules = Copy( host.Rules );
		var was = rules.IndexOf( rank );
		var wasMinutes = was >= 0 ? rules.Minutes( was ) : 0L;
		var minutes = seconds / 60L;
		var problem = rules.Set( rank, minutes );
		if ( problem is null ) problem = host.SaveRules( rules );
		if ( problem is not null )
		{
			Superuser.Refuse( "invalid", problem );
			return;
		}

		Superuser.Reply( $"Players now become {rank} at {SuperuserSPromoteRules.Words( minutes )} of playtime." );
		Superuser.Undo( was >= 0 ? $"promotion add {rank} {wasMinutes}m" : $"promotion remove {rank}" );
	}

	static void Remove( SuperuserSPromoteHost host )
	{
		var rank = Superuser.ArgText( "rank" ).Trim().ToLowerInvariant();
		var rules = Copy( host.Rules );
		var at = rules.IndexOf( rank );
		if ( at < 0 )
		{
			Superuser.Refuse( "nochange", $"There is no rule for {rank}." );
			return;
		}

		var minutes = rules.Minutes( at );
		rules.Remove( rank );
		var problem = host.SaveRules( rules );
		if ( problem is not null )
		{
			Superuser.Refuse( "failed", "Not saved: " + problem );
			return;
		}

		Superuser.Reply( $"Players no longer become {rank} for playtime." );
		Superuser.Undo( $"promotion add {rank} {minutes}m" );
	}

	static SuperuserSPromoteRules Copy( SuperuserSPromoteRules rules ) => SuperuserSPromoteRules.Read( rules.Write() );

	/// <summary>The rules ({"rank","minutes","words"}) and the ranks a rule may give ({"rank"}), for the Modules page.</summary>
	public override string MenuPage( Connection caller, string list, string key, string search, int page )
	{
		var items = new JsonArray();
		var host = SuperuserSPromoteHost.Find( Game.ActiveScene );
		if ( list == RulesList && host is not null )
		{
			var rules = host.Rules;
			for ( var i = 0; i < rules.Count; i++ )
			{
				var item = new JsonObject();
				item["rank"] = JsonValue.Create( rules.Rank( i ) );
				item["minutes"] = JsonValue.Create( rules.Minutes( i ) );
				item["words"] = JsonValue.Create( SuperuserSPromoteRules.Words( rules.Minutes( i ) ) );
				items.Add( item );
			}
		}
		else if ( list == RanksList )
		{
			var ranks = Superuser.Ranks();
			for ( var i = 0; i < ranks.Count && items.Count < SuperuserSPromoteRules.MostRules; i++ )
			{
				if ( ranks[i] == "owner" || ranks[i] == "player" ) continue;
				var item = new JsonObject();
				item["rank"] = JsonValue.Create( ranks[i] );
				items.Add( item );
			}
		}
		else if ( list != RulesList ) return null;

		var root = new JsonObject();
		root["count"] = JsonValue.Create( items.Count );
		root["items"] = items;
		return root.ToJsonString();
	}
}
