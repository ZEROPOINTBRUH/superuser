/// <summary>
/// A jail cell the host builds around a floor point: a solid floor and roof and bars on four sides, close enough that
/// a player can't pass. No physics body, so physguns and hands can't move it; it is networked and not saved. Inside
/// it measures 96 by 96 units and 112 high.
/// </summary>
public static class SuperuserPlayerCommandsCage
{
	public const string Tag = "superuser_jail";
	public const string NamePrefix = "Jail: ";
	public const float Inside = 48f;
	public const float Height = 112f;
	const float Bar = 4f;
	const int BarsPerSide = 6;
	const string BoxModel = "models/dev/box.vmdl";
	const float ModelSize = 50f;

	public static GameObject Build( Scene scene, Vector3 floor, string name )
	{
		var root = scene.CreateObject( true );
		root.Name = NamePrefix + name;
		root.WorldPosition = floor;
		root.Flags = root.Flags | GameObjectFlags.NotSaved;
		root.Tags.Add( Tag );
		Superuser.Own( root );
		var span = Inside * 2f + Bar * 2f;
		Part( root, new Vector3( 0f, 0f, -Bar * 0.5f ), new Vector3( span, span, Bar ) );
		Part( root, new Vector3( 0f, 0f, Height + Bar * 0.5f ), new Vector3( span, span, Bar ) );
		var gap = Inside * 2f / BarsPerSide;
		for ( var i = 0; i <= BarsPerSide; i++ )
		{
			var along = -Inside + i * gap;
			Part( root, new Vector3( along, -Inside - Bar * 0.5f, Height * 0.5f ), new Vector3( Bar, Bar, Height ) );
			Part( root, new Vector3( along, Inside + Bar * 0.5f, Height * 0.5f ), new Vector3( Bar, Bar, Height ) );
			Part( root, new Vector3( -Inside - Bar * 0.5f, along, Height * 0.5f ), new Vector3( Bar, Bar, Height ) );
			Part( root, new Vector3( Inside + Bar * 0.5f, along, Height * 0.5f ), new Vector3( Bar, Bar, Height ) );
		}

		if ( Networking.IsActive ) root.NetworkSpawn( true, null );
		return root;
	}

	/// <summary>Whether a point is inside the cell standing on <c>floor</c> (with a little slack).</summary>
	public static bool Contains( Vector3 floor, Vector3 point )
	{
		var slack = 8f;
		return MathF.Abs( point.x - floor.x ) <= Inside + slack && MathF.Abs( point.y - floor.y ) <= Inside + slack
			&& point.z >= floor.z - slack - Bar && point.z <= floor.z + Height;
	}

	static void Part( GameObject root, Vector3 local, Vector3 size )
	{
		var part = new GameObject( root, true, "bar" );
		part.LocalPosition = local;
		part.LocalScale = size / ModelSize;
		part.Tags.Add( Tag );
		var renderer = part.Components.Create<ModelRenderer>();
		renderer.Model = Model.Load( BoxModel );
		renderer.Tint = new Color( 0.18f, 0.2f, 0.24f );
		var collider = part.Components.Create<BoxCollider>();
		collider.Scale = new Vector3( ModelSize, ModelSize, ModelSize );
	}
}
