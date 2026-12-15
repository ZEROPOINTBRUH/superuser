/// <summary>
/// The base of every CAnticheat check: a class with a public parameterless constructor, found in the loaded scripts
/// (any addon may add one). Say what it looks for (<see cref="Title"/>, <see cref="Description"/>); declare its
/// settings in <see cref="Define"/> with <see cref="Setting"/> (a value per
/// preset: Lenient, Standard, Strict) and read them with <see cref="Number"/> / <see cref="Text"/>; watch players
/// through the events (on the host, only while CAnticheat and the check are on) and <see cref="OnTick"/>; report with
/// <see cref="Flag"/>, which records the flag with its evidence, alerts staff and takes the action the admin chose,
/// and says whether to block what was flagged. Members name only engine types, so a check in any addon can derive from it.
/// </summary>
public class CAnticheatCheck
{
	// What this base writes is kept in public properties with private setters, made on first use: Breen refuses a
	// base-class method writing a private or protected field or property of a derived instance ("SetMember '_module'
	// is unavailable on CAnticheatFloodsCheck for these arguments", VM 2026-12-06), and runs a base class's field
	// initializers in the derived constructor, where they can't be set either.

	/// <summary>CAnticheat's runtime (from <see cref="Bind"/>), typed object because a script base class may not name script types.</summary>
	public object Runtime { get; private set; }

	/// <summary>The check's number and bool settings now (from <see cref="StoreNumber"/>); read them with <see cref="Number"/>.</summary>
	public Dictionary<string, double> SettingNumbers { get; private set; }

	/// <summary>The check's list settings now (from <see cref="StoreText"/>); read them with <see cref="Text"/>.</summary>
	public Dictionary<string, string> SettingTexts { get; private set; }

	/// <summary>A unique lowercase key ("floods"): its settings are canticheat.&lt;id&gt;.*.</summary>
	public virtual string Id() => "";

	public virtual string Title() => Id();

	/// <summary>One or two sentences: what it catches.</summary>
	public virtual string Description() => "";

	/// <summary>Unused; kept for compatibility with existing checks.</summary>
	public virtual string Blind() => "";

	/// <summary>The actions it can take, comma separated (block only where it can stop the flagged act).</summary>
	public virtual string Actions() => "log,block,kick,ban";

	/// <summary>
	/// The action a server starts with: "default" follows CAnticheat's default action; a statistical check (one that
	/// can't prove a single act) says "log", so it only flags for review until an admin decides otherwise.
	/// </summary>
	public virtual string DefaultAction() => "default";

	/// <summary>
	/// Whether the check is on out of the box, in every preset. A check that legitimate addon content trips
	/// (aim assist, homing, guns without spread) says false: owners turn it on for competitive rules.
	/// </summary>
	public virtual bool StartsOn() => true;

	/// <summary>
	/// A weapon's name in CAnticheat's weapon lists: its prefab's file name ("mp5" for weapons/mp5/mp5.prefab), else
	/// its object's name, lower case.
	/// </summary>
	public virtual string WeaponKey( GameObject weapon )
	{
		if ( weapon is null || !weapon.IsValid() ) return "";
		var source = weapon.PrefabInstanceSource ?? "";
		if ( source == "" ) return (weapon.Name ?? "").ToLowerInvariant();
		var slash = source.LastIndexOf( '/' );
		var name = slash < 0 ? source : source.Substring( slash + 1 );
		var dot = name.LastIndexOf( '.' );
		return (dot < 0 ? name : name.Substring( 0, dot )).ToLowerInvariant();
	}

	/// <summary>Whether no shot check may look at this weapon (CAnticheat's exempt weapons).</summary>
	public virtual bool WeaponExempt( GameObject weapon )
	{
		var module = Runtime as CAnticheatModule;
		return module is null || module.Config.ExemptWeapons.Contains( WeaponKey( weapon ) );
	}

