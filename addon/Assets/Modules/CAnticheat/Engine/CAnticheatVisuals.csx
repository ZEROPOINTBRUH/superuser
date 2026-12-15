/// <summary>
/// Components that change what everyone sees, by kind: outline (highlight outlines, visible through walls), lights
/// (lights, ambient light, reflection and indirect light probes), sky, fog, postprocess (post-processing volumes and
/// effects) and cameras. Used by the spawn guard and the visual tampering scan.
/// </summary>
public static class CAnticheatVisuals
{
	/// <summary>Every kind, comma separated (the default of the checks' lists).</summary>
	public const string Kinds = "outline,lights,sky,fog,postprocess,cameras";

	/// <summary>The kind of a component, or "" when it isn't one that changes what everyone sees.</summary>
	public static string Kind( Component component )
	{
		if ( component is null ) return "";
		if ( component is HighlightOutline ) return "outline";
		if ( component is Light || component is AmbientLight || component is EnvmapProbe || component is IndirectLightVolume ) return "lights";
		if ( component is SkyBox2D ) return "sky";
		if ( component is VolumetricFogVolume || component is GradientFog || component is CubemapFog ) return "fog";
		if ( component is PostProcessVolume || component is BasePostProcess || component is PostProcess ) return "postprocess";
		if ( component is CameraComponent ) return "cameras";
		return "";
	}

	/// <summary>
	/// Components of the given kinds on <paramref name="root"/> and everything under it, at most
	/// <paramref name="most"/> components looked at; <paramref name="addedOnly"/> skips those on objects that came from a
	/// prefab (a game's own lamp, fog or camera entity), keeping only components put on something by hand (a dupe, an edit).
	/// </summary>
	public static void Find( GameObject root, HashSet<string> kinds, bool addedOnly, int most, List<Component> found )
	{
		found.Clear();
		if ( root is null || !root.IsValid() || kinds.Count == 0 ) return;
		var looked = 0;
		foreach ( var component in root.Components.GetAll<Component>( FindMode.EverythingInSelfAndDescendants ) )
		{
			if ( ++looked > most ) return;
			var kind = Kind( component );
			if ( kind == "" || !kinds.Contains( kind ) ) continue;
			if ( addedOnly && component.GameObject.IsPrefabInstance ) continue;
			found.Add( component );
		}
	}

	/// <summary>The kinds of the components found, comma separated, each once.</summary>
	public static string Names( List<Component> found )
	{
		var kinds = new List<string>();
		for ( int i = 0; i < found.Count; i++ )
		{
			var kind = Kind( found[i] );
			if ( !kinds.Contains( kind ) ) kinds.Add( kind );
		}

		return string.Join( ", ", kinds );
	}
}
