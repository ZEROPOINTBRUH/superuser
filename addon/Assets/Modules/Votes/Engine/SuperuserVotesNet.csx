/// <summary>The one open ballot.</summary>
public sealed class SuperuserVotesNet : Component
{
	[Sync( SyncFlags.FromHost )] public string Question { get; set; } = "";
	[Sync( SyncFlags.FromHost )] public int Yes { get; set; }
	[Sync( SyncFlags.FromHost )] public int No { get; set; }
	HashSet<string> _voted = new HashSet<string>();
	float _ends;
	string _kind = "";
	string _target = "";

	protected override void OnUpdate()
	{
		if ( !SuperuserHost.IsHostMachine() || Question == "" || RealTime.Now < _ends ) return;
		Finish();
	}

	public void Handle( Connection caller, string choice )
	{
		choice = (choice ?? "").Trim();
		if ( choice == "yes" || choice == "no" )
		{
			Cast( caller, choice == "yes" );
			return;
		}

		if ( caller is not null && !Superuser.Has( caller, SuperuserVotesModule.Open ) )
		{
			Superuser.Refuse( "denied", "You can't start a vote." );
			return;
		}

		if ( Question != "" )
		{
			Superuser.Refuse( "conflict", "A vote is already open." );
			return;
		}

		_kind = "poll";
		_target = "";
		if ( SuperuserMapsLists.IsIdent( choice.ToLowerInvariant() ) )
		{
			_kind = "map";
			_target = choice.ToLowerInvariant();
		}
		else if ( choice.StartsWith( "kick " ) || choice.StartsWith( "ban " ) || choice.StartsWith( "mute " ) )
		{
			if ( !Superuser.SettingBool( "votes.moderation" ) )
			{
				Superuser.Refuse( "denied", "Moderation votes are off." );
				return;
			}

			var space = choice.IndexOf( ' ' );
			_kind = choice.Substring( 0, space );
			_target = choice.Substring( space + 1 ).Trim();
		}

		Question = _kind == "poll" ? choice : _kind + " " + _target;
		Yes = 0;
		No = 0;
		_voted.Clear();
		_ends = RealTime.Now + (float)Superuser.SettingNumber( "votes.seconds" );
		Superuser.Reply( "Vote opened." );
	}

	void Cast( Connection caller, bool yes )
	{
		if ( Question == "" || caller is null )
		{
			Superuser.Refuse( "nochange", "No vote is open." );
			return;
		}

		var id = caller.SteamId.ToString();
		if ( _voted.Contains( id ) )
		{
			Superuser.Refuse( "nochange", "You already voted." );
			return;
		}

		_voted.Add( id );
		if ( yes ) Yes++;
		else No++;
		Superuser.Reply( yes ? "Voted yes." : "Voted no." );
	}

	public void Veto( Connection caller )
	{
		if ( Question == "" )
		{
			Superuser.Refuse( "nochange", "No vote is open." );
			return;
		}

		Question = "";
		Superuser.Reply( "Vote cancelled." );
	}

	void Finish()
	{
		var total = Yes + No;
		var need = Superuser.SettingNumber( "votes.ratio" );
		var passed = total > 0 && Yes / (double)total >= need;
		var question = Question;
		var kind = _kind;
		var target = _target;
		Question = "";
		if ( !passed ) return;
		if ( kind == "map" )
		{
			var commands = SuperuserPlayerCommandsNet.Find( Game.ActiveScene );
			if ( commands is not null ) SuperuserPlayerCommandsMap.LoadNow( commands.World.Server, target );
		}
		else if ( kind == "kick" || kind == "ban" || kind == "mute" )
			Log.Info( $"Superuser votes: {kind} {target} passed ({question}). A staff member still confirms it." );
	}

	public void Halt() => Question = "";

	public static SuperuserVotesNet Find( Scene scene )
	{
		if ( scene is null ) return null;
		foreach ( var net in scene.GetAllComponents<SuperuserVotesNet>() )
			if ( !net.GameObject.IsDestroyed ) return net;
		return null;
	}

	public static void Ensure( Scene scene )
	{
		if ( Find( scene ) is not null ) return;
		var holder = scene.CreateObject( true );
		holder.Name = "Superuser votes";
		holder.Flags = holder.Flags | GameObjectFlags.NotSaved;
		Superuser.Own( holder );
		var net = holder.Components.Create<SuperuserVotesNet>();
		if ( Networking.IsActive ) holder.NetworkSpawn( true, null );
	}
}
