/// <summary>One debounced search per window. A local search never loads assets or scans the whole catalog in one frame.</summary>
public sealed class SuperuserPropSearch
{
	const int Slice = 512;
	string _kind;
	SuperuserPropBlocks _blocks;
	SuperuserPropCatalog _catalog;
	List<SuperuserPropAsset> _matches = new List<SuperuserPropAsset>();
	Dictionary<string, SuperuserPropAsset> _known = new Dictionary<string, SuperuserPropAsset>();
	int _scanned;
	float _due;
	bool _started;
	string _query = "";
	public string Mode { get; private set; }
	public int Page { get; private set; }
	public int Total { get; private set; }
	public bool Searching { get; private set; }
	public SuperuserPropCloud Cloud { get; private set; } = new SuperuserPropCloud();
	public List<SuperuserPropAsset> Results { get; private set; }

	public SuperuserPropSearch( string kind, SuperuserPropBlocks blocks )
	{
		_kind = kind;
		_blocks = blocks;
	}

	public void Begin( string mode, string text, int page, bool typing )
	{
		Cloud.Cancel();
		var query = text.Trim().ToLowerInvariant();
		var paging = mode == "local" && mode == Mode && _query == query && !Searching;
		Mode = mode;
		Page = page;
		_query = query;
		if ( !paging )
		{
			_matches.Clear();
			_scanned = 0;
		}
		_due = RealTime.Now + (typing ? (mode == "cloud" ? 0.28f : 0.1f) : 0f);
		_started = false;
		Total = 0;
		Searching = true;
	}

	// Show the first hits while the catalog grows. Appending results never changes their order.
	public bool Update()
	{
		if ( !Searching || RealTime.Now < _due ) return false;
		if ( Mode == "cloud" )
		{
			if ( !_started ) Cloud.Ask( _query, Page );
			_started = true;
			if ( !Cloud.Finished() ) return false;
			Results = Cloud.Failed ? null : Cloud.Items;
			Total = Cloud.Failed ? 0 : Cloud.Total;
		}
		else
		{
			if ( Mode == "blocked" ) Blocked();
			else if ( !Local() )
			{
				if ( _matches.Count == Total || Total >= SuperuserPropBrowser.PageSize || Page != 0 ) return false;
				Results = _matches;
				Total = _matches.Count;
				return true;
			}
			Total = _matches.Count;
			Page = Math.Min( Page, Math.Max( 0, (Total - 1) / SuperuserPropBrowser.PageSize ) );
			Results = _matches;
		}
		Searching = false;
		return true;
	}

	bool Local()
	{
		if ( _catalog is null ) _catalog = new SuperuserPropCatalog( _kind );
		if ( !_catalog.Ready ) _catalog.Update();
		var items = _catalog.Items;
		var end = Math.Min( _scanned + Slice, items.Count );
		var indexBlocked = _blocks.Entries.Count > 0 && _known.Count < _blocks.Entries.Count;
		for ( ; _scanned < end; _scanned++ )
		{
			var item = items[_scanned];
			if ( indexBlocked && _blocks.Stored( item.Key ) != "" ) Remember( item );
			if ( _query == "" || item.Search.Contains( _query ) ) _matches.Add( item );
		}
		return _catalog.Ready && _scanned == items.Count;
	}

	public void Remember( SuperuserPropAsset asset )
	{
		var id = _blocks.Identity( asset.Key );
		if ( _known.Count >= SuperuserSettingDefinition.MaximumListItems && !_known.ContainsKey( id ) ) _known.Clear();
		_known[id] = asset;
	}

	void Blocked()
	{
		foreach ( var entry in _blocks.Entries )
		{
			var id = _blocks.Identity( entry );
			var asset = _known.ContainsKey( id ) ? _known[id] : new SuperuserPropAsset( entry, entry );
			if ( _query == "" || asset.Search.Contains( _query ) ) _matches.Add( asset );
		}
	}
}
