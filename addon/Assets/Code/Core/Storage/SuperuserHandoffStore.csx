/// <summary>
/// The host's store with what it would hand a successor: every file <see cref="SuperuserHandoffFiles.IsCarried"/> names,
/// as last read or written here (so the same state a restart would load: the documents plus the journal), kept in
/// <see cref="Carried"/> as reads and writes happen. Nothing is copied when the game changes host: the handoff carries
/// this map as it is. Off (<c>carrying</c> false, on a dedicated server, which never hands over) it only passes through.
/// </summary>
public sealed class SuperuserHandoffStore : SuperuserStore
{
	SuperuserStore _inner;
	bool _carrying;
	int _optionalChars;
	HashSet<string> _leftOut = new HashSet<string>();

	public SuperuserHandoffStore( SuperuserStore inner, bool carrying )
	{
		if ( inner is null ) throw new Exception( "A store to wrap is required." );
		_inner = inner;
		_carrying = carrying;
	}

	/// <summary>Carried files by data path (the live map the handoff sends; never null).</summary>
	public Dictionary<string, string> Carried { get; private set; } = new Dictionary<string, string>();

	/// <summary>Module files left out because module files passed their share (or the file cap).</summary>
	public int LeftOut => _leftOut.Count;

	/// <summary>False once a required file couldn't be carried (past <see cref="SuperuserHandoffFiles.MaximumFiles"/>): the handoff would be partial.</summary>
	public bool IsComplete { get; private set; } = true;

	/// <summary>Whether this store keeps what it would hand over.</summary>
	public bool IsCarrying => _carrying;

	/// <summary>Cut over in place so cached module readers and the host handoff still share one store.</summary>
	public void SwitchTo( SuperuserStore converted )
	{
		_inner = converted;
	}

	public override string Read( string path )
	{
		var text = _inner.Read( path );
		if ( _carrying && text is not null ) Keep( path, text, false );
		return text;
	}

	public override string Write( string path, string text )
	{
		var failed = _inner.Write( path, text );
		if ( _carrying && failed is null && text is not null ) Keep( path, text, true );
		return failed;
	}

	public override long Size( string path ) => _inner.Size( path );

	public override bool Delete( string path )
	{
		var done = _inner.Delete( path );
		if ( !_carrying || !done || path is null ) return done;
		Forget( path );
		var other = OtherCopy( path );
		if ( other is null || !Carried.ContainsKey( other ) ) _leftOut.Remove( LogicalFile( path ) );
		return done;
	}

	public override List<string> Files( string folder ) => _inner.Files( folder );

	public override List<string> Folders( string folder ) => _inner.Folders( folder );

	public override bool DeleteFolder( string folder )
	{
		var done = _inner.DeleteFolder( folder );
		if ( !_carrying || !done || folder is null ) return done;
		var prefix = folder + "/";
		foreach ( var path in Carried.Keys.ToList() )
			if ( path.StartsWith( prefix ) ) Forget( path );
		foreach ( var path in _leftOut.ToList() )
			if ( path.StartsWith( prefix ) ) _leftOut.Remove( path );
		return done;
	}

	void Keep( string path, string text, bool written )
	{
		if ( !SuperuserHandoffFiles.IsCarried( path ) ) return;
		if ( SuperuserHandoffFiles.IsOptional( path ) )
		{
			var key = LogicalFile( path );
			var other = OtherCopy( path );
			if ( written && other is not null ) Forget( other );
			if ( !written && _leftOut.Contains( key ) )
			{
				Forget( path );
				if ( other is not null ) Forget( other );
				return;
			}

			var had = Carried.ContainsKey( path );
			var old = had ? Carried[path].Length : 0;
			var chars = _optionalChars - old + text.Length;
			if ( chars > SuperuserHandoffFiles.MaximumOptionalChars || (!had && Carried.Count >= SuperuserHandoffFiles.MaximumFiles) )
			{
				Forget( path );
				if ( other is not null ) Forget( other );
				if ( _leftOut.Count < SuperuserHandoffFiles.MaximumFiles ) _leftOut.Add( key );
				return;
			}

			_optionalChars = chars;
			_leftOut.Remove( key );
			Carried[path] = text;
			return;
		}

		if ( !Carried.ContainsKey( path ) && Carried.Count >= SuperuserHandoffFiles.MaximumFiles )
		{
			IsComplete = false;
			return;
		}

		Carried[path] = text;
	}

	void Forget( string path )
	{
		if ( !Carried.ContainsKey( path ) ) return;
		if ( SuperuserHandoffFiles.IsOptional( path ) ) _optionalChars -= Carried[path].Length;
		Carried.Remove( path );
	}

	static string OtherCopy( string path )
	{
		if ( path.EndsWith( ".a.json" ) ) return path.Substring( 0, path.Length - 7 ) + ".b.json";
		if ( path.EndsWith( ".b.json" ) ) return path.Substring( 0, path.Length - 7 ) + ".a.json";
		return null;
	}

	static string LogicalFile( string path )
	{
		if ( path.EndsWith( ".a.json" ) || path.EndsWith( ".b.json" ) ) return path.Substring( 0, path.Length - 7 );
		return path;
	}
}
