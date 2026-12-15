/// <summary>
/// What is left of a pruned record that still counts: toward its template's ladder (an unlifted record made from a
/// template, inside the template's forget window) or toward warning points (a warning inside the expiry window). The
/// ledger keeps these, saved with it, so pruning never resets a ladder or a player's points.
/// </summary>
public sealed class SuperuserModerationTally
{
	/// <summary>Unique among the ledger's tallies: the pruned record's id (made unique by the ledger when taken).</summary>
	public string Id { get; private set; }

	public string Target { get; private set; }

	/// <summary>The template the record was made from; empty for a warning typed by hand.</summary>
	public string Template { get; private set; }

	/// <summary>The warning's points; 0 for other records.</summary>
	public int Points { get; private set; }

	public long Created { get; private set; }

	public SuperuserModerationTally( string id, string target, string template, int points, long created )
	{
		Id = id ?? "";
		Target = target;
		Template = template ?? "";
		Points = points;
		Created = created;
	}

	/// <summary>Null when well formed, else what is wrong (for tallies read from storage).</summary>
	public string Problem()
	{
		if ( !SuperuserModerationRecord.IsId( Id ) ) return "The tally id is missing or malformed.";
		if ( !SuperuserSteamId.IsValid( Target ) ) return "The target isn't a valid Steam ID.";
		if ( Template != "" && !SuperuserKey.IsValid( Template ) ) return "The template isn't a lowercase key.";
		if ( Points < 0 || Points > SuperuserModerationRecord.MaximumPoints ) return $"Points must be 0-{SuperuserModerationRecord.MaximumPoints}.";
		if ( Template == "" && Points == 0 ) return "A tally counts toward a template or carries points.";
		if ( Created <= 0 || Created > SuperuserUtc.MaximumSeconds ) return "The creation time is out of range.";
		return null;
	}
}
