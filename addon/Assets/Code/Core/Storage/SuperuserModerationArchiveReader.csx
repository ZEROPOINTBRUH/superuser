/// <summary>
/// Reads one moderation archive file across frames. A malformed record is skipped and counted, never costing the rest
/// of the file, and a record whose id was already read (from this file, another archive file or the ledger, through
/// the shared <c>seen</c> set) is skipped as a duplicate: a ledger save that failed after its archive was written
/// archives the same records again later.
/// </summary>
public sealed class SuperuserModerationArchiveReader : SuperuserStepReader
{
	public const int KeptProblems = 10;

	JsonArray _records;
	HashSet<string> _seen;

	public List<SuperuserModerationRecord> Records { get; private set; }

	/// <summary>Records left out because they were malformed.</summary>
	public int Skipped { get; private set; }

	/// <summary>Records left out because their id was already read.</summary>
	public int Duplicates { get; private set; }

	/// <summary>The first few reasons records were left out, for the staff notice.</summary>
	public List<string> Problems { get; private set; }

	public SuperuserModerationArchiveReader( JsonObject data, HashSet<string> seen )
	{
		Records = new List<SuperuserModerationRecord>();
		Problems = new List<string>();
		_seen = seen ?? new HashSet<string>();
		try
		{
			SuperuserJson.Fields( data, "records", "moderation archive" );
			_records = SuperuserJson.Array( data, "records", SuperuserModerationLedger.MaximumPruned, "moderation archive" );
			Begin( _records.Count );
		}
		catch ( Exception e )
		{
			Fail( e.Message );
		}
	}

	protected override int ReadItem( int index )
	{
		var where = $"archived record {index + 1}";
		try
		{
			var record = SuperuserModerationFormat.ReadRecord( SuperuserJson.Item( _records, index, where ), where );
			var problem = record.Problem();
			if ( problem is not null ) throw new Exception( $"{where}: {problem}" );
			if ( !_seen.Add( record.Id ) )
			{
				Duplicates++;
				return 1;
			}

			Records.Add( record );
		}
		catch ( Exception e )
		{
			Skipped++;
			if ( Problems.Count < KeptProblems ) Problems.Add( e.Message );
		}

		return 1;
	}
}
