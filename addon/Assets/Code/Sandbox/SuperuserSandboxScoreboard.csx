/// <summary>
/// Vanished players in Sandbox's scoreboard, on one machine: their rows are hidden where the player may not see them,
/// and carry the vanished icon (hover: what it means) for staff. Sandbox rebuilds its rows every second and may give
/// a row another player, so every row is checked each frame while anyone is vanished; rows hidden here are shown again
/// when that no longer holds.
/// </summary>
public sealed class SuperuserSandboxScoreboard
{
	public const string MarkClass = "superuser-vanished-mark";
	const int MostRows = 256;
	const int MostDepth = 8;

	Sandbox.UI.Panel _rows;
	List<ScoreboardRow> _hidden = new List<ScoreboardRow>();

	public void Show( Scene scene, HashSet<Guid> vanished, bool canSee )
	{
		for ( var i = _hidden.Count - 1; i >= 0; i-- )
		{
			var row = _hidden[i];
			if ( row is not null && row.IsValid() && !canSee && vanished.Contains( Id( row ) ) ) continue;
			_hidden.RemoveAt( i );
			if ( row is not null && row.IsValid() ) row.Style.Display = null;
		}

		var rows = Rows( scene );
		if ( rows is null ) return;
		var seen = 0;
		foreach ( var child in rows.Children )
		{
			if ( ++seen > MostRows ) break;
			var row = child as ScoreboardRow;
			if ( row is null ) continue;
			var isVanished = vanished.Contains( Id( row ) );
			if ( !canSee && isVanished && row.Style.Display != DisplayMode.None )
			{
				row.Style.Display = DisplayMode.None;
				if ( _hidden.Count < MostRows ) _hidden.Add( row );
			}

			Mark( row, canSee && isVanished );
		}
	}

	static Guid Id( ScoreboardRow row ) => row.Connection is null ? Guid.Empty : row.Connection.Id;

	// The vanished icon after the player's name, for staff only
	static void Mark( ScoreboardRow row, bool wanted )
	{
		Sandbox.UI.Panel mark = null;
		var name = -1;
		var index = 0;
		foreach ( var child in row.Children )
		{
			if ( child.HasClass( MarkClass ) ) mark = child;
			else if ( child.HasClass( "name" ) ) name = index;
			index++;
		}

		if ( !wanted )
		{
			if ( mark is not null ) mark.Delete( true );
			return;
		}

		if ( mark is not null ) return;
		var icon = row.AddChild( new Sandbox.UI.Label( SuperuserIcons.Glyph( "eye-off" ), MarkClass ) );
		icon.Style.FontFamily = "Superuser Icons";
		icon.Style.FontSize = Length.Pixels( 14f );
		icon.Style.Width = Length.Pixels( 14f );
		icon.Style.Height = Length.Pixels( 14f );
		icon.Style.FontColor = new Color( 0.88f, 0.66f, 0.29f );
		icon.Style.MarginLeft = Length.Pixels( 6f );
		icon.Style.MarginRight = Length.Pixels( 6f );
		icon.Style.AlignSelf = Align.Center;
		icon.Style.FlexShrink = 0f;
		icon.Tooltip = "Vanished: only staff with admin.vanish see this player.";
		if ( name >= 0 ) row.SetChildIndex( icon, name + 1 );
	}

	// The scoreboard's rows panel (found again when Sandbox rebuilt it)
	Sandbox.UI.Panel Rows( Scene scene )
	{
		if ( _rows is not null && _rows.IsValid() ) return _rows;
		_rows = null;
		if ( scene is null ) return null;
		foreach ( var board in scene.GetAllComponents<Scoreboard>() )
		{
			_rows = Find( board.Panel, "rows" );
			if ( _rows is not null ) break;
		}

		return _rows;
	}

	// The first panel with this class under root (breadth first, a few levels deep)
	static Sandbox.UI.Panel Find( Sandbox.UI.Panel root, string name )
	{
		if ( root is null ) return null;
		var level = new List<Sandbox.UI.Panel> { root };
		for ( var depth = 0; depth < MostDepth && level.Count > 0; depth++ )
		{
			var next = new List<Sandbox.UI.Panel>();
			foreach ( var panel in level )
			{
				if ( panel.HasClass( name ) ) return panel;
				foreach ( var child in panel.Children )
					if ( next.Count < MostRows ) next.Add( child );
			}

			level = next;
		}

		return null;
	}
}
