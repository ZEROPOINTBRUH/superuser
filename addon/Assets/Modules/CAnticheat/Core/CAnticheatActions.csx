/// <summary>
/// What CAnticheat does about a flag, mildest first: log (record and alert staff), block (also stop what was flagged:
/// the spawn, the tool use), kick, ban. A check names the actions it can take; strike thresholds can raise the action
/// to kick or ban; dry run records what would have happened and does nothing.
/// </summary>
public static class CAnticheatActions
{
	public const string Log = "log";
	public const string Block = "block";
	public const string Kick = "kick";
	public const string Ban = "ban";

	/// <summary>Every action, mildest first, comma separated.</summary>
	public const string All = "log,block,kick,ban";

	/// <summary>0 log, 1 block, 2 kick, 3 ban; -1 for anything else.</summary>
	public static int Rank( string action )
	{
		if ( action == Log ) return 0;
		if ( action == Block ) return 1;
		if ( action == Kick ) return 2;
		if ( action == Ban ) return 3;
		return -1;
	}

	public static bool IsValid( string action ) => Rank( action ) >= 0;

	/// <summary>For people: "Log only", "Block", "Kick", "Ban".</summary>
	public static string Title( string action )
	{
		if ( action == Log ) return "Log only";
		if ( action == Block ) return "Block";
		if ( action == Kick ) return "Kick";
		if ( action == Ban ) return "Ban";
		return "Default";
	}

	/// <summary>
	/// The action a flag gets: the check's own (<paramref name="checkAction"/>, "" for the default), raised to kick or
	/// ban once the player's strikes reach a threshold (0: that threshold is off), then held to the strongest action the
	/// check supports at or below it (<paramref name="supported"/>, comma separated; log is always possible). A flag that
	/// only logs is never raised: strikes escalate only what already acts.
	/// </summary>
	public static CAnticheatDecision Decide( string checkAction, string defaultAction, string supported, double strikes, double kickAt, double banAt, bool dryRun )
	{
		var action = Base( checkAction, defaultAction );
		var why = IsValid( checkAction ) ? "the check's action" : "the default action";
		var acts = Rank( Supported( action, supported ?? "" ) ) >= 1;
		var banning = acts && banAt > 0 && strikes >= banAt;
		var kicking = acts && kickAt > 0 && strikes >= kickAt;
		if ( banning && Rank( action ) < Rank( Ban ) )
		{
			action = Ban;
			why = $"{Whole( strikes )} strikes reached the ban threshold ({Whole( banAt )})";
		}
		else if ( kicking && Rank( action ) < Rank( Kick ) )
		{
			action = Kick;
			why = $"{Whole( strikes )} strikes reached the kick threshold ({Whole( kickAt )})";
		}

		var allowed = Supported( action, supported ?? "" );
		if ( allowed != action ) why += $"; this check can't {action}, so {Title( allowed ).ToLowerInvariant()}";
		return new CAnticheatDecision( allowed, why, dryRun );
	}

	/// <summary>
	/// Whether a flag adds strikes: its action before any threshold (the check's own, else the default, as far as the
	/// check supports it) is block or stronger, and it isn't a dry run.
	/// </summary>
	public static bool Counts( string checkAction, string defaultAction, string supported, bool dryRun )
	{
		return !dryRun && Rank( Supported( Base( checkAction, defaultAction ), supported ?? "" ) ) >= 1;
	}

	static string Base( string checkAction, string defaultAction ) => IsValid( checkAction ) ? checkAction : IsValid( defaultAction ) ? defaultAction : Log;

	// The strongest supported action at or below the wanted one
	static string Supported( string action, string supported )
	{
		var list = "," + supported.Replace( " ", "" ) + ",";
		for ( int rank = Rank( action ); rank > 0; rank-- )
		{
			var name = rank == 3 ? Ban : rank == 2 ? Kick : Block;
			if ( list.Contains( "," + name + "," ) ) return name;
		}

		return Log;
	}

	static string Whole( double value ) => (Math.Round( value * 10.0 ) / 10.0).ToString();
}
