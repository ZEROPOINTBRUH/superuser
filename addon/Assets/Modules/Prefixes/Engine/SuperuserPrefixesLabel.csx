/// <summary>
/// A prefixed name put into Sandbox's scoreboard row or nameplate, in place of its <c>.name</c> label (hidden while
/// this shows): the whole line as the prefix's template draws it, with the tag's and the name's effects. Sandbox
/// rebuilds those panels and puts foreign children last; this label's own Tick runs right after its parent rebuilt
/// (children tick after their parent, before layout), so it moves itself back before <c>.name</c> in the same frame:
/// no flicker. The text is a plain engine Label inside it: a script subclass of Label loses its text measuring on a
/// script hotload (it then lays out 2x10 and clips on nameplates). Styled in code, because joins of an editor-hosted
/// game get no stylesheets.
/// </summary>
public sealed class SuperuserPrefixesLabel : Sandbox.UI.Panel
{
	public const string Class = "superuser-prefix";
	const int MostSiblings = 32;

	SuperuserPrefixesView _view;
	Sandbox.UI.Label _text;
	ScoreboardRow _row;
	Connection _owner;
	bool _scoreboard;
	Sandbox.UI.Panel _name;
	int _serial = -1;
	int _stamp = -1;
	bool _shown;
	bool _styled;

	/// <summary>For a scoreboard row (whose player can change on each rebuild) or a nameplate (one player for good).</summary>
	public SuperuserPrefixesLabel( SuperuserPrefixesView view, ScoreboardRow row, Connection owner )
	{
		_view = view;
		_row = row;
		_owner = owner;
		_scoreboard = row is not null;
		AddClass( Class );
		Style.FlexShrink = 0;
		Style.AlignItems = Sandbox.UI.Align.Center;
		Style.Display = Sandbox.UI.DisplayMode.None;
		_text = AddChild( new Sandbox.UI.Label() );
		_text.IsRich = true;
		_text.Style.WhiteSpace = Sandbox.UI.WhiteSpace.NoWrap;
		if ( !_scoreboard ) return;
		Style.FlexGrow = 1;
		Style.MinWidth = Sandbox.UI.Length.Pixels( 0f );
		Style.Overflow = Sandbox.UI.OverflowMode.Hidden;
		_text.Style.FontWeight = 600;
	}

	public override void Tick()
	{
		var view = _view;
		if ( view is null ) return;
		if ( _text is null )
		{
			// Made by an older version of this class before a script reload: out, the next scan puts a new one in
			Remove();
			return;
		}

		var connection = _scoreboard ? _row.Connection : _owner;
		var entry = connection is null ? null : view.Entry( connection.Id );
		var on = _scoreboard ? view.Settings.Scoreboard : view.Settings.Nameplates;
		var show = on && entry is not null && entry.Stamp > 0;
		Place();
		if ( show != _shown ) Showing( show );
		if ( !show || (entry.Serial == _serial && entry.Stamp == _stamp) ) return;
		_serial = entry.Serial;
		_stamp = entry.Stamp;
		_text.Text = entry.Markup;
	}

	void Showing( bool show )
	{
		_shown = show;
		Style.Display = show ? Sandbox.UI.DisplayMode.Flex : Sandbox.UI.DisplayMode.None;
		if ( _name is not null && _name.IsValid() ) _name.Style.Display = show ? Sandbox.UI.DisplayMode.None : Sandbox.UI.DisplayMode.Flex;
	}

	// Right before .name, found again when Sandbox made a new one
	void Place()
	{
		var parent = Parent;
		if ( parent is null ) return;
		var at = _name is null ? -1 : parent.GetChildIndex( _name );
		if ( at < 0 )
		{
			_name = FindName( parent );
			if ( _name is null ) return;
			at = parent.GetChildIndex( _name );
			_styled = false;
			if ( _shown ) _name.Style.Display = Sandbox.UI.DisplayMode.None;
		}

		if ( !_styled ) Copy();
		var index = SiblingIndex;
		if ( index == at - 1 ) return;
		parent.SetChildIndex( this, index < at ? at - 1 : at );
	}

	// The name's font, so the line reads like Sandbox's own (nameplates set it on .name, not on the card)
	void Copy()
	{
		var computed = _name.ComputedStyle;
		if ( computed is null ) return;
		_styled = true;
		if ( computed.FontFamily is not null ) _text.Style.FontFamily = computed.FontFamily;
		if ( _scoreboard ) return;
		// A nameplate's colour is on .name, not on the card: take it (a scoreboard row's follows the row, "me" or not)
		_text.Style.FontColor = computed.FontColor;
		_text.Style.Set( "text-shadow", "1px 1px 0px rgba( 0, 0, 0, 0.75 )" );
	}

	static Sandbox.UI.Panel FindName( Sandbox.UI.Panel parent )
	{
		var seen = 0;
		foreach ( var child in parent.Children )
		{
			if ( ++seen > MostSiblings ) break;
			if ( child.HasClass( "name" ) && !child.HasClass( Class ) ) return child;
		}

		return null;
	}

	/// <summary>Takes the label out and shows Sandbox's name again.</summary>
	public void Remove()
	{
		_view = null;
		if ( _name is not null && _name.IsValid() ) _name.Style.Display = Sandbox.UI.DisplayMode.Flex;
		Delete( true );
	}
}
