/// <summary>
/// Shared base of the checks that hear what physguns, hands and tools do to props (physgun and carry, throws,
/// ownership); not a check itself (no id). Each tick it makes sure CAnticheat's object has the one
/// <see cref="CAnticheatPropHook"/>, tells the hook about this check (<see cref="Join"/>) and lets it watch a few more of
/// the scene's physics objects, then runs the check's own <see cref="Scan"/>.
/// </summary>
public class CAnticheatPropCheck : CAnticheatCheck
{
	/// <summary>
	/// The <see cref="CAnticheatPropHook"/> on CAnticheat's object, typed Component: a script base class may not name a
	/// script type in its members, and Breen refuses a base method writing a private field of a derived instance.
	/// </summary>
	public Component Hook { get; private set; }

	/// <summary>Puts this check in its place on the hook (each prop check has its own).</summary>
	public virtual void Join( Component hook )
	{
	}

	/// <summary>Called each tick once the hook is in place: the check's own periodic work.</summary>
	public virtual void Scan( int budget )
	{
	}

	/// <summary>Clears transient per-step buffers when the check or CAnticheat turns off.</summary>
	public virtual void ClearTransient()
	{
	}

	public override void OnTick( int budget )
	{
		if ( Hook is null || !Hook.IsValid() )
		{
			var home = Home();
			if ( home is null ) return;
			var hook = home.Components.Get<CAnticheatPropHook>();
			if ( hook is null )
			{
				hook = home.Components.Create<CAnticheatPropHook>();
				hook.Flags = hook.Flags | ComponentFlags.NotNetworked | ComponentFlags.NotSaved;
			}

			Hook = hook;
		}

		Join( Hook );
		var props = Hook as CAnticheatPropHook;
		if ( props is not null ) props.Step();
		Scan( budget );
	}

	public override void OnStop()
	{
		ClearTransient();
		if ( Hook is not null && Hook.IsValid() ) Hook.Destroy();
		Hook = null;
	}
}
