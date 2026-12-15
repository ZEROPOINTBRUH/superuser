/// <summary>
/// Staff who vanished, on the host. /vanish hides the caller from every player without admin.vanish until /unvanish,
/// until they leave, sit down, or lose admin.vanish. The host shares who is vanished and who may still see them
/// (<see cref="SuperuserHost.Vanished"/>, <see cref="SuperuserHost.VanishSeers"/>); each player's machine hides the
/// vanished bodies itself (<see cref="SuperuserVanishView"/>). Here the host refuses what a vanished player would do
/// to the world (damage, spawns, tools, physgun and carry grabs the game reports) and damage to a vanished body from
/// anyone but other staff.
/// </summary>
public sealed class SuperuserVanish
{
	public const string VanishedText = "You are vanished: players without admin.vanish can't see or hear you, and you're off their scoreboard. "
		+ "While vanished you deal no damage and can't spawn, use tools, physgun or carry things, use or sit. /unvanish to come back.";

	HashSet<string> _vanished = new HashSet<string>();
	HashSet<string> _seers = new HashSet<string>();

	public int Count => _vanished.Count;

	public bool IsVanished( string steamId ) => steamId is not null && _vanished.Contains( steamId );

	/// <summary>Whether <c>actor</c> may find vanished players by name: the console, and holders of admin.vanish (owners hold every key).</summary>
	public bool MayFind( SuperuserHostState state, string actor )
		=> actor == SuperuserRankResolver.Console || state.Has( actor, SuperuserPermissions.Vanish );

	/// <summary>/vanish (<c>on</c>) or /unvanish for the caller; the console has no body to hide.</summary>
	public SuperuserCommandResult Run( SuperuserHostState state, SuperuserHost host, Connection caller, string actor, bool on )
	{
		if ( caller is null ) return SuperuserCommandResult.Refused( "unsupported", "The console has no body to hide; vanish as a player." );
		var adapter = host.Adapter;
		if ( on && (adapter is null || !adapter.CanVanish()) ) return SuperuserCommandResult.Refused( "unsupported", "This game can't hide players." );
		if ( on == _vanished.Contains( actor ) ) return SuperuserCommandResult.Refused( "nochange", on ? "You are vanished already." : "You aren't vanished." );
		if ( on && adapter.IsSeated( caller ) ) return SuperuserCommandResult.Refused( "conflict", "Leave your seat first: a vanished player can't sit." );
		if ( on && _vanished.Count >= SuperuserVanishList.MaximumIds )
			return SuperuserCommandResult.Refused( "conflict", $"At most {SuperuserVanishList.MaximumIds} players can be vanished at once." );
		var unsaved = state.Journal.WriteIntent( state.Store );
		if ( unsaved is not null ) return SuperuserCommandResult.Refused( "failed", "Not saved: " + unsaved );
		if ( on ) _vanished.Add( actor );
		else _vanished.Remove( actor );
		Publish( state, host );
		return on
			? SuperuserCommandResult.Undoable( VanishedText, "unvanish" )
			: SuperuserCommandResult.Undoable( "You are visible to everyone again.", "vanish" );
	}

	/// <summary>A vanished player left: their vanish ends (it never outlives the session).</summary>
	public void Left( SuperuserHostState state, SuperuserHost host, Connection connection )
	{
		var id = SuperuserHostState.PlayerId( connection );
		if ( id is null || !_vanished.Remove( id ) ) return;
		Ended( state, id, connection.DisplayName, "they left" );
		Publish( state, host );
	}

	/// <summary>
	/// Once a second: a vanish ends for a player no longer online (a departure only polling found), who lost
	/// admin.vanish, or who sat down (a seat or vehicle would carry them around unseen); the lists every machine reads
	/// are shared again where they changed.
	/// </summary>
	public void Sync( SuperuserHostState state, SuperuserHost host )
	{
		var adapter = host.Adapter;
		foreach ( var id in _vanished.ToList() )
		{
			var connection = state.FindPlayer( id );
			if ( connection is null )
			{
				_vanished.Remove( id );
				Ended( state, id, id, "they left" );
			}
			else if ( !state.Has( id, SuperuserPermissions.Vanish ) )
				End( state, host, connection, id, "they no longer hold " + SuperuserPermissions.Vanish, "you no longer hold " + SuperuserPermissions.Vanish );
			else if ( adapter is not null && adapter.IsSeated( connection ) )
				End( state, host, connection, id, "they sat down", "you sat down" );
		}

		Publish( state, host );
	}

