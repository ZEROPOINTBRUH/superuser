/// <summary>A store in memory for tests. <see cref="CutWrites"/> keeps only half of each write and reports failure, like a process killed mid-write.</summary>
public sealed class SuperuserMemoryStore : SuperuserStore
{
	Dictionary<string, string> _files = new Dictionary<string, string>();

	public bool CutWrites { get; set; }

	/// <summary>Writes to paths starting with this fail (a disk refusing one file); "" for none.</summary>
	public string RefusePrefix { get; set; } = "";

	/// <summary>Deleting this path fails (a file held open by another program); "" for none.</summary>
	public string RefuseDelete { get; set; } = "";

	/// <summary>Listing this folder gives nothing, as a listing cut short before its files would; "" for none.</summary>
	public string HiddenFolder { get; set; } = "";

	public override string Read( string path ) => _files.ContainsKey( path ) ? _files[path] : null;

	/// <summary>Every path written, in order (cleared by the test as it likes).</summary>
	public List<string> Written { get; private set; } = new List<string>();

	public override string Write( string path, string text )
	{
		Written.Add( path );
		if ( RefusePrefix != "" && path.StartsWith( RefusePrefix ) ) return "Refused.";
		if ( !CutWrites )
		{
			_files[path] = text;
			return null;
		}

		_files[path] = text.Substring( 0, text.Length / 2 );
		return "The write was cut short.";
	}

	public override bool Delete( string path )
	{
		if ( path == RefuseDelete ) return !_files.ContainsKey( path );
		_files.Remove( path );
		return true;
	}

	public override List<string> Files( string folder )
	{
		var names = new List<string>();
		if ( folder == HiddenFolder ) return names;
		foreach ( var path in _files.Keys )
			if ( path.StartsWith( folder + "/" ) && path.IndexOf( '/', folder.Length + 1 ) < 0 ) names.Add( path.Substring( folder.Length + 1 ) );
		return names;
	}

	public override List<string> Folders( string folder )
	{
		var names = new List<string>();
		foreach ( var path in _files.Keys )
		{
			if ( !path.StartsWith( folder + "/" ) ) continue;
			var end = path.IndexOf( '/', folder.Length + 1 );
			if ( end < 0 ) continue;
			var name = path.Substring( folder.Length + 1, end - folder.Length - 1 );
			if ( !names.Contains( name ) ) names.Add( name );
		}

		return names;
	}

	public override bool DeleteFolder( string folder )
	{
		foreach ( var path in _files.Keys.ToList() )
			if ( path.StartsWith( folder + "/" ) ) _files.Remove( path );
		return true;
	}

	/// <summary>Overwrites a file as damage would (no checks).</summary>
	public void Damage( string path, string text ) => _files[path] = text;
}
