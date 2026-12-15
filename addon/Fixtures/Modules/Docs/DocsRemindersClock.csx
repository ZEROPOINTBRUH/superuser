/// <summary>
/// The Reminders module's clock (host only): holds the waiting reminders and tells everyone each one when it is due.
/// </summary>
public sealed class DocsRemindersClock : Component
{
	const int MostWaiting = 32;

	List<double> _due = new List<double>();
	List<string> _authors = new List<string>();
	List<string> _texts = new List<string>();

	/// <summary>The clock in this scene (not one being destroyed), or null.</summary>
	public static DocsRemindersClock Find( Scene scene )
	{
		if ( scene is null ) return null;
		foreach ( var clock in scene.GetAllComponents<DocsRemindersClock>() )
			if ( !clock.GameObject.IsDestroyed ) return clock;
		return null;
	}

	/// <summary>The clock, made the first time: a host-only object the module owns.</summary>
	public static DocsRemindersClock Ensure( Scene scene )
	{
		var existing = Find( scene );
		if ( existing is not null ) return existing;
		var holder = scene.CreateObject( true );
		holder.Name = "Reminders clock";
		holder.Flags = holder.Flags | GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		Superuser.Own( holder );
		return holder.Components.Create<DocsRemindersClock>();
	}

	/// <summary>Adds a reminder due in <c>seconds</c>; null when added, else why not.</summary>
	public string Add( string author, double seconds, string text )
	{
		if ( _due.Count >= MostWaiting ) return $"{MostWaiting} reminders are already waiting.";
		_due.Add( RealTime.Now + seconds );
		_authors.Add( author );
		_texts.Add( text );
		return null;
	}

	protected override void OnUpdate()
	{
		for ( int i = _due.Count - 1; i >= 0; i-- )
		{
			if ( RealTime.Now < _due[i] ) continue;
			var author = _authors[i];
			var text = _texts[i];
			_due.RemoveAt( i );
			_authors.RemoveAt( i );
			_texts.RemoveAt( i );

			// Checked again now, online or not: an author who lost the permission meanwhile is skipped
			if ( author != "" && !Superuser.HasPlayer( author, DocsRemindersModule.Permission ) ) continue;
			foreach ( var connection in Connection.All ) Superuser.Notify( connection, "Reminder: " + text );
		}
	}
}
