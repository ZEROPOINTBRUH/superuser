/// <summary>
/// A prefixed name drawn live with its effects: a rich label that follows a preview line of
/// <see cref="SuperuserPrefixesView"/> (drawn in the same frame budget as the players' prefixes), updated only when the
/// line changed. Shows plain text until it is given a line. The text is a plain engine Label inside (a script subclass
/// of Label loses its text measuring on a script hotload).
/// </summary>
public sealed class SuperuserPrefixesPreview : Sandbox.UI.Panel
{
	Sandbox.UI.Label _text;
	SuperuserPrefixesEntry _entry;
	int _serial = -1;
	int _stamp = -1;

	public SuperuserPrefixesPreview()
	{
		AddClass( "prefixes-preview" );
		_text = AddChild( new Sandbox.UI.Label() );
		_text.IsRich = true;
		_text.Style.WhiteSpace = Sandbox.UI.WhiteSpace.NoWrap;
	}

	/// <summary>Follows <paramref name="entry"/>, showing <paramref name="plain"/> until its first frame (for good when null).</summary>
	public void Follow( SuperuserPrefixesEntry entry, string plain )
	{
		_entry = entry;
		_serial = -1;
		_stamp = -1;
		_text.IsRich = false;
		_text.Text = plain ?? "";
	}

	public override void Tick()
	{
		var entry = _entry;
		if ( _text is null || entry is null || entry.Stamp == 0 || (entry.Serial == _serial && entry.Stamp == _stamp) ) return;
		_serial = entry.Serial;
		_stamp = entry.Stamp;
		_text.IsRich = true;
		_text.Text = entry.Markup;
	}
}
