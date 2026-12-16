/// <summary>
/// The base of every Superuser module: a class with a public parameterless constructor, found in the loaded scripts and
/// started on the host. Register commands, permissions and settings in <see cref="Start"/> (Superuser.Command,
/// Superuser.Permission, Superuser.Setting); everything a module registered goes away when it stops (saved setting
/// values stay). Events run on the host; cancel one with Superuser.Cancel(). Members name only engine types, so a
/// module in any addon can derive from it.
/// Call Superuser.Own( go ) on every game object a module creates for itself (holders, helpers), each time it is
/// created: the game's map cleanup then leaves it, and everything under it, alone.
/// Superuser.HasPlayer( steamId, permission ) checks an offline player's permission from the saved ranks.
/// </summary>
public class SuperuserModule
{
	/// <summary>A unique lowercase key (canticheat, propprotection); the prefix of the module's permission keys.</summary>
	public virtual string Id() => "";

	public virtual string Title() => Id();
	public virtual string Description() => "";
	public virtual string Author() => "";
	public virtual string Version() => "1.0";

	/// <summary>Return false to require an owner to enable this module on first discovery. Saved switches take precedence.</summary>
	public virtual bool EnabledByDefault() => true;

	/// <summary>Ids of the modules this one needs, comma separated; they start first.</summary>
	public virtual string Requires() => "";

	/// <summary>The module API it was written for; a module asking for a newer one than Superuser offers is skipped.</summary>
	public virtual int ApiVersion() => 1;

	/// <summary>Registers commands, permissions and settings. Throwing here stops the module and undoes what it registered.</summary>
	public virtual void Start()
	{
	}

	public virtual void Stop()
	{
	}

	/// <summary>One of the module's commands ran: arguments with Superuser.Arg*( name ), answer with Superuser.Reply( text ).</summary>
	public virtual void OnCommand( string command, Connection caller )
	{
	}

	/// <summary>Something is about to damage <c>victim</c>; <c>attacker</c> may be null.</summary>
	public virtual void OnDamage( GameObject victim, GameObject attacker )
	{
	}

	/// <summary>A player is about to spawn something from the spawn menu, a spawner or the duplicator.</summary>
	public virtual void OnSpawn( Connection player )
	{
	}

	/// <summary>
	/// A player is about to grab <c>target</c> with the physgun (objects watched with Superuser.Watch, and every player).
	/// Grabs of players are decided on the players' own machines, so for them this is also asked ahead of time, about
	/// once a second for every pair of players: keep it a decision, free of side effects.
	/// </summary>
	public virtual void OnPhysgunGrab( Connection grabber, GameObject target )
	{
	}

	/// <summary>A player is about to pick up <c>target</c> by hand (objects watched with Superuser.Watch), decided on the host.</summary>
	public virtual void OnCarry( Connection player, GameObject target )
	{
	}

	/// <summary>A player's tool is about to act; <c>target</c> is the tool's object.</summary>
	public virtual void OnTool( Connection player, GameObject target )
	{
	}

	/// <summary>
	/// A player's request reached the host (a command from the command bar or the menu), before it is rate limited or
	/// read: for watching request rates only; nothing here can stop or change the request. Keep it cheap.
	/// </summary>
	public virtual void OnRequest( Connection player )
	{
	}


	/// <summary>On the host: a player finished joining (banned players never get here). A module that starts while players are online gets this for each of them first.</summary>
	public virtual void OnJoin( Connection player )
	{
	}

	/// <summary>On the host, once per <see cref="OnJoin"/>: that player left, was kicked or timed out. <c>player</c> still has its Steam ID.</summary>
	public virtual void OnLeave( Connection player )
	{
	}

	/// <summary>
	/// On the host: a module moved this player on purpose (a teleport, a push) and said so with Superuser.Moved, so what
	/// their movement does next is that module's doing (an anticheat forgives it).
	/// </summary>
	public virtual void OnMoved( Connection player )
	{
	}

	/// <summary>
	/// One of the module's settings changed (a value, a rank's own value, a reset or a preset load), on the host, after
	/// it was saved in memory: read it again with Superuser.SettingValue / SettingFor.
	/// </summary>
	public virtual void OnSettingChanged( string key )
	{
	}

	/// <summary>
	/// One page of one of the module's menu lists (registered in Start with Superuser.MenuList), for a staff member the
	/// host already checked holds the list's permission: compact JSON {"count":N,"items":[{…},…]} with at most 20 items
	/// (page from 0), at most 48 KB; null for a list it doesn't know. Call Superuser.MenuChanged( list ) when the list
	/// changes: the staff showing it fetch their page again.
	/// </summary>
	public virtual string MenuPage( Connection caller, string list, string key, string search, int page ) => null;
}
