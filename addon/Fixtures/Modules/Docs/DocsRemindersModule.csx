/// <summary>
/// A module that needs time to pass: /remind 10 Restart soon! tells everyone the text in ten minutes. Modules have no
/// per-frame call, so the module makes an object with a component (DocsRemindersClock) that checks the time; it marks
/// the object as its own with Superuser.Own so the game's map cleanup leaves it alone, and removes it when it stops.
/// When a reminder is due, the clock checks its author still holds the permission (they may have left or lost it).
/// </summary>
public sealed class DocsRemindersModule : SuperuserModule
{
	public const string Permission = "reminders.remind";

	public override string Id() => "reminders";
	public override string Title() => "Reminders";
	public override string Description() => "Tells everyone something after a while.";
	public override string Author() => "chomnr";
	public override string Version() => "1.0";

	public override void Start()
	{
		Superuser.Permission( Permission, "Reminders", "Run /remind.", "admin" );
		Superuser.Command( new SuperuserCommandDescriptor( "remind", Permission, "Tell everyone something in a few minutes.", SuperuserExecutionPolicy.ChangesState )
			.Argument( SuperuserArgumentDescriptor.Integer( "minutes", "In how many minutes." ).Between( 1, 120 ) )
			.Argument( SuperuserArgumentDescriptor.Remainder( "text", "What to tell everyone." ) ) );
		DocsRemindersClock.Ensure( Game.ActiveScene );
	}

	public override void Stop()
	{
		// Everything waiting goes with the object: reminders live in memory only
		var clock = DocsRemindersClock.Find( Game.ActiveScene );
		if ( clock is not null ) clock.GameObject.Destroy();
	}

	public override void OnCommand( string command, Connection caller )
	{
		var clock = DocsRemindersClock.Ensure( Game.ActiveScene );
		var minutes = Superuser.ArgInteger( "minutes" );
		// The console has no Steam ID: its reminders are always allowed
		var author = caller is null ? "" : caller.SteamId.ToString();
		var problem = clock.Add( author, minutes * 60, Superuser.ArgText( "text" ) );
		if ( problem is not null )
		{
			Superuser.Refuse( "conflict", problem );
			return;
		}

		Superuser.Reply( $"Everyone will be told in {minutes} min." );
	}
}
