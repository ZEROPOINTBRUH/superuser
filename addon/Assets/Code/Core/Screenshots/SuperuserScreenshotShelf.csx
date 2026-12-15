/// <summary>
/// The screenshots the host keeps, oldest first, within <see cref="SuperuserScreenshotLimits.MaximumKept"/> records
/// and <see cref="SuperuserScreenshotLimits.MaximumKeptCharacters"/> of images: adding one says which old ones must
/// go (their files are then removed). Pages of one player's screenshots are newest first.
/// </summary>
public sealed class SuperuserScreenshotShelf
{
	List<SuperuserScreenshotRecord> _records = new List<SuperuserScreenshotRecord>();

	public int Count => _records.Count;

	/// <summary>The images' size together (base64 characters).</summary>
	public long Characters { get; private set; }

	/// <summary>
	/// Adds a record (in id order: ids start with the time) and returns the ids of the oldest records that must go so
	/// the shelf stays within its caps; the new one never goes. A record with the same id is replaced.
	/// </summary>
	public List<string> Add( SuperuserScreenshotRecord record )
	{
		Remove( record.Id );
		var at = _records.Count;
		while ( at > 0 && string.CompareOrdinal( Order( _records[at - 1] ), Order( record ) ) > 0 ) at--;
		_records.Insert( at, record );
		Characters += record.Characters;
		var dropped = new List<string>();
		for ( var i = 0; i < SuperuserScreenshotLimits.MaximumKept + 1 && _records.Count > 1 && OverCap(); i++ )
		{
			var oldest = _records[0].Id == record.Id ? _records[1] : _records[0];
			dropped.Add( oldest.Id );
			Remove( oldest.Id );
		}

		return dropped;
	}

	bool OverCap() => _records.Count > SuperuserScreenshotLimits.MaximumKept || Characters > SuperuserScreenshotLimits.MaximumKeptCharacters;

	// Ids are "<seconds>-<random>"; padding the seconds keeps text order equal to time order
	static string Order( SuperuserScreenshotRecord record ) => record.Time.ToString( "D12" ) + record.Id;

	/// <summary>False when there was no such record.</summary>
	public bool Remove( string id )
	{
		for ( var i = 0; i < _records.Count; i++ )
		{
			if ( _records[i].Id != id ) continue;
			Characters -= _records[i].Characters;
			_records.RemoveAt( i );
			return true;
		}

		return false;
	}

	public SuperuserScreenshotRecord Find( string id )
	{
		foreach ( var record in _records )
			if ( record.Id == id ) return record;
		return null;
	}

	/// <summary>
	/// Every kept screenshot of <c>target</c> ("" for everyone's), newest first (at most <see cref="SuperuserScreenshotLimits.MaximumKept"/>):
	/// the host filters it by who may see each, then counts and pages it.
	/// </summary>
	public List<SuperuserScreenshotRecord> Newest( string target )
	{
		var found = new List<SuperuserScreenshotRecord>();
		for ( var i = _records.Count - 1; i >= 0; i-- )
			if ( target == "" || _records[i].Target == target ) found.Add( _records[i] );
		return found;
	}
}
