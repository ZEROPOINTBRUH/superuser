/// <summary>
/// sbox.game's maps a page at a time, asked from this machine (never the host): one Package.FindAsync of 20 per page
/// shown, never more. Each request is numbered: an answer to anything but the latest is dropped, and a request that
/// faults or stays unanswered for <see cref="TimeoutSeconds"/> fails with a plain message and Retry. The last few pages
/// are kept (<see cref="MostCached"/>) so turning back costs nothing; <see cref="Drop"/> forgets them all (the page
/// closed). <see cref="State"/>: "idle", "loading", "ready" or "failed".
/// </summary>
public sealed class SuperuserMapsBrowser
{
	public const int PageSize = 20;
	const int MostCached = 4;
	const float TimeoutSeconds = 15f;
	const int MostSearch = 64;

	List<SuperuserMapsInfo> _shown = new List<SuperuserMapsInfo>();
	List<string> _cachedKeys = new List<string>();
	List<List<SuperuserMapsInfo>> _cachedPages = new List<List<SuperuserMapsInfo>>();
	List<int> _cachedTotals = new List<int>();
	int _asking;
	float _askedAt;
	Task _task;

	/// <summary>The query and page shown (or being fetched).</summary>
	public string Query { get; private set; } = "";
	public int Page { get; private set; }

	/// <summary>How many maps match, as sbox.game last said.</summary>
	public int Total { get; private set; }
	public string State { get; private set; } = "idle";

	/// <summary>Goes up whenever what is shown changes.</summary>
	public int Version { get; private set; }

	/// <summary>Requests sent since the page was built (to measure that typing doesn't flood sbox.game).</summary>
	public int Requests { get; private set; }

	/// <summary>The maps of the page shown (empty unless ready).</summary>
	public List<SuperuserMapsInfo> Shown() => _shown;

	/// <summary>The query for a search (spaces trimmed, at most 64 characters, no search terms of its own) and an order ("popular", "newest", "trending").</summary>
	public static string QueryFor( string search, string order )
	{
		var words = (search ?? "").Replace( ':', ' ' ).Trim();
		if ( words.Length > MostSearch ) words = words.Substring( 0, MostSearch );
		var query = "type:map sort:" + order;
		return words == "" ? query : query + " " + words;
	}

	/// <summary>Shows a page of a query: from the kept pages, else one request (nothing when it is already shown or on its way).</summary>
	public void Show( string query, int page )
	{
		if ( query == Query && page == Page && (State == "loading" || State == "ready") ) return;
		Query = query;
		Page = Math.Max( 0, page );
		var key = Key( query, Page );
		var kept = _cachedKeys.IndexOf( key );
		if ( kept >= 0 )
		{
			_asking++;
			_shown = _cachedPages[kept];
			Total = _cachedTotals[kept];
			State = "ready";
			Version++;
			return;
		}

		Ask();
	}

	/// <summary>Asks for the page shown again (after a failure).</summary>
	public void Retry()
	{
		Ask();
	}

	void Ask()
	{
		_asking++;
		_askedAt = RealTime.Now;
		_shown = new List<SuperuserMapsInfo>();
		State = "loading";
		Requests++;
		Version++;
		_task = Fetch( _asking, Query, Page );
	}

	async Task Fetch( int asking, string query, int page )
	{
		var result = await Package.FindAsync( query, PageSize, page * PageSize );
		if ( asking != _asking ) return;
		// FindAsync answers a network or server failure with an empty result that has no facets
		if ( result is null || result.Facets is null )
		{
			Fail();
			return;
		}

		Arrived( query, page, result.Packages, result.TotalCount );
	}

	void Arrived( string query, int page, Package[] packages, int total )
	{
		var maps = new List<SuperuserMapsInfo>();
		var count = packages is null ? 0 : packages.Length;
		for ( int i = 0; i < count && i < PageSize; i++ )
			if ( packages[i] is not null ) maps.Add( SuperuserMapsInfo.From( packages[i] ) );
		_shown = maps;
		Total = Math.Max( total, page * PageSize + maps.Count );
		State = "ready";
		Version++;
		if ( _cachedKeys.Count >= MostCached )
		{
			_cachedKeys.RemoveAt( 0 );
			_cachedPages.RemoveAt( 0 );
			_cachedTotals.RemoveAt( 0 );
		}

		_cachedKeys.Add( Key( query, page ) );
		_cachedPages.Add( maps );
		_cachedTotals.Add( Total );
	}

	void Fail()
	{
		_asking++;
		_shown = new List<SuperuserMapsInfo>();
		State = "failed";
		Version++;
	}

	/// <summary>Once a frame while the page shows: a request that faulted or took too long fails.</summary>
	public void Update()
	{
		if ( State != "loading" ) return;
		if ( (_task is not null && _task.IsFaulted) || RealTime.Now - _askedAt > TimeoutSeconds ) Fail();
	}

	/// <summary>Forgets every kept page and ignores any answer on its way; the next <see cref="Show"/> asks again.</summary>
	public void Drop()
	{
		_asking++;
		_task = null;
		_shown = new List<SuperuserMapsInfo>();
		_cachedKeys.Clear();
		_cachedPages.Clear();
		_cachedTotals.Clear();
		State = "idle";
		Version++;
	}

	static string Key( string query, int page ) => page + "|" + query;
}
