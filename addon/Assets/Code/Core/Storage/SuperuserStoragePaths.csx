/// <summary>Where Superuser keeps its files in FileSystem.Data.</summary>
public static class SuperuserStoragePaths
{
	public const string Root = "superuser";

	/// <summary>
	/// Where a host owner writes an owner list by hand (the owners envelope, see <see cref="SuperuserOwnersFormat"/>).
	/// On start its owners are added to the A/B copies (superuser/owners.a.json, .b.json) and the file is removed, so a
	/// crash mid-write never costs the owner list.
	/// </summary>
	public const string OwnersImport = "superuser/owners.json";

	/// <summary>Part <c>part</c> of the day's audit log (UTC day): superuser/audit/2026-12-05.json, then 2026-12-05.1.json, ...</summary>
	public static string AuditDay( long utcSeconds, int part ) => DayFile( "audit", utcSeconds, part );

	/// <summary>Part <c>part</c> of the day's chat log: superuser/chat/2026-12-05.json, then 2026-12-05.1.json, ...</summary>
	public static string ChatDay( long utcSeconds, int part ) => DayFile( "chat", utcSeconds, part );

	/// <summary>
	/// Part <c>part</c> of the moderation archive written before the moderation is saved as generation <c>generation</c>,
	/// holding the records that save prunes (<see cref="SuperuserModerationLedger.PendingPruned"/>, in the moderation
	/// format, read with <see cref="SuperuserModerationArchiveReader"/>), each part at most a shard's size:
	/// superuser/moderation-archive/2026-12-05.g42.json, then 2026-12-05.g42.1.json, ... New files for each pruning save,
	/// never appended to: until the moderation at that generation is saved, every record in them is still in its last
	/// saved copy, so a crash while writing them loses nothing; retrying the same save may write them again whole.
	/// </summary>
	public static string ModerationArchive( long utcSeconds, long generation, int part )
	{
		if ( generation < 0 || part < 0 ) throw new Exception( "A generation and a part can't be negative." );
		var suffix = part == 0 ? "" : "." + part;
		return $"{Root}/moderation-archive/{SuperuserUtc.Day( utcSeconds )}.g{generation}{suffix}.json";
	}

	static string DayFile( string folder, long utcSeconds, int part )
	{
		if ( part < 0 || part >= SuperuserAuditFormat.MaximumPartsPerDay ) throw new Exception( $"A day has parts 0-{SuperuserAuditFormat.MaximumPartsPerDay - 1}." );
		var suffix = part == 0 ? "" : "." + part;
		return $"{Root}/{folder}/{SuperuserUtc.Day( utcSeconds )}{suffix}.json";
	}
}
