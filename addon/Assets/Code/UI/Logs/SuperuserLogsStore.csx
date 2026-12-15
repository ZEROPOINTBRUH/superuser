/// <summary>
/// The audit log's storage, for owners, in a modal over the Logs section: how many days are kept (a change waits for
/// the host and shows Undo in its toast; older days go at the next daily cleanup), what is kept now, and an export of a range to the server's
/// data folder. Every change is a command the host checks again (owners only).
/// </summary>
public static class SuperuserLogsStore
{
	const string StyleSheetPath = "/Code/UI/Logs/SuperuserLogs.scss";

	/// <summary>The owners' setting for days of audit log kept (the retention dropdown sets it with <c>set</c>).</summary>
	public const string RetentionKey = "audit.retention_days";

	public static void Open( Sandbox.UI.Panel anyPanel )
	{
		var data = SuperuserMenuSections.Data( anyPanel );
		if ( !data.IsOwner() ) return;
		var store = data.AuditStore();
		var modal = SuperuserModal.Open( anyPanel, "m", SuperuserLocale.Text( "Audit log" ), SuperuserLocale.Text( "Kept on the server" ) );
		modal.StyleSheet.Load( StyleSheetPath );
		Retention( modal, anyPanel, store );
		var range = Export( modal, store );
		System.Action close = modal.Close;
		modal.AddAction( SuperuserLocale.Text( "Close" ), "secondary", close );
		System.Action export = () =>
		{
			SuperuserMenuSections.Change( anyPanel, "audit export " + range.Value, "", "" );
			modal.Close();
		};
		modal.AddAction( SuperuserLocale.Text( "Export" ), "primary", export ).Tooltip = "/audit export";
	}

	static void Retention( SuperuserModal modal, Sandbox.UI.Panel anyPanel, SuperuserMenuAuditStore store )
	{
		var section = modal.Body.AddChild( new SuperuserPropertySection( "Retention", true ) );
		var row = section.Add( new SuperuserPropertyRow( SuperuserLocale.Text( "Keep for" ), "days" ) );
		row.SetTip( SuperuserLocale.Text( "Days older than this are deleted at the next daily cleanup." ) );
		var days = row.AddDropdown();
		days.Mono = true;
		var current = store.RetentionDays.ToString();
		var choices = new List<int> { 7, 30, 90, 180, 365, 730, 3650 };
		if ( !choices.Contains( store.RetentionDays ) ) days.Add( current, Days( store.RetentionDays ) );
		for ( int i = 0; i < choices.Count; i++ )
			if ( choices[i] >= store.MinimumDays && choices[i] <= store.MaximumDays ) days.Add( choices[i].ToString(), Days( choices[i] ) );
		days.Default = SuperuserAuditFormat.KeptDays.ToString();
		days.Set( current, false );
		section.Content.AddChild( new SuperuserLogsRetention( days, current ) );
		var facts = section.Content.AddChild( new Sandbox.UI.Label( Facts( store ) ) );
		facts.AddClass( "logs-store-facts" );
	}

	static SuperuserDropdown Export( SuperuserModal modal, SuperuserMenuAuditStore store )
	{
		var section = modal.Body.AddChild( new SuperuserPropertySection( "Export", true ) );
		var row = section.Add( new SuperuserPropertyRow( SuperuserLocale.Text( "Range" ), "range" ) );
		row.SetTip( SuperuserLocale.Text( "Writes the entries as JSON to the server's data folder (superuser/exports)." ) );
		var range = row.AddDropdown();
		range.Mono = true;
		range.Add( "24h", SuperuserLocale.Text( "Last 24 hours" ) );
		range.Add( "7d", SuperuserLocale.Text( "Last 7 days" ) );
		range.Add( "30d", SuperuserLocale.Text( "Last 30 days" ) );
		range.Add( "all", SuperuserLocale.Text( "Everything kept" ) );
		range.Default = "7d";
		range.Set( "7d", false );
		if ( store.LastExport != "" )
			section.Content.AddChild( new Sandbox.UI.Label( "Last export: " + store.LastExport ) ).AddClass( "logs-store-facts" );
		return range;
	}

	/// <summary>"30 days", "1 year", "10 years".</summary>
	public static string Days( int days ) => days == 1 ? "1 day" : days % 365 == 0 ? (days / 365) + (days == 365 ? " year" : " years") : days + " days";

	static string Facts( SuperuserMenuAuditStore store )
	{
		if ( store.OldestTicks <= 0 ) return "Nothing kept yet.";
		var oldest = SuperuserLogsTime.Exact( store.OldestTicks );
		return "Oldest entry " + oldest.Substring( 0, Math.Min( 10, oldest.Length ) ) + ", " + SuperuserLogsTime.Size( store.Bytes ) + " kept.";
	}
}
