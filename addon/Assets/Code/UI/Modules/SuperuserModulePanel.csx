/// <summary>
/// A module's own block on its page in Modules, above its settings (a live preview, a custom editor): a class with a
/// public parameterless constructor deriving from this, found among the loaded scripts like
/// <see cref="SuperuserMenuSection"/> (no list to edit). It shows only while its module runs. Opening the module's page
/// makes one instance and calls <see cref="Build"/> once with an empty column to fill (with
/// <see cref="SuperuserPropertySection"/>s, like the settings under it); <see cref="Update"/> runs once a frame while
/// the page is on screen and <see cref="Hidden"/> when it leaves (another module opened, back to the table, the menu
/// closed). Members name only engine types, so a module in any addon can derive from it.
/// </summary>
public class SuperuserModulePanel
{
	/// <summary>The id of the module whose page it sits on.</summary>
	public virtual string Module() => "";

	/// <summary>Where it sits among the module's blocks, smallest first.</summary>
	public virtual int Order() => 0;

	/// <summary>Fills <paramref name="body"/> (a column on the module's page) once.</summary>
	public virtual void Build( Sandbox.UI.Panel body )
	{
	}

	/// <summary>Once a frame while the module's page is on screen (keep it light).</summary>
	public virtual void Update()
	{
	}

	/// <summary>The page left the screen: stop anything it started (sounds, previews).</summary>
	public virtual void Hidden()
	{
	}
}
