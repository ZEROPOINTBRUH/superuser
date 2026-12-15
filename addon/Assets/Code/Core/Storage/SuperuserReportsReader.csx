/// <summary>Reads the reports file's data across frames (see <see cref="SuperuserStepReader"/>).</summary>
public sealed class SuperuserReportsReader : SuperuserStepReader
{
	JsonArray _reports;

	/// <summary>The reports; complete once <see cref="SuperuserStepReader.IsDone"/> with no error.</summary>
	public SuperuserReportBook Book { get; private set; }

	public SuperuserReportsReader( JsonObject data )
	{
		Book = new SuperuserReportBook();
		try
		{
			SuperuserJson.Fields( data, "reports", "reports" );
			_reports = SuperuserJson.Array( data, "reports", SuperuserReportBook.MaximumReports, "reports" );
			Begin( _reports.Count );
		}
		catch ( Exception e )
		{
			Fail( e.Message );
		}
	}

	protected override int ReadItem( int index )
	{
		var where = $"report {index + 1}";
		var problem = Book.Restore( SuperuserReportsFormat.ReadReport( SuperuserJson.Item( _reports, index, where ), where ) );
		if ( problem is not null ) throw new Exception( problem );
		return 1;
	}
}
