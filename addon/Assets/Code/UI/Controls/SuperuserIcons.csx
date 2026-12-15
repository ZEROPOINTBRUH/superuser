/// <summary>
/// The UI's icons: one glyph each in the "Superuser Icons" font (<c>Assets/fonts/superuser-icons</c>, built from the
/// line art in <c>Assets/ui/actions</c> and the branding mark by <c>Tools/SuperuserIconFont</c>). An icon is a label
/// whose font-size is its size; it takes its colour from <c>color</c>. A font reaches joining clients, loose SVGs don't.
/// </summary>
public static class SuperuserIcons
{
	/// <summary>The character that draws <paramref name="icon"/> ("close", "superuser-mark"), "" for an unknown name.</summary>
	public static string Glyph( string icon ) => SuperuserIconGlyphs.Of( icon );

	/// <summary>Adds an icon to <paramref name="parent"/>.</summary>
	public static Sandbox.UI.Label Add( Sandbox.UI.Panel parent, string icon )
	{
		return parent.AddChild( new Sandbox.UI.Label( Glyph( icon ), "superuser-icon" ) );
	}

	/// <summary>Shows another icon on a label made by <see cref="Add"/>.</summary>
	public static void Set( Sandbox.UI.Label label, string icon )
	{
		label.Text = Glyph( icon );
	}
}
