/// <summary>
/// Day files split into numbered parts (superuser/audit/2026-12-05, then 2026-12-05.1, ...), each kept as A/B copies
/// like every document (2026-12-05.a.json, 2026-12-05.b.json).
/// </summary>
public static class SuperuserDayParts
{
	/// <summary>Folder entries looked at when finding a day's last part (old days are pruned, see <see cref="Prune"/>).</summary>
	public const int MaximumListed = 20000;

	/// <summary>Files <see cref="Prune"/> deletes per call, so a backlog of old days goes over several calls.</summary>
	public const int MaximumPrunedPerCall = 200;

	/// <summary>A day file's A/B base path from its plain path: superuser/audit/2026-12-05.1.json → superuser/audit/2026-12-05.1.</summary>
	public static string Base( string path ) => path.Substring( 0, path.Length - ".json".Length );

	/// <summary>The folder of a data path: superuser/audit/2026-12-05.json → superuser/audit.</summary>
	public static string Folder( string path ) => path.Substring( 0, path.LastIndexOf( '/' ) );

	/// <summary>The highest part of <c>day</c> that has a copy in <c>folder</c>; -1 when the day has none.</summary>
	public static int LastPart( SuperuserStore store, string folder, string day )
	{
		var last = -1;
		var files = store.Files( folder );
		for ( var i = 0; i < files.Count && i < MaximumListed; i++ )
			last = Math.Max( last, PartOf( files[i], day ) );
		return last;
	}

	/// <summary>
	/// Deletes the files in <c>folder</c> of days before <c>oldestKept</c> (yyyy-MM-dd), at most
	/// <see cref="MaximumPrunedPerCall"/> a call, but never one of the newest <c>keptDays</c> days present (a clock set
	/// far ahead can't delete the whole log). Null when done or nothing failed, else what couldn't be removed.
	/// </summary>
	public static string Prune( SuperuserStore store, string folder, string oldestKept, int keptDays )
	{
		var files = store.Files( folder );
		var days = new List<string>();
		for ( var i = 0; i < files.Count && i < MaximumListed; i++ )
		{
			var day = DayOf( files[i] );
			if ( day is not null && !days.Contains( day ) ) days.Add( day );
		}

		days.Sort( ( a, b ) => string.CompareOrdinal( b, a ) );
		// Days before the newest keptDays present and before the date cutoff go; a listing cut short may miss the newest
		// days, so then the date cutoff alone decides and pruning never stalls
		var cutoff = oldestKept;
		if ( files.Count <= MaximumListed )
		{
			if ( days.Count <= keptDays ) return null;
			if ( string.CompareOrdinal( days[keptDays - 1], cutoff ) < 0 ) cutoff = days[keptDays - 1];
		}

		var deleted = 0;
		for ( var i = 0; i < files.Count && i < MaximumListed && deleted < MaximumPrunedPerCall; i++ )
		{
			var day = DayOf( files[i] );
			if ( day is null || string.CompareOrdinal( day, cutoff ) >= 0 ) continue;
			if ( !store.Delete( $"{folder}/{files[i]}" ) ) return $"Couldn't remove the old {folder}/{files[i]}.";
			deleted++;
		}

		return null;
	}

	// 2026-12-05.3.a.json → 2026-12-05; null for a name that doesn't start with a day
	static string DayOf( string name )
	{
		if ( name.Length < 10 ) return null;
		var day = name.Substring( 0, 10 );
		return SuperuserBackups.IsDay( day ) ? day : null;
	}

	// 2026-12-05.a.json → 0, 2026-12-05.12.b.json → 12, anything else → -1
	static int PartOf( string name, string day )
	{
		if ( !name.StartsWith( day ) || !(name.EndsWith( ".a.json" ) || name.EndsWith( ".b.json" )) ) return -1;
		var middle = name.Substring( day.Length, name.Length - day.Length - ".a.json".Length );
		if ( middle == "" ) return 0;
		if ( middle.Length < 2 || middle.Length > 4 || middle[0] != '.' || middle[1] == '0' ) return -1;
		var part = 0;
		for ( var i = 1; i < middle.Length; i++ )
		{
			if ( middle[i] < '0' || middle[i] > '9' ) return -1;
			part = part * 10 + (middle[i] - '0');
		}

		return part < SuperuserAuditFormat.MaximumPartsPerDay ? part : -1;
	}
}
