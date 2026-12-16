/// <summary>
/// Impossible view angles: a player's synced eye angles that their own controller can't produce, not a number at all
/// (NaN, infinity) or looking further up or down than the controller lets anyone look. A cheat sends them to break
/// other players' aim and to blind the aim checks (no comparison holds for a NaN); the aim checks leave such ticks out.
/// </summary>
public sealed class CAnticheatAnglesCheck : CAnticheatCheck
{
	const int MostPlayers = 256;

	int _cursor;

	public override string Id() => "angles";
	public override string Title() => "Impossible angles";
	public override string Description() => "View angles a player's game can't produce: not a number, or looking further up or down than the controller allows.";
	public override string Actions() => "log,kick,ban";

	public override void Define()
	{
		Setting( "slack", "number", "Pitch slack (degrees)", "How far past the controller's pitch limit the synced view may read before a flag.", 0, 30, "2", "0.5", "0.5", true );
	}

	public override void OnTick( int budget )
	{
		var module = Runtime as CAnticheatModule;
		if ( module is null || !module.AimReady ) return;
		var scene = Game.ActiveScene;
		if ( scene is null ) return;
		var seen = 0;
		var looked = 0;
		foreach ( var controller in scene.GetAllComponents<PlayerController>() )
		{
			if ( ++seen > MostPlayers || looked >= budget ) return;
			if ( seen <= _cursor ) continue;
			_cursor = seen;
			looked++;
			Look( controller );
		}

		_cursor = 0;
	}

	void Look( PlayerController controller )
	{
		var owner = controller.GameObject.Network.Owner;
		// Seated: Sandbox parents a sitting player to the seat
		if ( owner is null || controller.GameObject.Root != controller.GameObject || !Watching( owner ) ) return;
		var aim = controller.EyeAngles;
		var why = Impossible( aim.pitch, aim.yaw, controller.PitchClamp, Number( "slack" ) );
		if ( why == "" ) return;
		var facts = new CAnticheatFacts().Text( "pitch", aim.pitch.ToString() ).Text( "yaw", aim.yaw.ToString() ).Add( "pitch limit", controller.PitchClamp );
		FlagWith( owner, why, facts.Json() );
	}

	/// <summary>Why these angles can't come from the controller ("" when they can): <paramref name="clamp"/> is its pitch limit (0: none).</summary>
	public static string Impossible( float pitch, float yaw, float clamp, double slack )
	{
		if ( !float.IsFinite( pitch ) || !float.IsFinite( yaw ) ) return "sent view angles that aren't numbers";
		if ( clamp > 0 && Math.Abs( pitch ) > clamp + slack ) return $"looked {Math.Round( Math.Abs( pitch ), 1 )}° {(pitch > 0 ? "down" : "up")}, past the {Math.Round( clamp, 1 )}° anyone can";
		return "";
	}
}
