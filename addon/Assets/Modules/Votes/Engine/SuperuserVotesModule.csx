/// <summary>One ballot at a time: a question, a map vote, or a moderation vote that staff must confirm.</summary>
public sealed class SuperuserVotesModule : SuperuserModule
{
	public const string Open = "votes.start";
	public const string Cast = "votes.cast";
	public const string Veto = "votes.veto";

	public override string Id() => "votes";
	public override string Title() => "Votes";
	public override string Description() => "Polls, map votes, and staff-confirmed kick, ban and mute votes.";
	public override string Author() => "chomnr";
	public override string Version() => "1.0";
	public override bool EnabledByDefault() => false;
	public override string Requires() => "playercommands";

	public override void Start()
	{
		Superuser.Permission( Open, "Start a vote", "Open a poll, map vote, or a kick, ban or mute vote.", "player" );
		Superuser.Permission( Cast, "Vote", "Cast yes or no.", "player" );
		Superuser.Permission( Veto, "Veto a vote", "Cancel the vote that is open.", "admin" );
		Superuser.Setting( "votes.ratio", "number", "0.6", 0.5, 1, "", "Votes", "settings", "Yes ratio", "Share of yes votes required.", false );
		Superuser.Setting( "votes.seconds", "integer", "30", 10, 180, "", "Votes", "settings", "Seconds", "How long a vote stays open.", false );
		Superuser.Setting( "votes.moderation", "bool", "false", 0, 0, "", "Votes", "settings", "Allow moderation votes",
			"When on, a passed kick, ban or mute vote still waits for a staff member to confirm it.", false );
		Superuser.Command( new SuperuserCommandDescriptor( "vote", Cast, "Vote yes or no, or start a poll.", SuperuserExecutionPolicy.ChangesState )
			.OrNarrow( Open )
			.Argument( SuperuserArgumentDescriptor.Text( "choice", "yes, no, or a question / map ident / kick." ) ) );
		Superuser.Command( new SuperuserCommandDescriptor( "vetovote", Veto, "Cancel the open vote.", SuperuserExecutionPolicy.ChangesState ) );
		SuperuserVotesNet.Ensure( Game.ActiveScene );
	}

	public override void Stop()
	{
		var net = SuperuserVotesNet.Find( Game.ActiveScene );
		if ( net is null ) return;
		net.Halt();
		net.GameObject.Destroy();
	}

	public override void OnCommand( string command, Connection caller )
	{
		var net = SuperuserVotesNet.Find( Game.ActiveScene );
		if ( net is null ) return;
		if ( command == "vetovote" ) net.Veto( caller );
		else net.Handle( caller, Superuser.ArgText( "choice" ) );
	}
}
