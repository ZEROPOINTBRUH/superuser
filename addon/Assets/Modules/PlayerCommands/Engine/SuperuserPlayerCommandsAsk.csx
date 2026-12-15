/// <summary>
/// What the player commands share while one runs on the host: the player it acts on (the one named, else the caller),
/// their body, and refusals in plain words when there is none.
/// </summary>
public static class SuperuserPlayerCommandsAsk
{
	/// <summary>The player named by <c>argument</c>, else the caller; null (refused) for the console naming nobody.</summary>
	public static Connection Target( string argument, Connection caller )
	{
		if ( Superuser.HasArg( argument ) )
		{
			var named = Superuser.ArgConnection( argument );
			if ( named is null ) Superuser.Refuse( "notfound", "That player isn't online any more." );
			return named;
		}

		if ( caller is null ) Superuser.Refuse( "invalid", "Name a player: the server console has no body of its own." );
		return caller;
	}

	/// <summary>The target's living body; null (refused) while they are dead.</summary>
	public static Player Body( Connection target )
	{
		var body = SuperuserPlayerCommandsBodies.Body( target );
		if ( body is null ) Superuser.Refuse( "notfound", $"{target.DisplayName} has no body right now (dead or not spawned yet)." );
		return body;
	}

	/// <summary>The caller's own living body (teleports that start from where the admin is); null (refused) otherwise.</summary>
	public static Player CallerBody( Connection caller )
	{
		if ( caller is null )
		{
			Superuser.Refuse( "unsupported", "The server console has no body; run this as a player." );
			return null;
		}

		var body = SuperuserPlayerCommandsBodies.Body( caller );
		if ( body is null ) Superuser.Refuse( "notfound", "You have no body right now; wait until you respawn." );
		return body;
	}

	/// <summary>" &lt;steamid&gt;" for an undo line about someone else, "" about the caller (who can't name themself).</summary>
	public static string UndoTarget( Connection target, Connection caller )
	{
		var id = SuperuserPlayerCommandsBodies.Id( target );
		return caller is not null && id == SuperuserPlayerCommandsBodies.Id( caller ) ? "" : " " + id;
	}

	/// <summary>The player's name as replies show it.</summary>
	public static string Name( Connection target ) => target.DisplayName;
}
