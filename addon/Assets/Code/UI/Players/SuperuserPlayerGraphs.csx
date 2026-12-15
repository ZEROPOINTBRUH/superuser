/// <summary>
/// Data-driven visualisations for a player's profile: compact KPI metric tiles, a 14-day incident column graph built
/// from moderation history and anticheat flags, category distribution bars, an evasion-risk threshold meter, and an
/// anticheat check breakdown chart. Pure panel bars using the palette's tones and status colours only.
/// </summary>
public static class SuperuserPlayerGraphs
{
	const int Days = 14;
	const long TicksPerDay = 864000000000L;
	const int MaxCheckBars = 6;
	const int MaxItems = 64;

	/// <summary>Fills the 4 compact KPI metric tiles at the top of the Overview tab.</summary>
	public static void FillKpis( Sandbox.UI.Panel into, SuperuserMenuProfile head, bool flagsShown, int flagCount, int alertScore )
	{
		into.DeleteChildren( true );
		var playVal = head.Sessions > 0 ? SuperuserPlayersText.Span( head.PlaytimeMinutes ) : SuperuserLocale.Text( "Never seen" );
		var avgMin = head.Sessions > 0 ? head.PlaytimeMinutes / Math.Max( 1, head.Sessions ) : 0;
		var playSub = head.Sessions > 0
			? head.Sessions + (head.Sessions == 1 ? " session" : " sessions") + (avgMin > 0 ? " · " + SuperuserPlayersText.Span( avgMin ) + " avg" : "")
			: SuperuserLocale.Text( "No sessions recorded" );
		Kpi( into, SuperuserLocale.Text( "Playtime" ), playVal, playSub, "" );

		var hasHist = head.HistoryCount >= 0;
		var warnVal = !hasHist ? "-" : head.WarningPoints > 0 ? head.WarningPoints + " pts" : "0 pts";
		var warnTone = !hasHist ? "" : head.WarningPoints > 0 ? "warn" : "ok";
		var warnSub = !hasHist ? SuperuserLocale.Text( "No history access" )
			: head.HistoryCount == 0 && head.NotesCount <= 0 ? SuperuserLocale.Text( "Clean record" )
			: head.HistoryCount + " records · " + Math.Max( 0, head.NotesCount ) + " notes";
		Kpi( into, SuperuserLocale.Text( "Warnings" ), warnVal, warnSub, warnTone );

		if ( head.EvasionScore >= 0 )
		{
			var scoreTone = head.EvasionScore >= alertScore ? "error" : head.EvasionScore > 0 ? "warn" : "ok";
			var scoreVal = head.EvasionScore <= 100 ? head.EvasionScore + " / 100" : head.EvasionScore.ToString();
			var linkedSub = head.LinkedCount > 0 ? head.LinkedCount + " linked" : SuperuserLocale.Text( "No linked accounts" );
			Kpi( into, SuperuserLocale.Text( "Evasion risk" ), scoreVal, linkedSub, scoreTone );
		}
		else
		{
			var firstVal = head.FirstSeenTicks > 0 ? SuperuserMenuTime.Ago( head.FirstSeenTicks ) : SuperuserLocale.Text( "Never" );
			Kpi( into, SuperuserLocale.Text( "First seen" ), firstVal, head.FirstSeenTicks > 0 ? SuperuserPlayersText.Utc( head.FirstSeenTicks ) : "", "" );
		}

		if ( flagsShown )
		{
			var val = flagCount < 0 ? "..." : flagCount.ToString();
			var tone = flagCount > 0 ? "warn" : flagCount == 0 ? "ok" : "";
			var sub = flagCount == 0 ? SuperuserLocale.Text( "No flags" ) : SuperuserLocale.Text( "Recent flags" );
			Kpi( into, SuperuserLocale.Text( "Anticheat" ), val, sub, tone );
		}
		else
		{
			var seenVal = head.Online ? SuperuserLocale.Text( "Online" ) : head.LastSeenTicks > 0 ? SuperuserMenuTime.Ago( head.LastSeenTicks ) : SuperuserLocale.Text( "Never" );
			var seenSub = head.Online ? head.Ping + " ms" : head.LastSeenTicks > 0 ? SuperuserPlayersText.Utc( head.LastSeenTicks ) : "";
			Kpi( into, SuperuserLocale.Text( "Status" ), seenVal, seenSub, head.Online ? "ok" : "" );
		}
	}

