/// <summary>One append per dirty UTC day. Keep the starting offset until the write is known to have landed, including when a stream failed after a partial write.</summary>
public sealed class SuperuserDailyLog
{
	public const string Folder = "superuser/logs";
	const int MaximumPending = 50000;
	SuperuserDataStore _disk;
	Dictionary<string, List<string>> _pending = new Dictionary<string, List<string>>();
	List<string> _days = new List<string>();
	int _count;
	long _offset = -1;

	public SuperuserDailyLog( SuperuserDataStore disk )
	{
		_disk = disk;
	}

	public string Append( SuperuserAuditEntry entry )
	{
		if ( _count >= MaximumPending ) return "Audit buffer full. Check the storage error and flush again.";
		var day = SuperuserUtc.Day( entry.Time );
		if ( !_pending.ContainsKey( day ) )
		{
			_days.Add( day );
			_pending[day] = new List<string>();
		}
		_pending[day].Add( SuperuserAuditFormat.WriteEntry( entry ).ToJsonString() );
		_count++;
		return null;
	}

	public string Flush()
	{
		while ( _days.Count > 0 )
		{
			var day = _days[0];
			var path = Folder + "/" + day + ".ndjson";
			var lines = _pending[day];
			var text = string.Join( "\n", lines ) + "\n";
			if ( _offset < 0 ) _offset = _disk.Size( path );
			var failed = _disk.Append( path, text, _offset );
			if ( failed is not null ) return failed;
			_offset = -1;
			_count -= lines.Count;
			_pending.Remove( day );
			_days.RemoveAt( 0 );
		}
		return null;
	}

	public static List<string> Parts( SuperuserStore store )
	{
		var paths = new List<string>();
		var names = store.Files( Folder );
		for ( var i = 0; i < names.Count && i < SuperuserDayParts.MaximumListed; i++ )
		{
			var name = names[i];
			if ( name.Length == 17 && name.EndsWith( ".ndjson" ) && SuperuserBackups.IsDay( name.Substring( 0, 10 ) ) ) paths.Add( Folder + "/" + name );
		}
		paths.Sort( ( a, b ) => string.CompareOrdinal( b, a ) );
		return paths;
	}
}
