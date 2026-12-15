/// <summary>
/// Superuser's files in memory, for a host that took over a player-hosted game: what the previous host handed over
/// (<see cref="SuperuserHandoffFiles.Receive"/>), then read and written here for the rest of the game and never written
/// to this machine's disk (its own Superuser data stays as it was). Bounded: past <see cref="MaximumChars"/> characters
/// or <see cref="MaximumFiles"/> files a write fails, as a full disk would.
/// </summary>
public sealed class SuperuserSessionStore : SuperuserStore
{
	public const long MaximumChars = 67108864;
	public const int MaximumFiles = 16384;

	Dictionary<string, string> _files = new Dictionary<string, string>();
	long _chars;

	/// <summary>Files kept.</summary>
	public int Count => _files.Count;

	/// <summary>Every path kept (a copy).</summary>
	public List<string> Paths() => _files.Keys.ToList();

	public override string Read( string path ) => path is not null && _files.ContainsKey( path ) ? _files[path] : null;

	public override long Size( string path ) => path is not null && _files.ContainsKey( path ) ? _files[path].Length : 0;

	public override string Write( string path, string text )
	{
		if ( path is null || text is null ) return "A path and a text are required.";
		var had = _files.ContainsKey( path );
		var chars = _chars - (had ? _files[path].Length : 0) + text.Length;
		if ( chars > MaximumChars || (!had && _files.Count >= MaximumFiles) )
			return "this game's Superuser data is kept in memory since this machine took over as host, and that memory is full";
		_files[path] = text;
		_chars = chars;
		return null;
	}

	public override bool Delete( string path )
	{
		if ( path is null || !_files.ContainsKey( path ) ) return true;
		_chars -= _files[path].Length;
		_files.Remove( path );
		return true;
	}

	public override List<string> Files( string folder )
	{
		var names = new List<string>();
		if ( folder is null ) return names;
		var prefix = folder + "/";
		foreach ( var path in _files.Keys )
			if ( path.StartsWith( prefix ) && path.IndexOf( '/', prefix.Length ) < 0 ) names.Add( path.Substring( prefix.Length ) );
		return names;
	}

	public override List<string> Folders( string folder )
	{
		var names = new List<string>();
		if ( folder is null ) return names;
		var prefix = folder + "/";
		foreach ( var path in _files.Keys )
		{
			if ( !path.StartsWith( prefix ) ) continue;
			var end = path.IndexOf( '/', prefix.Length );
			if ( end < 0 ) continue;
			var name = path.Substring( prefix.Length, end - prefix.Length );
			if ( !names.Contains( name ) ) names.Add( name );
		}

		return names;
	}

	public override bool DeleteFolder( string folder )
	{
		if ( folder is null ) return false;
		var prefix = folder + "/";
		foreach ( var path in _files.Keys.ToList() )
			if ( path.StartsWith( prefix ) ) Delete( path );
		return true;
	}
}
