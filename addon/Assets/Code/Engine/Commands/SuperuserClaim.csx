/// <summary>
/// Claiming a dedicated server that has no owner yet: at start the host prints a one-time code to its console and log;
/// the first player who runs /claim with it becomes an owner, then the code is spent. Wrong guesses are limited per player.
/// </summary>
public sealed class SuperuserClaim
{
	public const int MaximumTries = 5;
	public const string Owner = "superuser.claim";

	string _code;
	Dictionary<string, int> _tries = new Dictionary<string, int>();

	public bool IsOpen => _code is not null;

	/// <summary>After loading: opens a claim when no owner is saved and this is a dedicated server (nobody hosts it as a player).</summary>
	public void Begin( SuperuserHostState state )
	{
		if ( state.Data.Owners.Count > 0 || Connection.Local is null || !Connection.Local.IsDedicatedServer ) return;
		_code = Guid.NewGuid().ToString().Replace( "-", "" ).Substring( 0, 12 );
		var claim = new SuperuserCommandDescriptor( "claim", "admin.claim", "Become this server's owner with the code from the server console.", SuperuserExecutionPolicy.ChangesState )
			.Argument( SuperuserArgumentDescriptor.Text( "code", "The code the server printed." ) );
		state.Dispatcher.Register( claim, Owner, true );
		Log.Info( $"Superuser: this server has no owner yet. Join it and run /claim {_code} in Superuser's command bar to become its owner. The code works once." );
	}

	/// <summary>The server has an owner now: the code is spent and /claim goes away.</summary>
	public void Close( SuperuserHostState state )
	{
		if ( _code is null ) return;
		_code = null;
		state.Dispatcher.Unregister( Owner );
		state.CatalogsChanged();
	}

	public SuperuserCommandResult Run( SuperuserHostState state, SuperuserHost host, string actor, string code )
	{
		if ( _code is not null && state.Data.Owners.Count > 0 ) Close( state );
		if ( _code is null ) return SuperuserCommandResult.Refused( "nochange", "This server already has an owner." );
		if ( actor == SuperuserRankResolver.Console ) return SuperuserCommandResult.Refused( "invalid", "Only a player can claim the server." );
		var tries = _tries.ContainsKey( actor ) ? _tries[actor] : 0;
		if ( tries >= MaximumTries ) return SuperuserCommandResult.Refused( "denied", "Too many wrong codes; ask whoever runs the server." );
		if ( code != _code )
		{
			_tries[actor] = tries + 1;
			return SuperuserCommandResult.Refused( "denied", "That code isn't right." );
		}

		var refused = state.Commit( SuperuserJournalChange.Rank( actor, SuperuserGroup.OwnerId ) );
		if ( refused is not null ) return refused;
		Close( state );
		state.Rebuild( host );
		Log.Info( $"Superuser: {state.Who( actor )} claimed the server and is now its owner." );
		return SuperuserCommandResult.Success( "You are now this server's owner." );
	}
}
