/// <summary>
/// Reads the moderation data across frames (see <see cref="SuperuserStepReader"/>): records, then tallies; from the
/// shards of a <see cref="SuperuserShardedFile"/> (one shard file opened a frame, each item remembered with its text so
/// the next save writes only what changed), or from a single file of schema 1 or 2.
/// </summary>
public sealed class SuperuserModerationReader : SuperuserStepReader
{
	// A record checks up to about 700 characters of text (two reasons, template, ids) character by character, then
	// keeps its text: five units; a tally two
	const int UnitsPerRecord = 5;

	SuperuserShardedFile _file;
	JsonArray _records;
	JsonArray _tallies;

	/// <summary>The ledger; complete once <see cref="SuperuserStepReader.IsDone"/> with no error.</summary>
	public SuperuserModerationLedger Ledger { get; private set; }

	/// <summary>The ledger in <c>file</c>: its shards, or the single file it loaded.</summary>
	public SuperuserModerationReader( SuperuserShardedFile file )
	{
		Ledger = new SuperuserModerationLedger();
		_file = file;
		try
		{
			if ( file.IsSingleFile ) Single( file.Data );
			else
			{
				// Schema 4 manifests may carry the address salt's check (see SuperuserModerationLedger.SaltCheck)
				var check = file.Data.ContainsKey( "saltCheck" );
				SuperuserJson.Fields( file.Data, check ? SuperuserModerationFormat.Lists + ",saltCheck" : SuperuserModerationFormat.Lists, "moderation" );
				if ( check ) Ledger.UseSaltCheck( SuperuserJson.Text( file.Data, "saltCheck", 8, "moderation" ) );
				Begin( file.Total );
			}
		}
		catch ( Exception e )
		{
			Fail( e.Message );
		}
	}

	/// <summary>A single file's data (schema 1 or 2).</summary>
	public SuperuserModerationReader( JsonObject data )
	{
		Ledger = new SuperuserModerationLedger();
		try
		{
			Single( data );
		}
		catch ( Exception e )
		{
			Fail( e.Message );
		}
	}

	void Single( JsonObject data )
	{
		// Schema 1 files have no tallies
		var hasTallies = data.ContainsKey( "tallies" );
		SuperuserJson.Fields( data, hasTallies ? "records,tallies" : "records", "moderation" );
		_records = SuperuserJson.Array( data, "records", SuperuserModerationLedger.MaximumRecords, "moderation" );
		_tallies = hasTallies ? SuperuserJson.Array( data, "tallies", SuperuserModerationLedger.MaximumTallies, "moderation" ) : new JsonArray();
		_file = null;
		Begin( _records.Count + _tallies.Count );
	}

	protected override int ReadItem( int index )
	{
		if ( _file is null ) return ReadSingle( index );
		var json = _file.NextItem();
		if ( json is null ) throw new Exception( "moderation: the shards hold fewer items than the manifest says." );
		var opened = _file.OpenedShard ? UnitsPerStep : 0;
		var list = _file.List( _file.CurrentList );
		var where = $"moderation {list.Name}-{_file.CurrentShard.Id} item {index + 1}";
		if ( _file.CurrentList == 0 )
		{
			var record = SuperuserModerationFormat.ReadRecord( json, where );
			if ( !list.Loaded( _file.CurrentShard, record.Id, record, record.Changes, json.ToJsonString() ) ) _file.LeftOut( record.Id );
			else Require( Ledger.Restore( record ), where );
			return opened + UnitsPerRecord;
		}

		var tally = SuperuserModerationFormat.ReadTally( json, where, null );
		if ( !list.Loaded( _file.CurrentShard, tally.Id, tally, 0, json.ToJsonString() ) ) _file.LeftOut( tally.Id );
		else Require( Ledger.RestoreTally( tally ), where );
		return opened + 2;
	}

	int ReadSingle( int index )
	{
		if ( index >= _records.Count )
		{
			var number = index - _records.Count;
			var at = $"moderation tally {number + 1}";
			var tally = SuperuserModerationFormat.ReadTally( SuperuserJson.Item( _tallies, number, at ), at, "ffffffff-" + number.ToString( "x8" ) );
			Require( Ledger.RestoreTally( tally ), at );
			return 1;
		}

		var where = $"moderation record {index + 1}";
		var problem = Ledger.Restore( SuperuserModerationFormat.ReadRecord( SuperuserJson.Item( _records, index, where ), where ) );
		if ( problem is not null ) throw new Exception( problem );
		return UnitsPerRecord;
	}

	static void Require( string problem, string where )
	{
		if ( problem is not null ) throw new Exception( $"{where}: {problem}" );
	}
}
