/// <summary>The audit log as stored on the host, for the Logs section's retention and export controls (owners). Plain data.</summary>
public sealed class SuperuserMenuAuditStore
{
	/// <summary>Days of audit kept; older day files are deleted at the daily cleanup.</summary>
	public int RetentionDays { get; set; } = 90;

	/// <summary>The range the host accepts.</summary>
	public int MinimumDays { get; set; } = 1;
	public int MaximumDays { get; set; } = 3650;

	/// <summary>The oldest entry kept (UTC ticks; 0: none).</summary>
	public long OldestTicks { get; set; }

	/// <summary>Size of the kept audit files, in bytes.</summary>
	public long Bytes { get; set; }

	/// <summary>Where the last export went on the host ("superuser/exports/audit-2026-12-05.json"); "" for none yet.</summary>
	public string LastExport { get; set; } = "";
}
