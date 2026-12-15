/// <summary>
/// sTime's Time column on Sandbox's scoreboard: a heading beside Ping and a cell in every player's row
/// (<see cref="SuperuserSTimeCell"/>, which keeps itself in place and up to date). Looked for four times a second, and
/// every frame while a row was added, so a new row gets its time at once. Nothing is allocated between scans.
/// </summary>
public sealed class SuperuserSTimeScoreboard
{
	const float ScanSeconds = 0.25f;
	const int MostRows = 256;
	const int MostDepth = 8;

	List<SuperuserSTimeCell> _cells = new List<SuperuserSTimeCell>();
	Sandbox.UI.Panel _rows;
	int _rowCount = -1;
	float _scannedAt = -100f;

	public void Tick( SuperuserSTimeNet net )
	{
		var now = RealTime.Now;
		var rowsChanged = _rows is not null && _rows.IsValid() && _rows.ChildrenCount != _rowCount;
		if ( !rowsChanged && now - _scannedAt < ScanSeconds ) return;
		_scannedAt = now;
		Prune();
		var scene = Game.ActiveScene;
		if ( scene is null ) return;
		foreach ( var board in scene.GetAllComponents<Scoreboard>() )
		{
			if ( board.Panel is null ) continue;
			Insert( net, board.Panel );
			return;
		}
	}

	// Cells whose row went
	void Prune()
	{
		for ( var i = _cells.Count - 1; i >= 0; i-- )
		{
			var cell = _cells[i];
			if ( cell.IsValid() && cell.Parent is not null && !cell.IsDeleting ) continue;
			_cells.RemoveAt( i );
		}
	}

	void Insert( SuperuserSTimeNet net, Sandbox.UI.Panel root )
	{
		var heading = Find( root, "title-bar" );
		if ( heading is not null && !Has( heading ) ) Add( heading, new SuperuserSTimeCell( net, null ) );
		if ( _rows is null || !_rows.IsValid() ) _rows = Find( root, "rows" );
		if ( _rows is null ) return;
		_rowCount = _rows.ChildrenCount;
		var seen = 0;
		foreach ( var child in _rows.Children )
		{
			if ( ++seen > MostRows || _cells.Count >= MostRows ) break;
			var row = child as ScoreboardRow;
			if ( row is null || Has( row ) ) continue;
			Add( row, new SuperuserSTimeCell( net, row ) );
		}
	}

	void Add( Sandbox.UI.Panel parent, SuperuserSTimeCell cell )
	{
		parent.AddChild( cell );
		_cells.Add( cell );
	}

	static bool Has( Sandbox.UI.Panel panel )
	{
		foreach ( var child in panel.Children )
			if ( child.HasClass( SuperuserSTimeCell.Class ) ) return true;
		return false;
	}

	// The first panel with this class under root (breadth first, a few levels deep)
	static Sandbox.UI.Panel Find( Sandbox.UI.Panel root, string name )
	{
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

	/// <summary>Every cell out of the scoreboard.</summary>
	public void Stop()
	{
		foreach ( var cell in _cells )
			if ( cell.IsValid() ) cell.Delete( true );
		_cells.Clear();
		_rows = null;
	}
}
