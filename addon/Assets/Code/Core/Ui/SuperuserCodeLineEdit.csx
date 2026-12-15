/// <summary>
/// One line operation of the code editor (<see cref="SuperuserCodeLineEdits"/>): replace <see cref="Start"/> to
/// <see cref="End"/> of the text with <see cref="Text"/> (one undo step), then select <see cref="SelectFrom"/> to
/// <see cref="SelectTo"/> (the same for a caret) in the new text.
/// </summary>
public sealed class SuperuserCodeLineEdit
{
	public int Start { get; set; }
	public int End { get; set; }
	public string Text { get; set; } = "";
	public int SelectFrom { get; set; }
	public int SelectTo { get; set; }

	/// <summary>The text after the edit.</summary>
	public string Apply( string text ) => text.Substring( 0, Start ) + Text + text.Substring( End );
}
