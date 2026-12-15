/// <summary>
/// The Logs section's tables: their columns, and a log line as a table row (pooled rows, cells set in place). Audit:
/// time, actor, command, target, details, outcome (its word in its colour). Events: time, player, what happened,
/// target. Times are UTC, exact on hover; players show their avatar, their Steam ID on hover.
/// </summary>
public static class SuperuserLogsRows
{
	const int Cells = 6;

	public static void AuditColumns( SuperuserTable table )
	{
		table.AddColumn( SuperuserLocale.Text( "Time (UTC)" ), 104f, false, false );
		table.AddPlayerColumn( SuperuserLocale.Text( "Actor" ), 150f, false );
		table.AddColumn( SuperuserLocale.Text( "Command" ), 88f, false, false );
		table.AddPlayerColumn( SuperuserLocale.Text( "Target" ), 150f, false );
		table.AddColumn( SuperuserLocale.Text( "Details" ), 0f, false, false );
		table.AddColumn( SuperuserLocale.Text( "Outcome" ), 96f, false, false );
		table.Empty = SuperuserLocale.Text( "Loading…" );
	}

	public static void EventColumns( SuperuserTable table )
	{
		table.AddColumn( SuperuserLocale.Text( "Time (UTC)" ), 104f, false, false );
		table.AddPlayerColumn( SuperuserLocale.Text( "Player" ), 170f, false );
		table.AddColumn( SuperuserLocale.Text( "What happened" ), 0f, false, false );
		table.AddPlayerColumn( SuperuserLocale.Text( "Target" ), 170f, false );
		table.Empty = SuperuserLocale.Text( "Loading…" );
	}

	/// <summary>A row with room for either table's cells.</summary>
	public static SuperuserTableRow NewRow()
	{
		var row = new SuperuserTableRow();
		for ( int c = 0; c < Cells; c++ )
		{
			row.Cells.Add( "" );
			row.SteamIds.Add( "" );
			row.Tones.Add( "" );
			row.Tips.Add( "" );
		}
		return row;
	}

	public static void Audit( SuperuserTableRow row, SuperuserMenuLogEntry entry, long nowTicks )
	{
		row.Key = entry.Id;
		Set( row, 0, SuperuserLogsTime.Clock( entry.AtTicks, nowTicks ), "", "", SuperuserLogsTime.Exact( entry.AtTicks ) );
		Set( row, 1, Actor( entry ), entry.ActorSteamId, "", entry.ActorSteamId );
		var cmdTip = "/" + entry.Command + (entry.Text != "" ? " " + entry.Text : "");
		if ( entry.Command == "screenshot" || entry.Command == "screenshots" ) cmdTip += "\nDouble-click row to open screenshot";
		Set( row, 2, entry.Command, "", "", cmdTip );
		Set( row, 3, Target( entry ), entry.TargetSteamId, "", entry.TargetSteamId );
		// Details are often longer than their column: the whole line on hover
		var details = entry.Message != "" && entry.Text != "" ? entry.Text + ": " + entry.Message : entry.Text + entry.Message;
		Set( row, 4, details, "", "", details );
		Set( row, 5, SuperuserLogsOutcome.Word( entry.Outcome ), "", SuperuserLogsOutcome.Tone( entry.Outcome ), SuperuserLogsOutcome.Tip( entry.Outcome ) );
	}

	public static void Event( SuperuserTableRow row, SuperuserMenuLogEntry entry, long nowTicks )
	{
		row.Key = entry.Id;
		var player = entry.TargetSteamId != "";
		var what = !player && entry.TargetName != "" ? entry.Text + ": " + entry.TargetName : entry.Text;
		Set( row, 0, SuperuserLogsTime.Clock( entry.AtTicks, nowTicks ), "", "", SuperuserLogsTime.Exact( entry.AtTicks ) );
		Set( row, 1, Actor( entry ), entry.ActorSteamId, "", entry.ActorSteamId );
		Set( row, 2, what, "", "", "" );
		Set( row, 3, player ? Target( entry ) : "", entry.TargetSteamId, "", entry.TargetSteamId );
		Set( row, 4, "", "", "", "" );
		Set( row, 5, "", "", "", "" );
	}

	static void Set( SuperuserTableRow row, int column, string text, string steamId, string tone, string tip )
	{
		row.Cells[column] = text;
		row.SteamIds[column] = steamId;
		row.Tones[column] = tone;
		row.Tips[column] = tip;
	}

	static string Actor( SuperuserMenuLogEntry entry )
		=> entry.ActorName != "" ? entry.ActorName : entry.ActorSteamId != "" ? SuperuserLocale.Text( "Unknown player" ) : SuperuserLocale.Text( "Server" );

	// A player the server never saw has no name: said so, the Steam ID on hover (never a bare 17-digit number)
	static string Target( SuperuserMenuLogEntry entry )
		=> entry.TargetName != "" ? entry.TargetName : entry.TargetSteamId != "" ? SuperuserLocale.Text( "Unknown player" ) : "";

	/// <summary>A log's tab title.</summary>
	public static string KindTitle( string kind )
	{
		switch ( kind )
		{
			case "audit": return SuperuserLocale.Text( "Audit" );
			case "connections": return SuperuserLocale.Text( "Connections" );
			case "kills": return SuperuserLocale.Text( "Kills" );
			case "spawns": return SuperuserLocale.Text( "Spawns" );
			case "tools": return SuperuserLocale.Text( "Tools" );
		}
		return kind;
	}

	/// <summary>The whole line in words, for under the table.</summary>
	public static string Whole( SuperuserMenuLogEntry entry, bool audit )
	{
		var when = SuperuserLogsTime.Exact( entry.AtTicks ) + ". ";
		var target = Target( entry );
		if ( !audit ) return when + Actor( entry ) + " " + entry.Text + (target != "" ? ": " + target : "") + ".";
		var text = when + Actor( entry ) + " ran /" + entry.Command + (entry.Text != "" ? " " + entry.Text : "")
			+ (target != "" ? " on " + target : "") + ". " + SuperuserLogsOutcome.Word( entry.Outcome ) + ".";
		if ( entry.Message != "" ) text += " Reply: " + entry.Message;
		if ( entry.Outcome == "" ) text += " " + SuperuserLogsOutcome.Tip( entry.Outcome );
		return text + " Request " + entry.Id + ".";
	}
}
