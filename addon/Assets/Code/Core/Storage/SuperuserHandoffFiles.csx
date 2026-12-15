/// <summary>
/// Which of Superuser's files a leaving host hands its successor when a player-hosted game changes host, and how the
/// successor takes them. Carried: the owners, ranks, moderation and punishment rules, player reports, the module
/// switches, every module's settings and files, the journal (confirmed changes not saved into those yet) and its mark.
/// Never carried: the audit and chat logs, backups, damaged copies, the moderation archive, screenshots, the
/// ban-evasion identities (hashes of players' addresses and machines) and the owners import file. Module files (not
/// their settings) are carried while they fit in <see cref="MaximumOptionalChars"/>; everything else carried is required.
/// </summary>
public static class SuperuserHandoffFiles
{
	/// <summary>The handoff format; a successor takes only its own.</summary>
	public const int Schema = 1;

	/// <summary>Characters of module files carried at most; past it the rest stay with the leaving host.</summary>
	public const int MaximumOptionalChars = 4194304;

	/// <summary>Files carried at most.</summary>
	public const int MaximumFiles = 8192;

	/// <summary>Players who hosted the game before (its owners while it runs) carried at most.</summary>
	public const int MaximumHosts = 16;

	/// <summary>Characters of comma-separated host Steam IDs accepted at most.</summary>
	public const int MaximumHostsTextLength = 512;

	const string Documents = "owners,ranks,moderation,punishment,modules,reports,journal-mark";
	const string ShardedKinds = "ranks,moderation";
	const string Prefix = "superuser/";

	/// <summary>Whether a data path is part of what a leaving host hands over.</summary>
	public static bool IsCarried( string path )
	{
		if ( path is null || !path.StartsWith( Prefix ) || !path.EndsWith( ".json" ) || path.Contains( ".." ) || path.Contains( "\\" ) ) return false;
		var rest = path.Substring( Prefix.Length );
		var slash = rest.IndexOf( '/' );
		if ( slash < 0 )
		{
			foreach ( var kind in Documents.Split( ',' ) )
				if ( rest == kind + ".a.json" || rest == kind + ".b.json" ) return true;
			return false;
		}

		var folder = rest.Substring( 0, slash );
		var inside = rest.Substring( slash + 1 );
		if ( inside == "" ) return false;
		if ( folder == "modules" )
		{
			var sub = inside.IndexOf( '/' );
			if ( sub <= 0 || sub != inside.LastIndexOf( '/' ) ) return false;
			var module = inside.Substring( 0, sub );
			var file = inside.Substring( sub + 1 );
			if ( !file.EndsWith( ".a.json" ) && !file.EndsWith( ".b.json" ) ) return false;
			return SuperuserKey.IsValid( module ) && SuperuserKey.IsValid( file.Substring( 0, file.Length - 7 ) );
		}

		if ( inside.IndexOf( '/' ) >= 0 || inside.StartsWith( "." ) || inside == ".json" ) return false;
		if ( folder == "journal" ) return true;
		foreach ( var kind in ShardedKinds.Split( ',' ) )
			if ( folder == kind ) return true;
		return false;
	}

	/// <summary>Whether a carried path is a module's own file (left behind when module files pass their share), not its settings.</summary>
	public static bool IsOptional( string path )
	{
		if ( !IsCarried( path ) || !path.StartsWith( SuperuserSettingsFiles.Folder + "/" ) ) return false;
		var name = path.Substring( path.LastIndexOf( '/' ) + 1 );
		return !name.StartsWith( "settings." );
	}

	/// <summary>The players who hosted the game before, comma separated, as the handoff carries them.</summary>
	public static string HostsText( List<string> hosts ) => hosts is null ? "" : string.Join( ",", hosts );

	/// <summary>
	/// Takes what the previous host handed over into <c>store</c> (empty) and <c>hosts</c>: null when it can be used, else
	/// why not. Every part is checked before anything is taken.
	/// </summary>
	public static string Receive( int schema, bool complete, string hostsText, int leftOut, Dictionary<string, string> files, SuperuserSessionStore store, List<string> hosts )
	{
		if ( store is null || hosts is null ) throw new Exception( "A store and a host list are required." );
		if ( schema != Schema ) return $"it was made by a Superuser with another handoff format ({schema}, this one reads {Schema})";
		if ( !complete ) return "the previous host's Superuser hadn't finished loading, or its data didn't fit in the handoff";
		if ( leftOut < 0 || leftOut > MaximumFiles ) return $"it reported {leftOut} left-out files";
		if ( files is null ) return "it held no files";
		if ( files.Count > MaximumFiles ) return $"it held {files.Count} files, more than {MaximumFiles}";
		var text = hostsText ?? "";
		if ( text.Length > MaximumHostsTextLength ) return $"its host list was {text.Length} characters, more than {MaximumHostsTextLength}";
		var ids = new List<string>();
		foreach ( var id in text.Split( ',' ) )
		{
			if ( id == "" || ids.Contains( id ) ) continue;
			if ( !SuperuserSteamId.IsValid( id ) ) return $"'{id}' isn't a Steam ID";
			if ( ids.Count >= MaximumHosts ) return $"it named more than {MaximumHosts} earlier hosts";
			ids.Add( id );
		}

		foreach ( var path in files.Keys )
			if ( !IsCarried( path ) || files[path] is null ) return $"it held a file Superuser doesn't hand over ({path})";
		foreach ( var path in files.Keys )
		{
			var failed = store.Write( path, files[path] );
			if ( failed is not null ) return $"{path} couldn't be kept: {failed}";
		}

		hosts.AddRange( ids );
		return null;
	}
}
