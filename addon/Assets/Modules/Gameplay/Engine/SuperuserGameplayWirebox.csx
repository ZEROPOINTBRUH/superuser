/// <summary>
/// Wirebox is an optional Workshop addon, not a dependency. Its devices have a WireNode on the same object;
/// adapters are added to the root of a Sandbox device. Use the public ports and properties by name so a server
/// without Wirebox can still load Gameplay. Never edit Links directly: the node owns a separate delivery cache.
/// </summary>
public static class SuperuserGameplayWirebox
{
	public static void Check( SuperuserHostState state, GameObject go, Component native )
	{
		foreach ( Component node in go.Components.GetAll() )
		{
			if ( !node.IsValid() || node.ToString() != "WireNode" ) continue;
			var device = TypeLibrary.GetPropertyValue( node, "Device" ) as Component;
			if ( !device.IsValid() ) continue;
			string kind = device.ToString();
			if ( native is not null && kind != "WireSandboxAdapter" ) continue;
			if ( native is null ) Configure( state, device, kind, node );
			CheckInputs( state, node, native ?? device, native is not null );
		}
	}

	static void Configure( SuperuserHostState state, Component device, string kind, Component node )
	{
		var owner = SuperuserGameplayWireGuard.DeviceOwner( device.GameObject );
		var ranks = state.Settings.Ranks( state, owner );
		var registry = state.Settings.Registry;
		if ( registry.ValueFor( SuperuserGameplayWire.Players, ranks ) == "false" )
		{
			if ( kind == "WireTargetFinder" )
			{
				if ( TypeLibrary.GetPropertyValue( device, "Players" ) is bool players && players ) TypeLibrary.SetProperty( device, "Players", false );
				// A finder can retain an old player indefinitely even after Players is turned off.
				if ( PlayerOutput( node ) ) Unlink( node, "Hold" );
			}
			if ( kind == "WireRanger" && TypeLibrary.GetPropertyValue( device, "IgnorePlayers" ) is bool ignore && !ignore )
				TypeLibrary.SetProperty( device, "IgnorePlayers", true );
		}
		if ( owner is null || (kind != "WireLight" && kind != "WireLamp") ) return;
		var cap = (float)registry.NumberFor( SuperuserGameplayWire.Radius, ranks );
		if ( cap <= 0 ) return;
		var range = kind == "WireLight" ? "Radius" : "Distance";
		if ( TypeLibrary.GetPropertyValue( device, range ) is float value && !(value <= cap) ) TypeLibrary.SetProperty( device, range, cap );
		// The live input wins over the editable property. Disconnect an over-limit driver rather than fighting it every frame.
		if ( TypeLibrary.GetPropertyValue( device, range + "Input" ) is float driven && !(driven <= cap) ) Unlink( node, range );
	}

	static bool PlayerOutput( Component node )
	{
		var outputs = TypeLibrary.GetPropertyValue( node, "Outputs" ) as IReadOnlyList<object>;
		if ( outputs is null ) return false;
		foreach ( var port in outputs )
		{
			if ( (TypeLibrary.GetPropertyValue( port, "Name" ) as string) != "Entity" ) continue;
			var value = TypeLibrary.GetPropertyValue( port, "Value" );
			var entity = TypeLibrary.GetPropertyValue( value, "Entity" ) as GameObject;
			return entity.IsValid() && entity.Components.Get<Player>( true ) is not null;
		}
		return false;
	}

	static void CheckInputs( SuperuserHostState state, Component node, Component target, bool adapter )
	{
		var links = TypeLibrary.GetPropertyValue( node, "Links" ) as IReadOnlyList<object>;
		if ( links is null ) return;
		for ( int i = links.Count - 1; i >= 0; i-- )
		{
			var link = links[i];
			if ( link is null ) continue;
			var input = TypeLibrary.GetPropertyValue( link, "Input" ) as string;
			var source = TypeLibrary.GetPropertyValue( link, "Source" ) as Component;
			var port = adapter ? SuperuserGameplayWireRules.NativeInput( input ) : input;
			if ( SuperuserGameplayWireGuard.Refuses( state, source, target, port ) ) Unlink( node, input );
		}
	}

	// Breen dispatches an untyped component as Sandbox.Component. Narrow only here, after the
	// optional addon was found, so Wirebox resets the input, routes and visuals for this link.
	static void Unlink( Component node, string input )
	{
		if ( node is WireNode wire ) wire.Unlink( input );
	}
}
