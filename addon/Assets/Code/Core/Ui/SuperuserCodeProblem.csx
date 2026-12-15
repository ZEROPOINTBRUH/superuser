/// <summary>
/// A mistake in code the editor shows (<c>SuperuserCodeEditor.Check</c>): its 1-based line and column (column 0: the
/// whole line) and its message. Plain data, engine-free.
/// </summary>
public sealed class SuperuserCodeProblem
{
	public int Line { get; set; } = 1;
	public int Column { get; set; }
	public string Message { get; set; } = "";
}
