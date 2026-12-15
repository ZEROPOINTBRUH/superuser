/// <summary>A player's report about another player, for staff. Times are UTC Unix seconds.</summary>
public sealed class SuperuserReport
{
	public string Id { get; private set; }
	public string Reporter { get; private set; }
	public string Target { get; private set; }
	public string Text { get; private set; }
	public long Created { get; private set; }
	public SuperuserReportState State { get; private set; }

	/// <summary>Staff Steam ID (or the console) that closed it; empty while open.</summary>
	public string ClosedBy { get; private set; }
	public long Closed { get; private set; }

	public SuperuserReport( string id, string reporter, string target, string text, long created )
	{
		Id = id;
		Reporter = reporter;
		Target = target;
		Text = text;
		Created = created;
		State = SuperuserReportState.Open;
		ClosedBy = "";
	}

	public bool IsOpen => State == SuperuserReportState.Open;

	/// <summary>The first characters of the id, shown to players and staff.</summary>
	public string ShortId => Id.Length > SuperuserModerationRecord.ShortIdLength ? Id.Substring( 0, SuperuserModerationRecord.ShortIdLength ) : Id;

	/// <summary>Null when well formed, else what is wrong.</summary>
	public string Problem()
	{
		if ( !SuperuserModerationRecord.IsId( Id ) ) return "The report id is missing or malformed.";
		if ( !SuperuserSteamId.IsValid( Reporter ) || !SuperuserSteamId.IsValid( Target ) ) return "Reporter and target must be valid Steam IDs.";
		if ( Reporter == Target ) return "Players can't report themselves.";
		if ( !SuperuserModerationRecord.IsReason( Text ) ) return $"Say what happened in 1-{SuperuserModerationRecord.MaximumReasonLength} characters.";
		if ( Created <= 0 || Created > SuperuserUtc.MaximumSeconds ) return "The report time is out of range.";
		if ( IsOpen ) return Closed == 0 && ClosedBy == "" ? null : "An open report can't have been closed by anyone.";
		if ( ClosedBy != SuperuserRankResolver.Console && !SuperuserSteamId.IsValid( ClosedBy ) ) return "Whoever closed it isn't a valid Steam ID.";
		return Closed >= Created && Closed <= SuperuserUtc.MaximumSeconds ? null : "The closing time is out of range.";
	}

	/// <summary>
	/// Marks it handled or dismissed; a clock that stepped back can't put the close before the report. Throws when it
	/// is already closed, the state is Open, or the staff member is invalid.
	/// </summary>
	public void Close( string staff, SuperuserReportState state, long now )
	{
		if ( !IsOpen || state == SuperuserReportState.Open ) throw new Exception( "Only an open report can be closed, as handled or dismissed." );
		if ( staff != SuperuserRankResolver.Console && !SuperuserSteamId.IsValid( staff ) ) throw new Exception( "Whoever closes it must be a valid Steam ID or the console." );
		State = state;
		ClosedBy = staff;
		Closed = Math.Max( now, Created );
	}
}
