/// <summary>
/// The admin UI's state shared across its panels, kept on a scene system because script classes can't keep mutable
/// statics: what the UI remembers (<see cref="SuperuserUiMemory"/>). Holds no delegates, so a script hotload (which
/// makes a fresh system) loses nothing but unsaved memory, and the memory file is read again on first use.
/// </summary>
public sealed class SuperuserUiSystem : GameObjectSystem
{
	public SuperuserUiSystem( Scene scene ) : base( scene )
	{
	}

	/// <summary>What the admin UI remembers between plays.</summary>
	public SuperuserUiMemory UiMemory { get; private set; } = new SuperuserUiMemory();

	/// <summary>When a control last kept an Escape for itself (<see cref="SuperuserEscape"/>).</summary>
	public float EscapeTakenAt { get; set; } = -100f;

	/// <summary>The active scene's system; null when there is no scene. Look it up once per build or click, not per frame.</summary>
	public static SuperuserUiSystem Current()
	{
		var scene = Game.ActiveScene;
		return scene is null ? null : scene.GetSystem<SuperuserUiSystem>();
	}
}
