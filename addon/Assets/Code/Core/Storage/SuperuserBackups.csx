/// <summary>
/// Daily backups (superuser/backups/2026-12-05/ranks.json: a document as loaded or saved that day), kept for
/// <see cref="KeptDays"/> days and tried, newest first, when both A/B copies are damaged. A damaged copy is kept in
/// superuser/damaged/ before a save can overwrite it, so nothing is lost for whoever repairs it.
/// </summary>
public static class SuperuserBackups
{
	public const int KeptDays = 14;
	public const int KeptDamaged = 20;
	/// <summary>Damaged copies a module may keep (its own folder, so they never push out Superuser's own).</summary>
	public const int KeptModuleDamaged = 32;

	/// <summary>Folder entries looked at when listing, so a folder someone filled by hand can't stall a frame.</summary>
	public const int MaximumListed = 512;

	public const string Folder = "superuser/backups";
	public const string DamagedFolder = "superuser/damaged";

	public static string Path( string day, string name ) => $"{Folder}/{day}/{name}.json";

	/// <summary>Writes the day's backup of a document unless it exists. Null when written or already there, else why not.</summary>
	public static string Write( SuperuserStore store, string day, string name, string text )
	{
		if ( store.Files( $"{Folder}/{day}" ).Contains( name + ".json" ) ) return null;
		return store.Write( Path( day, name ), text );
	}

	/// <summary>The days that have backups, newest first.</summary>
	public static List<string> Days( SuperuserStore store )
	{
		var folders = store.Folders( Folder );
		var days = new List<string>();
		for ( var i = 0; i < folders.Count && i < MaximumListed; i++ )
			if ( IsDay( folders[i] ) ) days.Add( folders[i] );
		days.Sort( ( a, b ) => string.CompareOrdinal( b, a ) );
		return days;
	}

	/// <summary>Removes backups past the newest <see cref="KeptDays"/> days. Null when done, else what couldn't be removed.</summary>
	public static string Prune( SuperuserStore store )
	{
		var days = Days( store );
		for ( var i = KeptDays; i < days.Count; i++ )
			if ( !store.DeleteFolder( $"{Folder}/{days[i]}" ) ) return $"Couldn't remove the old backup {Folder}/{days[i]}.";
		return null;
	}

	/// <summary>
	/// Keeps a damaged copy's text as superuser/damaged/&lt;unix time&gt;-&lt;name&gt;.&lt;copy&gt;.json and drops the
	/// oldest past <see cref="KeptDamaged"/>. Null when kept, else why not.
	/// </summary>
	public static string KeepDamaged( SuperuserStore store, string name, string copy, string text, long now )
	{
		if ( string.IsNullOrEmpty( text ) ) return null;
		var failed = store.Write( $"{DamagedFolder}/{now}-{name}.{copy}.json", text );
		if ( failed is not null ) return failed;

		var files = store.Files( DamagedFolder ).Take( MaximumListed ).ToList();
		files.Sort( ( a, b ) => string.CompareOrdinal( b, a ) );
		for ( var i = KeptDamaged; i < files.Count; i++ ) store.Delete( $"{DamagedFolder}/{files[i]}" );
		return null;
	}

	/// <summary>
	/// Keeps the text of a module file its module can't read as
	/// superuser/damaged/modules/&lt;module&gt;/&lt;unix time&gt;-&lt;name&gt;.json and drops that module's oldest past
	/// <see cref="KeptModuleDamaged"/> (never anything outside its folder). Null when kept, else why not.
	/// </summary>
	public static string KeepModuleDamaged( SuperuserStore store, string module, string name, string text, long now )
	{
		if ( string.IsNullOrEmpty( text ) ) return "Nothing to keep.";
		var folder = $"{DamagedFolder}/modules/{module}";
		var failed = store.Write( $"{folder}/{now}-{name}.json", text );
		if ( failed is not null ) return failed;

		var files = store.Files( folder ).Take( MaximumListed ).ToList();
		files.Sort( ( a, b ) => string.CompareOrdinal( b, a ) );
		for ( var i = KeptModuleDamaged; i < files.Count; i++ ) store.Delete( $"{folder}/{files[i]}" );
		return null;
	}

	/// <summary>True for a yyyy-MM-dd folder name.</summary>
	public static bool IsDay( string text )
	{
		if ( text is null || text.Length != 10 ) return false;
		for ( var i = 0; i < 10; i++ )
		{
			var dash = i == 4 || i == 7;
			if ( dash != (text[i] == '-') ) return false;
			if ( !dash && (text[i] < '0' || text[i] > '9') ) return false;
		}

		return true;
	}
}