	void End( SuperuserHostState state, SuperuserHost host, Connection connection, string id, string why, string yourWhy )
	{
		_vanished.Remove( id );
		Ended( state, id, connection.DisplayName, why );
		state.Notify( host, connection, $"Your vanish ended: {yourWhy}. Everyone can see you again." );
	}

	// Recorded like the command, as the server
	static void Ended( SuperuserHostState state, string id, string name, string why )
	{
		state.Audit( Guid.NewGuid().ToString(), SuperuserAuditStage.Outcome, SuperuserRankResolver.Console, "Console", "unvanish", "", new List<string> { id },
			"success", $"{name}'s vanish ended: {why}." );
	}

	// Who is vanished, and the online players who may see them (only worked out while someone is vanished)
	void Publish( SuperuserHostState state, SuperuserHost host )
	{
		_seers = new HashSet<string>();
		if ( _vanished.Count > 0 )
		{
			foreach ( var connection in state.Players() )
			{
				var id = SuperuserHostState.PlayerId( connection );
				if ( id is not null && state.Has( id, SuperuserPermissions.Vanish ) ) _seers.Add( id );
			}
		}

		var vanished = SuperuserVanishList.Write( _vanished );
		var seers = SuperuserVanishList.Write( _seers );
		if ( host.Vanished != vanished ) host.Vanished = vanished;
		if ( host.VanishSeers != seers ) host.VanishSeers = seers;
	}

	// ---- The host's refusals (whatever a player's machine claims)

	/// <summary>
	/// Whether damage to <c>victim</c> from <c>attacker</c> is stopped: a vanished player deals none (also through
	/// what they own or are blamed for), and a vanished player's body takes none except from other staff who may see them.
	/// </summary>
	public bool Shields( SuperuserGameAdapter adapter, GameObject victim, GameObject attacker )
	{
		if ( _vanished.Count == 0 || adapter is null ) return false;
		var attackerId = SuperuserHostState.PlayerId( adapter.PlayerOf( attacker ) );
		if ( attackerId is not null && _vanished.Contains( attackerId ) ) return true;
		var owner = adapter.PlayerOf( victim );
		var victimId = SuperuserHostState.PlayerId( owner );
		if ( victimId is null || !_vanished.Contains( victimId ) ) return false;
		var body = adapter.Body( owner );
		if ( body is null || !body.IsValid() || (victim != body && !victim.IsAncestor( body )) ) return false;
		return attackerId is null || attackerId == victimId || !_seers.Contains( attackerId );
	}

	/// <summary>Whether a vanished player is refused a spawn, a tool, or a physgun or carry grab.</summary>
	public bool Quiets( Connection player )
	{
		if ( _vanished.Count == 0 ) return false;
		var id = SuperuserHostState.PlayerId( player );
		return id is not null && _vanished.Contains( id );
	}

	/// <summary>Whether a grab of <c>target</c> by <c>grabber</c> is refused: a vanished grabber, or a vanished player grabbed by someone who can't see them.</summary>
	public bool RefusesGrab( SuperuserGameAdapter adapter, Connection grabber, GameObject target )
	{
		if ( _vanished.Count == 0 ) return false;
		if ( Quiets( grabber ) ) return true;
		var targetId = adapter is null ? null : SuperuserHostState.PlayerId( adapter.PlayerOf( target ) );
		if ( targetId is null || !_vanished.Contains( targetId ) ) return false;
		var grabberId = SuperuserHostState.PlayerId( grabber );
		return grabberId is null || !_seers.Contains( grabberId );
	}
}
