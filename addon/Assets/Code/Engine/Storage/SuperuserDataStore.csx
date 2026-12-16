/// <summary>
/// Superuser's files in FileSystem.Data (the game's data folder on the host, shared with Sandbox and other addons, so
/// everything stays under superuser/). Engine failures become results, never exceptions.
/// </summary>
public sealed class SuperuserDataStore : SuperuserStore
{
	public override string Read( string path )
	{
		try
		{
			return FileSystem.Data.FileExists( path ) ? FileSystem.Data.ReadAllText( path ) ?? "" : null;
		}
		catch ( Exception )
		{
			return "";
		}
	}

	public override string Write( string path, string text )
	{
		try
		{
			var slash = path.LastIndexOf( '/' );
			if ( slash > 0 ) FileSystem.Data.CreateDirectory( path.Substring( 0, slash ) );
			FileSystem.Data.WriteAllText( path, text );
			return null;
		}
		catch ( Exception e )
		{
			return e.Message;
		}
	}

	/// <summary>Retry only the unwritten suffix of a batch. Never truncate an earlier day's entries.</summary>
	public string Append( string path, string text, long expected )
	{
		try
		{
			var bytes = Encoding.UTF8.GetBytes( text );
			var slash = path.LastIndexOf( '/' );
			if ( slash > 0 ) FileSystem.Data.CreateDirectory( path.Substring( 0, slash ) );
			var present = FileSystem.Data.FileExists( path ) ? FileSystem.Data.FileSize( path ) : 0L;
			if ( present < expected || present > expected + bytes.Length ) return $"Unexpected size for {path}.";
			var written = (int)(present - expected);
			if ( written > 0 )
			{
				var current = FileSystem.Data.ReadAllBytes( path );
				if ( !current.Slice( (int)expected ).SequenceEqual( bytes.AsSpan( 0, written ) ) ) return $"Unrecognized partial write in {path}.";
			}
			if ( written < bytes.Length )
			{
				var stream = FileSystem.Data.OpenWrite( path, FileMode.Append );
				try { stream.Write( bytes, written, bytes.Length - written ); }
				finally { stream.Dispose(); }
			}
			return FileSystem.Data.FileSize( path ) == expected + bytes.Length ? null : $"Append failed for {path}.";
		}
		catch ( Exception e ) { return path + ": " + e.Message; }
	}

	public override long Size( string path )
	{
		try
		{
			return FileSystem.Data.FileExists( path ) ? FileSystem.Data.FileSize( path ) : 0;
		}
		catch ( Exception )
		{
			return 0;
		}
	}

	public override bool Delete( string path )
	{
		try
		{
			if ( FileSystem.Data.FileExists( path ) ) FileSystem.Data.DeleteFile( path );
			return !FileSystem.Data.FileExists( path );
		}
		catch ( Exception )
		{
			return false;
		}
	}

	// During import and startup a failed listing must not look like an empty data set.
	public List<string> ListRequired( string folder, bool directories )
	{
		if ( !FileSystem.Data.DirectoryExists( folder ) ) return new List<string>();
		if ( directories ) return FileSystem.Data.FindDirectory( folder, "*", false ).ToList();
		return FileSystem.Data.FindFile( folder, "*", false ).ToList();
	}

	public override List<string> Files( string folder )
	{
		try
		{
			return ListRequired( folder, false );
		}
		catch ( Exception )
		{
			return new List<string>();
		}
	}

	public override List<string> Folders( string folder )
	{
		try
		{
			return ListRequired( folder, true );
		}
		catch ( Exception )
		{
			return new List<string>();
		}
	}

	public override bool DeleteFolder( string folder )
	{
		try
		{
			if ( FileSystem.Data.DirectoryExists( folder ) ) FileSystem.Data.DeleteDirectory( folder, true );
			return !FileSystem.Data.DirectoryExists( folder );
		}
		catch ( Exception )
		{
			return false;
		}
	}
}
