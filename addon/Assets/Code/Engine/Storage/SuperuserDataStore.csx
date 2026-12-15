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

	public override List<string> Files( string folder )
	{
		try
		{
			return FileSystem.Data.DirectoryExists( folder ) ? FileSystem.Data.FindFile( folder, "*", false ).ToList() : new List<string>();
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
			return FileSystem.Data.DirectoryExists( folder ) ? FileSystem.Data.FindDirectory( folder, "*", false ).ToList() : new List<string>();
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
