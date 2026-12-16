/// <summary>
/// The adapter's Sandbox settings state: the limit values seen applied, the last list built, and the setting Superuser
/// itself is changing right now (Sandbox's admin event for it is already audited by <c>set</c>).
/// </summary>
public sealed class SuperuserSandboxSettingsCache
{
	/// <summary>
	/// The value Sandbox last applied (its admin event) to a table setting scripts can't read, by ConVar name: what
	/// Superuser shows and undoes to. Includes saved limits from the previous session on a dedicated server.
	/// </summary>
	public Dictionary<string, string> Seen { get; private set; } = new Dictionary<string, string>();

	/// <summary>Readable values after startup. Null outside a dedicated host or while restoring its settings.</summary>
	public Dictionary<string, string> Baseline { get; set; }

	/// <summary>The last JSON built, or null to build it again.</summary>
	public string Text { get; set; }

	public float BuiltAt { get; set; }

	/// <summary>The ConVar Superuser's own ServerSettings.Set is changing right now, else null.</summary>
	public string Applying { get; set; }

	/// <summary>Sandbox reported the change in <see cref="Applying"/> done (its value changed).</summary>
	public bool Applied { get; set; }
}