	static void Kpi( Sandbox.UI.Panel into, string label, string value, string sub, string tone )
	{
		var card = into.AddChild<Sandbox.UI.Panel>( "profile-kpi" );
		card.AddChild( new Sandbox.UI.Label( label ) ).AddClass( "profile-kpi-label" );
		var val = SuperuserText.Clip( card.AddChild( new Sandbox.UI.Label( value ) ) );
		val.AddClass( "profile-kpi-value" );
		if ( tone != "" ) val.AddClass( tone );
		SuperuserText.Clip( card.AddChild( new Sandbox.UI.Label( sub ) ) ).AddClass( "profile-kpi-sub" );
	}

	/// <summary>Builds the 14-day incident column chart and horizontal breakdown bars from recent history and AC flags.</summary>
	public static void FillIncidentCard( Sandbox.UI.Panel into, List<SuperuserMenuRecord> history, List<JsonObject> flags, bool flagsShown )
	{
		into.DeleteChildren( true );
		var header = into.AddChild<Sandbox.UI.Panel>( "profile-card-head" );
		header.AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( "14-day activity" ) ) ).AddClass( "profile-card-title" );

		var today = System.DateTime.UtcNow.Date;
		var daySevere = new int[Days];
		var dayWarn = new int[Days];
		int bans = 0, kicks = 0, gags = 0, warns = 0, ac = 0;

		for ( int i = 0; history is not null && i < history.Count && i < MaxItems; i++ )
		{
			var rec = history[i];
			if ( rec.Kind == "ban" ) bans++;
			else if ( rec.Kind == "kick" ) kicks++;
			else if ( rec.Kind == "gag" ) gags++;
			else if ( rec.Kind == "warn" ) warns++;
			var bucket = DayBucket( today, rec.CreatedTicks );
			if ( bucket < 0 ) continue;
			if ( rec.Kind == "ban" || rec.Kind == "kick" ) daySevere[bucket]++;
			else dayWarn[bucket]++;
		}

		for ( int i = 0; flagsShown && flags is not null && i < flags.Count && i < MaxItems; i++ )
		{
			ac++;
			var atNode = flags[i]["at"];
			var ticks = atNode is null ? 0L : 621355968000000000L + atNode.GetValue<long>() * 10000000L;
			var bucket = DayBucket( today, ticks );
			if ( bucket >= 0 ) dayWarn[bucket]++;
		}

		var peak = 1;
		var recentTotal = 0;
		for ( int d = 0; d < Days; d++ )
		{
			var total = daySevere[d] + dayWarn[d];
			recentTotal += total;
			if ( total > peak ) peak = total;
		}
		header.AddChild( new Sandbox.UI.Label( recentTotal == 0 ? SuperuserLocale.Text( "Quiet" ) : recentTotal + " events" ) ).AddClass( "profile-card-meta" );

		var chart = into.AddChild<Sandbox.UI.Panel>( "profile-bars" );
		for ( int d = 0; d < Days; d++ )
		{
			var col = chart.AddChild<Sandbox.UI.Panel>( "profile-bar-col" );
			var date = today.AddDays( d - (Days - 1) );
			var severe = daySevere[d];
			var warn = dayWarn[d];
			var total = severe + warn;
			col.Tooltip = $"{date.Year:0000}-{date.Month:00}-{date.Day:00}: " + (total == 0 ? "no events" : total + (total == 1 ? " event" : " events"));
			var bar = col.AddChild<Sandbox.UI.Panel>( "profile-bar-fill" );
			if ( total == 0 )
			{
				bar.AddClass( "empty" );
				bar.Style.Height = Sandbox.UI.Length.Pixels( 3f );
			}
			else
			{
				var pct = Math.Clamp( (float)total / peak * 100f, 16f, 100f );
				bar.AddClass( severe > 0 ? "error" : "warn" );
				bar.Style.Height = Sandbox.UI.Length.Percent( pct );
			}
		}

		var axis = into.AddChild<Sandbox.UI.Panel>( "profile-bars-axis" );
		axis.AddChild( new Sandbox.UI.Label( "14d ago" ) );
		axis.AddChild( new Sandbox.UI.Label( "7d ago" ) );
		axis.AddChild( new Sandbox.UI.Label( "Today" ) );

		var breakdown = into.AddChild<Sandbox.UI.Panel>( "profile-breakdown" );
		var maxCat = Math.Max( 1, Math.Max( Math.Max( bans, kicks ), Math.Max( Math.Max( gags, warns ), ac ) ) );
		MeterRow( breakdown, SuperuserLocale.Text( "Bans" ), bans, maxCat, "error" );
		MeterRow( breakdown, SuperuserLocale.Text( "Kicks" ), kicks, maxCat, "error" );
		MeterRow( breakdown, SuperuserLocale.Text( "Gags" ), gags, maxCat, "warn" );
		MeterRow( breakdown, SuperuserLocale.Text( "Warnings" ), warns, maxCat, "warn" );
		if ( flagsShown ) MeterRow( breakdown, SuperuserLocale.Text( "AC Flags" ), ac, maxCat, "warn" );
	}

	static int DayBucket( System.DateTime today, long ticks )
	{
		if ( ticks <= 0 ) return -1;
		var delta = (today.Ticks - new System.DateTime( ticks, System.DateTimeKind.Utc ).Date.Ticks) / TicksPerDay;
		if ( delta < 0 || delta >= Days ) return -1;
		return (int)(Days - 1 - delta);
	}

	/// <summary>Builds a horizontal 0-100 ban-evasion risk meter with the server's alert threshold tick.</summary>
	public static void FillRiskMeter( Sandbox.UI.Panel into, int score, int alert )
	{
		into.DeleteChildren( true );
		var head = into.AddChild<Sandbox.UI.Panel>( "profile-card-head" );
		head.AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( "Ban-evasion risk" ) ) ).AddClass( "profile-card-title" );
		var tone = score >= alert ? "error" : score > 0 ? "warn" : "ok";
		var val = head.AddChild( new Sandbox.UI.Label( (score <= 100 ? score + " / 100" : score.ToString()) + " · alert " + alert ) );
		val.AddClass( "profile-card-meta" );
		val.AddClass( tone );

		var track = into.AddChild<Sandbox.UI.Panel>( "profile-meter-track" );
		track.Tooltip = "Staff are alerted at " + alert + " (Settings, Ban evasion).";
		var fill = track.AddChild<Sandbox.UI.Panel>( "profile-meter-fill " + tone );
		var clamped = Math.Clamp( score, 0, 100 );
		fill.Style.Width = Sandbox.UI.Length.Percent( clamped > 0 ? Math.Max( 3f, clamped ) : 0f );
		var mark = track.AddChild<Sandbox.UI.Panel>( "profile-meter-mark" );
		mark.Style.Left = Sandbox.UI.Length.Percent( Math.Clamp( alert, 1, 99 ) );
	}

	/// <summary>Builds a horizontal bar chart of anticheat flags grouped by check name.</summary>
	public static void FillCheckBreakdown( Sandbox.UI.Panel into, List<JsonObject> flags )
	{
		into.DeleteChildren( true );
		if ( flags is null || flags.Count == 0 )
		{
			into.AddClass( "hidden" );
			return;
		}
		into.RemoveClass( "hidden" );
		var names = new List<string>();
		var counts = new List<int>();
		for ( int i = 0; i < flags.Count && i < MaxItems; i++ )
		{
			var node = flags[i]["checkTitle"];
			var title = node is null ? "Check" : SuperuserLocale.Text( node.ToString() );
			var idx = names.IndexOf( title );
			if ( idx >= 0 ) counts[idx]++;
			else if ( names.Count < MaxCheckBars )
			{
				names.Add( title );
				counts.Add( 1 );
			}
		}
		var max = 1;
		for ( int i = 0; i < counts.Count; i++ ) if ( counts[i] > max ) max = counts[i];
		into.AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( "Flags by check" ) ) ).AddClass( "profile-card-title" );
		for ( int i = 0; i < names.Count; i++ ) MeterRow( into, names[i], counts[i], max, "warn" );
	}

	static void MeterRow( Sandbox.UI.Panel into, string label, int count, int max, string tone )
	{
		var row = into.AddChild<Sandbox.UI.Panel>( "profile-meter-row" );
		SuperuserText.Clip( row.AddChild( new Sandbox.UI.Label( label ) ) ).AddClass( "profile-meter-label" );
		var track = row.AddChild<Sandbox.UI.Panel>( "profile-meter-bar" );
		var fill = track.AddChild<Sandbox.UI.Panel>( "profile-meter-bar-fill" );
		if ( count > 0 )
		{
			fill.AddClass( tone );
			fill.Style.Width = Sandbox.UI.Length.Percent( Math.Clamp( (float)count / max * 100f, 8f, 100f ) );
		}
		else fill.Style.Width = Sandbox.UI.Length.Percent( 0f );
		var num = row.AddChild( new Sandbox.UI.Label( count.ToString() ) );
		num.AddClass( "profile-meter-count" );
		if ( count > 0 ) num.AddClass( tone );
	}
}
