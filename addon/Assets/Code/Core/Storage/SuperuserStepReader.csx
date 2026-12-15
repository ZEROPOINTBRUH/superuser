/// <summary>
/// Reads a file's items a few at a time, so a file at its cap loads across frames inside s&amp;box's 10M instructions
/// per script entry. Call <see cref="Step"/> once a frame until it returns true; then check <see cref="Error"/>.
/// Each item reports its cost in units (about 8000 instructions each); a step stops after <see cref="UnitsPerStep"/>.
/// </summary>
public class SuperuserStepReader
{
	/// <summary>Units of work per step: at most a few million instructions, leaving the frame room for everything else.</summary>
	public const int UnitsPerStep = 250;

	/// <summary>Why the file couldn't be read; null while reading and on success.</summary>
	public string Error { get; private set; }

	public bool IsDone { get; private set; }

	/// <summary>Items read so far.</summary>
	public int Read { get; private set; }

	int _total;

	/// <summary>Reads up to a step's worth of items; true when finished (successfully or not).</summary>
	public bool Step()
	{
		if ( IsDone ) return true;
		try
		{
			var units = 0;
			while ( Read < _total && units < UnitsPerStep )
			{
				units += Math.Max( 1, ReadItem( Read ) );
				Read++;
			}

			if ( Read >= _total )
			{
				Finish();
				IsDone = true;
			}
		}
		catch ( Exception e )
		{
			// Set here rather than through Fail: Breen won't bind a protected call from the base on a subclass instance
			Error = e.Message;
			IsDone = true;
		}

		return IsDone;
	}

	/// <summary>Sets how many items there are; call once from the subclass constructor.</summary>
	protected void Begin( int total ) => _total = total;

	/// <summary>Stops reading with an error.</summary>
	protected void Fail( string error )
	{
		Error = error;
		IsDone = true;
	}

	/// <summary>Reads item <c>index</c> and returns its cost in units; throws an Exception naming what is wrong.</summary>
	protected virtual int ReadItem( int index ) => 1;

	/// <summary>Runs once after the last item; throws on a whole-file problem.</summary>
	protected virtual void Finish()
	{
	}
}