	/// <summary>
	/// Whether a statistical shot check may judge this weapon: not exempt, and among the weapons statistics judge
	/// (Sandbox's own guns out of the box; addon guns may aim, home or skip spread by design).
	/// </summary>
	public virtual bool WeaponJudged( GameObject weapon )
	{
		var module = Runtime as CAnticheatModule;
		if ( module is null ) return false;
		var key = WeaponKey( weapon );
		return !module.Config.ExemptWeapons.Contains( key ) && module.Config.JudgedWeapons.Contains( key );
	}

	/// <summary>
	/// Whether the owner allowed this component's type on what players bring in (CAnticheat's allowed components, by
	/// class name). Call it from a tick, never from inside an engine event.
	/// </summary>
	public virtual bool ComponentAllowed( Component component )
	{
		var module = Runtime as CAnticheatModule;
		if ( module is null || component is null || module.Config.AllowedComponents.Count == 0 ) return false;
		// A component prints as its type's full name (scripts can't ask for its type): the class name is the last part
		var name = component.ToString() ?? "";
		var cut = Math.Max( name.LastIndexOf( '.' ), name.LastIndexOf( '+' ) );
		return module.Config.AllowedComponents.Contains( name.Substring( cut + 1 ).ToLowerInvariant() );
	}

	/// <summary>Declares its settings with <see cref="Setting"/>; called once when CAnticheat starts.</summary>
	public virtual void Define()
	{
	}

	/// <summary>
	/// About ten times a second: look at no more than <paramref name="budget"/> players this time (pick up where the
	/// last tick stopped), so the work spreads over frames.
	/// </summary>
	public virtual void OnTick( int budget )
	{
	}

	/// <summary>A player's command request reached Superuser.</summary>
	public virtual void OnRequest( Connection player )
	{
	}

	/// <summary>A module moved the player on purpose (a staff teleport, a slap): what their movement does next is its doing.</summary>
	public virtual void OnMoved( Connection player )
	{
	}

	/// <summary>A player is about to spawn something; <see cref="Flag"/> returning true means: cancel it with Superuser.Cancel().</summary>
	public virtual void OnSpawn( Connection player )
	{
	}

	/// <summary>A player's tool is about to act; cancel as in <see cref="OnSpawn"/>.</summary>
	public virtual void OnTool( Connection player, GameObject tool )
	{
	}

	/// <summary>
	/// Something is about to be hurt (the engine's damage event, on the host): read the hit from
	/// <c>e.DamageInfo</c> (a player's gun hit was claimed by their machine: origin, position, damage, weapon, tags) and
	/// cancel it with <c>e.Cancelled = true</c> when <see cref="Flag"/> says to stop it.
	/// </summary>
	public virtual void OnDamaging( Component.IDamageable.DamageEvent e )
	{
	}

	/// <summary>A player's weapon attacked (one volley; heard on the host whether it hit or not).</summary>
	public virtual void OnAttack( Connection player, BaseCombatWeapon weapon )
	{
	}

	/// <summary>CAnticheat stopped (turned off, or the server is shutting down): let go of what was made.</summary>
	public virtual void OnStop()
	{
	}

	public virtual void OnJoin( Connection player )
	{
	}

	/// <summary>The player left: forget what was kept about them.</summary>
	public virtual void OnLeave( Connection player )
	{
	}

	/// <summary>
	/// Declares a setting (in <see cref="Define"/>): <paramref name="kind"/> "number", "integer", "bool" or "list"
	/// (comma separated words); the title carries the unit ("Spawns per 10 s"); a value per preset (the same three
	/// for a setting presets leave alone); advanced settings are folded in the menu.
	/// </summary>
	public virtual void Setting( string name, string kind, string title, string description, double min, double max, string lenient, string standard, string strict, bool advanced )
	{
		var module = Runtime as CAnticheatModule;
		if ( module is not null ) module.Declare( this, name, kind, title, description, min, max, lenient, standard, strict, advanced );
	}

