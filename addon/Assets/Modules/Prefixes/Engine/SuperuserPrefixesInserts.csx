/// <summary>
/// Puts a <see cref="SuperuserPrefixesLabel"/> into every row of Sandbox's scoreboard and every nameplate (each label
/// then keeps itself in place and up to date), and hides Sandbox's default overhead nameplates when configured.
/// Looked for four times a second, and every frame while the scoreboard is open and its row count changed, so a new
/// row gets its prefix at once. Nothing is allocated between scans.
/// </summary>
public sealed class SuperuserPrefixesInserts
{
	public const int MostLabels = 256;
	const float ScanSeconds = 0.25f;
	const int MostRows = 256;
	const int MostDepth = 8;

	List<SuperuserPrefixesLabel> _labels = new List<SuperuserPrefixesLabel>();
	List<Sandbox.UI.Panel> _hiddenPlates = new List<Sandbox.UI.Panel>();
	Sandbox.UI.Panel _rows;
	int _rowCount = -1;
	float _scannedAt = -100f;

	public int Count => _labels.Count;

	public void Tick( SuperuserPrefixesView view )
	{
		var now = RealTime.Now;
		var rowsChanged = _rows is not null && _rows.IsValid() && _rows.ChildrenCount != _rowCount;
		if ( !rowsChanged && now - _scannedAt < ScanSeconds ) return;
		_scannedAt = now;
		Prune();
		var scene = Game.ActiveScene;
		if ( scene is null ) return;
		InsertRows( view, scene );
		InsertPlates( view, scene );
	}

	// Labels whose row or nameplate went
	void Prune()
	{
		for ( var i = _labels.Count - 1; i >= 0; i-- )
		{
			var label = _labels[i];
			if ( label.IsValid() && label.Parent is not null && !label.IsDeleting ) continue;
			_labels.RemoveAt( i );
		}

		for ( var i = _hiddenPlates.Count - 1; i >= 0; i-- )
		{
			var plate = _hiddenPlates[i];
			if ( plate is not null && plate.IsValid() && !plate.IsDeleting ) continue;
			_hiddenPlates.RemoveAt( i );
		}
	}

	void InsertRows( SuperuserPrefixesView view, Scene scene )
	{
		if ( _rows is null || !_rows.IsValid() )
		{
			_rows = null;
			foreach ( var board in scene.GetAllComponents<Scoreboard>() )
			{
				_rows = Find( board.Panel, "rows" );
				if ( _rows is not null ) break;
			}
		}

		if ( _rows is null ) return;
		_rowCount = _rows.ChildrenCount;
		var seen = 0;
		foreach ( var child in _rows.Children )
		{
			if ( ++seen > MostRows || _labels.Count >= MostLabels ) break;
			var row = child as ScoreboardRow;
			if ( row is null || Has( row ) ) continue;
			Add( row, new SuperuserPrefixesLabel( view, row, null ) );
		}
	}

	void InsertPlates( SuperuserPrefixesView view, Scene scene )
	{
		var hide = view.Settings.HideNameplates;
		if ( !hide ) RestorePlates();
		var seen = 0;
		foreach ( var plate in scene.GetAllComponents<Nameplate>() )
		{
			if ( ++seen > MostRows ) break;
			var panel = plate.Panel;
			if ( panel is null || !panel.IsValid() ) continue;
			if ( hide )
			{
				HidePlate( panel );
				continue;
			}

			if ( _labels.Count >= MostLabels ) break;
			var player = plate.Player;
			var owner = player is null || !player.IsValid() ? null : player.Network.Owner;
			if ( owner is null ) continue;
			var card = Find( panel, "card" );
			if ( card is null || Has( card ) ) continue;
			Add( card, new SuperuserPrefixesLabel( view, null, owner ) );
		}
	}

	void HidePlate( Sandbox.UI.Panel panel )
	{
		if ( panel.Style.Display != Sandbox.UI.DisplayMode.None ) panel.Style.Display = Sandbox.UI.DisplayMode.None;
		if ( _hiddenPlates.Count < MostRows && _hiddenPlates.IndexOf( panel ) < 0 ) _hiddenPlates.Add( panel );
	}

	void RestorePlates()
	{
		for ( var i = 0; i < _hiddenPlates.Count; i++ )
		{
			var panel = _hiddenPlates[i];
			if ( panel is not null && panel.IsValid() ) panel.Style.Display = null;
		}
		_hiddenPlates.Clear();
	}

	void Add( Sandbox.UI.Panel parent, SuperuserPrefixesLabel label )
	{
		parent.AddChild( label );
		_labels.Add( label );
	}

	static bool Has( Sandbox.UI.Panel panel )
	{
		foreach ( var child in panel.Children )
			if ( child.HasClass( SuperuserPrefixesLabel.Class ) ) return true;
		return false;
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

	/// <summary>Every label out, Sandbox's names and nameplates back.</summary>
	public void Clear()
	{
		RestorePlates();
		foreach ( var label in _labels )
			if ( label.IsValid() ) label.Remove();
		_labels.Clear();
		_rows = null;
	}
}
