/// <summary>
/// Players' reports, oldest first. A player may have a few open reports and one per target; when full, the oldest
/// closed report makes room. Changing methods return null on success or the reason they refused.
/// </summary>
public sealed class SuperuserReportBook
{
	public const int MaximumReports = 1000;
	public const int MaximumOpenPerReporter = 3;

	List<SuperuserReport> _reports = new List<SuperuserReport>();
	Dictionary<string, SuperuserReport> _byId = new Dictionary<string, SuperuserReport>();

	public int Count => _reports.Count;

	/// <summary>Why <see cref="File"/> would refuse right now, or null; changes nothing.</summary>
	public string CheckFile( string id, string reporter, string target, string text, long now )
	{
		var report = new SuperuserReport( id, reporter, target, text, now );
		var problem = report.Problem();
		if ( problem is not null ) return problem;
		if ( ById( id ) is not null ) return $"Report {id} already exists.";

		var open = 0;
		for ( var i = 0; i < _reports.Count && i < MaximumReports; i++ )
		{
			var existing = _reports[i];
			if ( !existing.IsOpen || existing.Reporter != reporter ) continue;
			if ( existing.Target == target ) return "You already have an open report about this player.";
			open++;
		}

		if ( open >= MaximumOpenPerReporter ) return $"You have {open} open reports; wait until staff look at them.";
		if ( _reports.Count >= MaximumReports && !HasClosed() ) return "Too many open reports; try again later.";
		return null;
	}

	/// <summary>Files a new report from <c>reporter</c> about <c>target</c>.</summary>
	public string File( string id, string reporter, string target, string text, long now )
	{
		var problem = CheckFile( id, reporter, target, text, now );
		if ( problem is not null ) return problem;
		if ( _reports.Count >= MaximumReports && !DropOldestClosed() ) return "Too many open reports; try again later.";
		Add( new SuperuserReport( id, reporter, target, text, now ) );
		return null;
	}

	/// <summary>Why <see cref="Close"/> would refuse right now, or null; changes nothing.</summary>
	public string CheckClose( string id, string staff, SuperuserReportState state, long now )
	{
		var report = ById( id );
		if ( report is null ) return $"There is no report {id}.";
		if ( !report.IsOpen ) return $"Report {report.ShortId} is already {(report.State == SuperuserReportState.Handled ? "handled" : "dismissed")}.";
		if ( state == SuperuserReportState.Open ) return "Close a report as handled or dismissed.";
		if ( staff != SuperuserRankResolver.Console && !SuperuserSteamId.IsValid( staff ) ) return "The staff member isn't a valid Steam ID.";
		return now > SuperuserUtc.MaximumSeconds ? "The closing time is out of range." : null;
	}

	/// <summary>Closes an open report as handled or dismissed.</summary>
	public string Close( string id, string staff, SuperuserReportState state, long now )
	{
		var problem = CheckClose( id, staff, state, now );
		if ( problem is not null ) return problem;
		ById( id ).Close( staff, state, now );
		return null;
	}

	/// <summary>Adds a report read from storage, as it was.</summary>
	public string Restore( SuperuserReport report )
	{
		if ( report is null ) return "The report is missing.";
		var problem = report.Problem();
		if ( problem is not null ) return $"Report {report.Id}: {problem}";
		if ( ById( report.Id ) is not null ) return $"Report {report.Id} appears twice.";
		if ( _reports.Count >= MaximumReports ) return $"More than {MaximumReports} reports.";
		Add( report );
		return null;
	}

	/// <summary>Open reports, newest first, <see cref="SuperuserModerationLedger.PageSize"/> per page.</summary>
	public List<SuperuserReport> Open( int page )
	{
		var open = new List<SuperuserReport>();
		for ( var i = _reports.Count - 1; i >= 0; i-- )
			if ( _reports[i].IsOpen ) open.Add( _reports[i] );
		var pageSize = SuperuserModerationLedger.PageSize;
		return open.Skip( Math.Max( 0, page ) * pageSize ).Take( pageSize ).ToList();
	}

	public int OpenCount() => _reports.Count( report => report.IsOpen );

	/// <summary>Every report, oldest first (a copy, for saving).</summary>
	public List<SuperuserReport> All() => _reports.ToList();

	/// <summary>Exact report lookup by full id, or null.</summary>
	public SuperuserReport ById( string id ) => id is not null && _byId.ContainsKey( id ) ? _byId[id] : null;

	/// <summary>Report by exact id or unique prefix of at least <see cref="SuperuserModerationLedger.MinimumPrefix"/> characters; null when missing or ambiguous.</summary>
	public SuperuserReport Find( string text )
	{
		var key = (text ?? "").Trim().TrimStart( '#' ).ToLowerInvariant();
		if ( !SuperuserModerationRecord.IsId( key ) ) return null;
		var exact = ById( key );
		if ( exact is not null ) return exact;
		if ( key.Length < SuperuserModerationLedger.MinimumPrefix ) return null;
		SuperuserReport found = null;
		for ( var i = 0; i < _reports.Count && i < MaximumReports; i++ )
		{
			if ( !_reports[i].Id.StartsWith( key ) ) continue;
			if ( found is not null ) return null;
			found = _reports[i];
		}

		return found;
	}

	/// <summary>Why <see cref="Find"/> found nothing for this text, in plain words; null when it finds a report.</summary>
	public string LookupProblem( string text )
	{
		if ( Find( text ) is not null ) return null;
		var key = (text ?? "").Trim().TrimStart( '#' ).ToLowerInvariant();
		if ( !SuperuserModerationRecord.IsId( key ) ) return "A report ID is hex digits, like 3f2a9c1d.";
		if ( key.Length < SuperuserModerationLedger.MinimumPrefix ) return $"Type at least {SuperuserModerationLedger.MinimumPrefix} characters of the report ID.";
		for ( var i = 0; i < _reports.Count && i < MaximumReports; i++ )
			if ( _reports[i].Id.StartsWith( key ) ) return $"Several reports start with {key}; type more of the ID.";
		return $"There is no report {key}.";
	}

	void Add( SuperuserReport report )
	{
		_reports.Add( report );
		_byId[report.Id] = report;
	}

	bool HasClosed()
	{
		for ( var i = 0; i < _reports.Count && i < MaximumReports; i++ )
			if ( !_reports[i].IsOpen ) return true;
		return false;
	}

	bool DropOldestClosed()
	{
		for ( var i = 0; i < _reports.Count && i < MaximumReports; i++ )
		{
			if ( _reports[i].IsOpen ) continue;
			_byId.Remove( _reports[i].Id );
			_reports.RemoveAt( i );
			return true;
		}

		return false;
	}
}
