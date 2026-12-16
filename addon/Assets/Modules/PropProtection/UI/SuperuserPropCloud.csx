/// <summary>Model metadata only. At most one live request per browser, with six recent pages for backtracking.</summary>
public sealed class SuperuserPropCloud
{
	const int CacheSize = 6;
	Dictionary<string, List<SuperuserPropAsset>> _pages = new Dictionary<string, List<SuperuserPropAsset>>();
	Dictionary<string, int> _totals = new Dictionary<string, int>();
	List<string> _order = new List<string>();
	CancellationTokenSource _cancel;
	Task _task;
	float _started;
	public int Requests { get; private set; }
	public bool Loading => _cancel is not null;
	public bool Failed { get; private set; }
	public List<SuperuserPropAsset> Items { get; private set; }
	public int Total { get; private set; }

	public void Cancel()
	{
		if ( _cancel is null ) return;
		var old = _cancel;
		_cancel = null;
		_task = null;
		old.Cancel();
		old.Dispose();
	}

	public void Ask( string words, int page )
	{
		Cancel();
		Failed = false;
		var query = "type:model sort:popular " + words.Replace( ':', ' ' );
		var key = page + "|" + query;
		if ( _pages.ContainsKey( key ) )
		{
			Items = _pages[key];
			Total = _totals[key];
			return;
		}
		Requests++;
		_started = RealTime.Now;
		_cancel = new CancellationTokenSource();
		_task = Fetch( _cancel, query, page, key );
	}

	async Task Fetch( CancellationTokenSource source, string query, int page, string key )
	{
		var size = SuperuserPropBrowser.PageSize;
		var result = await Package.FindAsync( query, size, page * size, source.Token );
		if ( source != _cancel ) return;
		if ( result is null || result.Facets is null || result.Packages is null )
		{
			Failed = true;
			return;
		}
		var rows = new List<SuperuserPropAsset>();
		for ( int i = 0; i < result.Packages.Length && i < size; i++ )
		{
			var package = result.Packages[i];
			if ( package is null || package.TypeName != "model" || string.IsNullOrEmpty( package.FullIdent ) ) continue;
			rows.Add( SuperuserPropAsset.From( package ) );
		}
		if ( _order.Count >= CacheSize )
		{
			_pages.Remove( _order[0] );
			_totals.Remove( _order[0] );
			_order.RemoveAt( 0 );
		}
		_order.Add( key );
		Total = Math.Max( result.TotalCount, page * size + rows.Count );
		Items = rows;
		_pages[key] = rows;
		_totals[key] = Total;
	}

	public bool Finished()
	{
		if ( !Loading ) return true;
		if ( !_task.IsCompleted && RealTime.Now - _started < 12f ) return false;
		Failed = Failed || !_task.IsCompletedSuccessfully;
		Cancel();
		return true;
	}
}