	/// <summary>A number or bool setting's value now (bools read 1 or 0); 0 for one it didn't declare.</summary>
	public virtual double Number( string name ) => SettingNumbers is not null && SettingNumbers.ContainsKey( name ) ? SettingNumbers[name] : 0.0;

	/// <summary>A list setting's value now ("" for one it didn't declare).</summary>
	public virtual string Text( string name ) => SettingTexts is not null && SettingTexts.ContainsKey( name ) ? SettingTexts[name] : "";

	/// <summary>Whether the check looks at this player: CAnticheat and the check are on, and the player isn't exempt.</summary>
	public virtual bool Watching( Connection player )
	{
		var module = Runtime as CAnticheatModule;
		return module is not null && module.Watching( this, player );
	}

	/// <summary>
	/// Reports the player: <paramref name="reason"/> in plain words ("32 spawns in 10 s, limit 25"). Recorded with
	/// the last 30 s of the player's evidence, at most once per player every few seconds (the cooldown setting).
	/// True when the action means stopping what was flagged (block, kick or ban, not in a dry run).
	/// </summary>
	public virtual bool Flag( Connection player, string reason )
	{
		var module = Runtime as CAnticheatModule;
		return module is not null && module.Raise( this, player, reason, "", false );
	}

	/// <summary>
	/// <see cref="Flag"/> with the figures behind it, kept in the evidence and shown to staff as label and value:
	/// <paramref name="facts"/> is built with <see cref="CAnticheatFacts"/>
	/// (<c>new CAnticheatFacts().Add( "origin off by (units)", 412 ).Json()</c>).
	/// </summary>
	public virtual bool FlagWith( Connection player, string reason, string facts )
	{
		var module = Runtime as CAnticheatModule;
		return module is not null && module.Raise( this, player, reason, facts, false );
	}

	/// <summary>
	/// <see cref="FlagWith"/> that only records and alerts, whatever the check's action: no strike, nothing done to
	/// the player. For flags the check isn't sure enough to act on (e.g. right after a spawn).
	/// </summary>
	public virtual void Note( Connection player, string reason, string facts )
	{
		var module = Runtime as CAnticheatModule;
		if ( module is not null ) module.Raise( this, player, reason, facts, true );
	}

	/// <summary>
	/// The player's history on the host (a <see cref="CAnticheatHistory"/>: cast it), or null before their first frame.
	/// Typed object because a script base class may not name script types in its members.
	/// </summary>
	public virtual object History( Connection player )
	{
		var module = Runtime as CAnticheatModule;
		return module is null || player is null ? null : module.HistoryOf( player );
	}

	/// <summary>CAnticheat's host-only object while it runs (null otherwise): put helper components here, they go when it stops.</summary>
	public virtual GameObject Home()
	{
		var module = Runtime as CAnticheatModule;
		return module is null ? null : module.Home();
	}

	/// <summary>Whether the player holds a staff rank (above the rank everyone starts with).</summary>
	public virtual bool IsStaff( Connection player )
	{
		var module = Runtime as CAnticheatModule;
		return module is not null && module.IsStaff( player );
	}

	/// <summary>The names of the staff online, but for <paramref name="except"/>.</summary>
	public virtual List<string> StaffNames( Connection except )
	{
		var module = Runtime as CAnticheatModule;
		return module is null ? new List<string>() : module.StaffNames( except );
	}

	/// <summary>CAnticheat: hands the check its runtime (once, before <see cref="Define"/>).</summary>
	public virtual void Bind( object module )
	{
		Runtime = module;
	}

	/// <summary>CAnticheat: a number setting's current value.</summary>
	public virtual void StoreNumber( string name, double value )
	{
		if ( SettingNumbers is null ) SettingNumbers = new Dictionary<string, double>();
		SettingNumbers[name] = value;
	}

	/// <summary>CAnticheat: a list setting's current value.</summary>
	public virtual void StoreText( string name, string value )
	{
		if ( SettingTexts is null ) SettingTexts = new Dictionary<string, string>();
		SettingTexts[name] = value ?? "";
	}
}
