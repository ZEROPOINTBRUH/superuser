/// <summary>
/// Reads an audit file across frames. A malformed entry is skipped and counted, never costing the rest of the day;
/// only a file for another day, or one that isn't an audit file, fails as a whole.
/// </summary>
public sealed class SuperuserAuditReader : SuperuserStepReader
{
	public const int KeptProblems = 10;

	// An entry checks up to about 850 characters of text: about three units
	const int UnitsPerEntry = 3;

	JsonArray _entries;
	string _day;

	public List<SuperuserAuditEntry> Entries { get; private set; }

	/// <summary>Entries left out because they were malformed or off the day.</summary>
	public int Skipped { get; private set; }

	/// <summary>The first few reasons entries were left out, for the staff notice.</summary>
	public List<string> Problems { get; private set; }

	public SuperuserAuditReader( JsonObject data, string day )
	{
		Entries = new List<SuperuserAuditEntry>();
		Problems = new List<string>();
		_day = day;
		try
		{
			SuperuserJson.Fields( data, "day,entries", "audit" );
			var found = SuperuserJson.Text( data, "day", SuperuserKey.MaximumLength, "audit" );
			if ( found != day ) throw new Exception( $"audit: the file says {found}, its name says {day}." );
			_entries = SuperuserJson.Array( data, "entries", SuperuserAuditFormat.MaximumEntriesPerFile, "audit" );
			Begin( _entries.Count );
		}
		catch ( Exception e )
		{
			Fail( e.Message );
		}
	}

	protected override int ReadItem( int index )
	{
		var where = $"audit entry {index + 1}";
		try
		{
			var entry = SuperuserAuditFormat.ReadEntry( SuperuserJson.Item( _entries, index, where ), where );
			if ( SuperuserUtc.Day( entry.Time ) != _day ) throw new Exception( $"{where}: its time isn't on {_day}." );
			Entries.Add( entry );
		}
		catch ( Exception e )
		{
			Skipped++;
			if ( Problems.Count < KeptProblems ) Problems.Add( e.Message );
		}

		return UnitsPerEntry;
	}
}
