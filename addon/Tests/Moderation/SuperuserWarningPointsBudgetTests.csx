public sealed class SuperuserWarningPointsBudgetState
{
	public SuperuserModerationLedger Ledger;
	public int Round;
	public List<int> Seen = new List<int>();
}

/// <summary>
/// The menu's push round with a mature ledger (4,000 warnings over 400 players): ten history-holding staff each get
/// all 32 online players' warning points, after a new warning each round, within a small part of a frame's budget.
/// </summary>
public static class SuperuserWarningPointsBudgetTests
{
	// A tenth of what s&box allows per entry
	public const int StepBudget = 1000000;

	const string Admin = "76561199000000001";
	const long Now = 1796000000;
	const int Rounds = 4;

	public static SuperuserWarningPointsBudgetState Prepare()
	{
		var ledger = new SuperuserModerationLedger();
		for ( var i = 0; i < 4000; i++ )
		{
			var record = new SuperuserModerationRecord( i.ToString( "x8" ), SuperuserModerationKind.Warn, Player( i % 400 ), Admin, "Reason", Now - 100000 + i, 0 );
			record.Classify( "", 1 );
			var problem = ledger.Restore( record );
			if ( problem is not null ) throw new Exception( problem );
		}

		return new SuperuserWarningPointsBudgetState { Ledger = ledger };
	}

	public static bool Step( SuperuserWarningPointsBudgetState state )
	{
		state.Ledger.Log( "ffff" + state.Round.ToString( "x4" ), SuperuserModerationKind.Warn, Player( 0 ), Admin, "Rude", "", 1, Now + state.Round );
		for ( var subscriber = 0; subscriber < 10; subscriber++ )
			for ( var player = 0; player < 32; player++ )
			{
				var points = state.Ledger.WarningPoints( Player( player ), 0 );
				if ( subscriber == 0 && player == 0 ) state.Seen.Add( points );
			}
		state.Round++;
		return state.Round >= Rounds;
	}

	public static List<string> Run( SuperuserWarningPointsBudgetState state )
	{
		var failures = new List<string>();
		// Player 0 had 10 warnings; each round added one before it was read
		if ( state.Seen.Count != Rounds || state.Seen[0] != 11 || state.Seen[Rounds - 1] != 10 + Rounds ) failures.Add( "WarningPointsBudget: points follow new warnings" );
		if ( state.Ledger.WarningPoints( Player( 1 ), 0 ) != state.Ledger.WarningPoints( Player( 1 ), 1 ) ) failures.Add( "WarningPointsBudget: the index agrees with a scan" );
		return failures;
	}

	static string Player( int index ) => "765611990" + (10000000 + index);
}
