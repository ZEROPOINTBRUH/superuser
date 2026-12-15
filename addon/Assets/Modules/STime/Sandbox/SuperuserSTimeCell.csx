/// <summary>
/// One cell of sTime's Time column: the heading (no row) or a player's total playtime in their scoreboard row. It
/// carries Sandbox's own "stat" class, so it is sized and coloured like Kills, Deaths and Ping. Sandbox rebuilds its
/// rows and puts foreign children last; this cell's Tick runs right after its parent rebuilt, so it moves itself back
/// before the mute column in the same frame. The text is a plain engine Label inside it (a script Label subclass
/// loses its text measuring on a script reload).
/// </summary>
public sealed class SuperuserSTimeCell : Sandbox.UI.Panel
{
	public const string Class = "superuser-stime";
	const int MostSiblings = 32;

	SuperuserSTimeNet _net;
	ScoreboardRow _row;
	Sandbox.UI.Label _text;
	bool _heading;
	bool _shown = true;
	int _version = -1;
	string _id = "";

	public SuperuserSTimeCell( SuperuserSTimeNet net, ScoreboardRow row )
	{
		_net = net;
		_row = row;
		_heading = row is null;
		AddClass( Class );
		AddClass( "stat" );
		Style.FlexShrink = 0;
		Style.JustifyContent = Sandbox.UI.Justify.Center;
		Style.AlignItems = Sandbox.UI.Align.Center;
		_text = AddChild( new Sandbox.UI.Label( _heading ? "Time" : "" ) );
		_text.Style.WhiteSpace = Sandbox.UI.WhiteSpace.NoWrap;
	}

	public override void Tick()
	{
		var net = _net;
		if ( net is null || !net.IsValid() || _text is null )
		{
			Delete( true );
			return;
		}

		Place();
		if ( net.ScoreboardOn != _shown )
		{
			_shown = net.ScoreboardOn;
			Style.Display = _shown ? Sandbox.UI.DisplayMode.Flex : Sandbox.UI.DisplayMode.None;
		}

		if ( _heading || !_shown ) return;
		var connection = _row.Connection;
		var id = connection is null ? "" : connection.SteamId.ToString();
		if ( id == _id && net.Version == _version ) return;
		_id = id;
		_version = net.Version;
		var minutes = net.Minutes( id );
		_text.Text = minutes < 0L ? "" : SuperuserSTimeText.Short( minutes );
	}

	// Right before the mute column (Sandbox's last), found again after each rebuild
	void Place()
	{
		var parent = Parent;
		if ( parent is null ) return;
		var at = -1;
		var seen = 0;
		foreach ( var child in parent.Children )
		{
			if ( ++seen > MostSiblings ) break;
			if ( child.HasClass( "mute-column" ) )
			{
				at = parent.GetChildIndex( child );
				break;
			}
		}

		if ( at < 0 ) return;
		var index = SiblingIndex;
		if ( index == at - 1 ) return;
		parent.SetChildIndex( this, index < at ? at - 1 : at );
	}
}
