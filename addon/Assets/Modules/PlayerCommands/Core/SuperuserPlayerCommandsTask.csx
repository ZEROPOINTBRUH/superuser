/// <summary>
/// One scheduled action: a restart, a map change (Argument = the map) or an announcement (Argument = the text), due at
/// a UTC second, with who scheduled it and how many of the warnings before it were already given.
/// </summary>
public sealed class SuperuserPlayerCommandsTask
{
	public const string Restart = "restart";
	public const string Map = "map";
	public const string Announce = "announce";
	public const int MaximumArgumentLength = 256;

	public int Id { get; private set; }
	public string Kind { get; private set; }
	public long At { get; private set; }
	public string Argument { get; private set; }

	/// <summary>The Steam ID of whoever scheduled it, or "console".</summary>
	public string Actor { get; private set; }

	public string ActorName { get; private set; }

	/// <summary>How many of <see cref="SuperuserPlayerCommandsSchedule.WarningSeconds"/> were already announced.</summary>
	public int Warned { get; set; }

	public SuperuserPlayerCommandsTask( int id, string kind, long at, string argument, string actor, string actorName )
	{
		if ( id <= 0 ) throw new Exception( "A scheduled action's id must be positive." );
		if ( !IsKind( kind ) ) throw new Exception( $"'{kind}' isn't something that can be scheduled." );
		if ( at <= 0 || at > SuperuserUtc.MaximumSeconds ) throw new Exception( "A scheduled action needs a valid time." );
		if ( argument is null || argument.Length > MaximumArgumentLength ) throw new Exception( $"A scheduled action's detail is at most {MaximumArgumentLength} characters." );
		if ( kind != Restart && argument.Trim() == "" ) throw new Exception( kind == Map ? "A map change needs the map." : "An announcement needs its text." );
		if ( string.IsNullOrEmpty( actor ) || actor.Length > 32 || actorName is null || actorName.Length > 128 ) throw new Exception( "A scheduled action needs who scheduled it." );

		Id = id;
		Kind = kind;
		At = at;
		Argument = argument;
		Actor = actor;
		ActorName = actorName;
	}

	public static bool IsKind( string kind ) => kind == Restart || kind == Map || kind == Announce;

	/// <summary>Whether players get warnings before it (restarts and map changes).</summary>
	public bool Warns => Kind != Announce;

	/// <summary>For people: "restart", "map change to facepunch.construct", "announcement: Event at 9".</summary>
	public string Describe()
	{
		if ( Kind == Restart ) return "restart";
		if ( Kind == Map ) return "map change to " + Argument;
		return "announcement: " + Argument;
	}
}
