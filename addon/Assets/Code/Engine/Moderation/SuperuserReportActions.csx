/// <summary>
/// Player reports on the host: /report files a report against another player (journaled before replying, staff with
/// admin.reports.read alerted); /reports lists open reports (newest first, paged) or resolves one as handled or
/// dismissed (journaled, reporter notified if online).
/// </summary>
public static class SuperuserReportActions
{
	const int MaximumPageDigits = 4;

	/// <summary>Files a player report; console is refused, vanished targets are never revealed to non-staff.</summary>
	public static SuperuserCommandResult File( SuperuserHostState state, SuperuserHost host, Connection caller, string actor, SuperuserArguments arguments )
	{
		if ( caller is null ) return SuperuserCommandResult.Refused( "unsupported", "Only players can file a report." );
		var target = arguments.Player( "target" );
		var reason = arguments.Text( "reason" ).Trim();
		if ( !SuperuserModerationRecord.IsReason( reason ) )
			return SuperuserCommandResult.Refused( "invalid", $"Say what happened in 1-{SuperuserModerationRecord.MaximumReasonLength} characters." );
		var id = Guid.NewGuid().ToString();
		var refused = state.Commit( SuperuserJournalChange.Report( SuperuserReportChanges.File( id, actor, target, reason, SuperuserHostState.Now() ) ) );
		if ( refused is not null ) return refused;

		var report = state.Data.Reports.ById( id );
		var shortId = report is not null ? report.ShortId : id;
		state.TellHoldersAbout( host, SuperuserPermissions.ReportsRead, target,
			$"Report #{shortId}: {state.Who( actor )} reported {state.Who( target )}: {reason} (/reports handle {shortId})" );
		return SuperuserCommandResult.Success( $"Report #{shortId} filed about {state.WhoFor( target, actor )}. Staff have been notified." );
	}

	/// <summary>Lists open reports, or marks one handled or dismissed.</summary>
	public static SuperuserCommandResult Reports( SuperuserHostState state, SuperuserHost host, string actor, SuperuserArguments arguments )
	{
		var what = arguments.Has( "what" ) ? arguments.Text( "what" ).Trim().ToLowerInvariant() : "1";
		if ( what == "handle" || what == "dismiss" ) return Resolve( state, host, actor, arguments, what == "handle" );
		return List( state, actor, what, arguments.Has( "id" ) );
	}

	static SuperuserCommandResult List( SuperuserHostState state, string actor, string what, bool extra )
	{
		if ( !state.Has( actor, SuperuserPermissions.ReportsRead ) )
			return SuperuserCommandResult.Refused( "denied", $"You can't read reports ({SuperuserPermissions.ReportsRead} is required)." );
		if ( extra || !IsPage( what ) )
			return SuperuserCommandResult.Refused( "invalid", "Use /reports [page], /reports handle <id>, or /reports dismiss <id>." );

		var page = int.Parse( what );
		var total = state.Data.Reports.OpenCount();
		if ( total == 0 ) return SuperuserCommandResult.Success( "No open reports." );

		var pageSize = SuperuserModerationLedger.PageSize;
		var pages = (total + pageSize - 1) / pageSize;
		var shown = Math.Min( page, pages ) - 1;
		var now = SuperuserHostState.Now();
		var open = state.Data.Reports.Open( shown );
		var lines = new List<string> { $"Open reports: {total}, page {shown + 1} of {pages}" };
		for ( var i = 0; i < open.Count && i < pageSize; i++ )
		{
			var report = open[i];
			var age = SuperuserDuration.Span( Math.Max( 0, now - report.Created ) );
			lines.Add( $"#{report.ShortId} ({age} ago): {state.WhoFor( report.Reporter, actor )} reported {state.WhoFor( report.Target, actor )}: {report.Text}" );
		}

		return SuperuserCommandResult.Success( string.Join( "\n", lines ) );
	}

	static SuperuserCommandResult Resolve( SuperuserHostState state, SuperuserHost host, string actor, SuperuserArguments arguments, bool handle )
	{
		if ( !state.Has( actor, SuperuserPermissions.ReportsHandle ) )
			return SuperuserCommandResult.Refused( "denied", $"You can't resolve reports ({SuperuserPermissions.ReportsHandle} is required)." );
		var verb = handle ? "handle" : "dismiss";
		if ( !arguments.Has( "id" ) ) return SuperuserCommandResult.Refused( "invalid", $"Give the report ID: /reports {verb} <id>." );

		var rawId = arguments.Text( "id" ).Trim();
		var report = state.Data.Reports.Find( rawId );
		if ( report is null ) return SuperuserCommandResult.Refused( "notfound", state.Data.Reports.LookupProblem( rawId ) );
		if ( !report.IsOpen )
			return SuperuserCommandResult.Refused( "nochange", $"Report #{report.ShortId} is already {(report.State == SuperuserReportState.Handled ? "handled" : "dismissed")}." );

		var next = handle ? SuperuserReportState.Handled : SuperuserReportState.Dismissed;
		var refused = state.Commit( SuperuserJournalChange.Report( SuperuserReportChanges.Close( report.Id, actor, next, SuperuserHostState.Now() ) ) );
		if ( refused is not null ) return refused;

		var reporter = state.FindPlayer( report.Reporter );
		if ( reporter is not null )
			state.Notify( host, reporter, handle ? $"Your report #{report.ShortId} was handled by staff." : $"Your report #{report.ShortId} was dismissed by staff." );
		var done = handle ? "Handled" : "Dismissed";
		return SuperuserCommandResult.Success( $"{done} report #{report.ShortId} ({state.WhoFor( report.Reporter, actor )} on {state.WhoFor( report.Target, actor )})." );
	}

	static bool IsPage( string text )
	{
		if ( text.Length == 0 || text.Length > MaximumPageDigits ) return false;
		for ( var i = 0; i < text.Length && i < MaximumPageDigits; i++ )
			if ( text[i] < '0' || text[i] > '9' ) return false;
		return int.Parse( text ) >= 1;
	}
}
