/// <summary>
/// One gun's shots against the rounds its magazine (and any secondary ammo pool, such as the MP5's grenade launcher)
/// gave up, as the host counts them. The shooter's machine takes a round out of the primary or secondary pool (the host
/// keeps the count) and then sends the shot, so every shot comes with a round. A primary magazine that grows (a reload,
/// a pickup) starts the primary count again; a secondary round spent pays for a secondary shot without charging the
/// primary magazine. A balance below minus the slack is shots without rounds: a game that doesn't spend its ammo, or
/// fires an empty gun.
/// </summary>
public sealed class CAnticheatAmmoLedger
{
	// Rounds out ahead of their shots that are carried over (the host may see two rounds go before either shot)
	const int MostCredit = 2;

	/// <summary>The primary magazine when last looked at (-1 before the first look).</summary>
	public int Clip { get; private set; } = -1;

	/// <summary>The secondary magazine or reserve when last looked at (-1 when none or before the first look).</summary>
	public int Secondary { get; private set; } = -1;

	/// <summary>Secondary rounds spent ahead of their shots (capped).</summary>
	public int SecondaryCredit { get; private set; }

	/// <summary>Rounds given up minus shots since the magazine last grew (credit capped).</summary>
	public int Balance { get; private set; }

	/// <summary>Shots since the magazine last grew.</summary>
	public int Shots { get; private set; }

	/// <summary>Rounds the magazine gave up since it last grew.</summary>
	public int Spent { get; private set; }

	/// <summary>
	/// Primary and secondary pools as the host holds them now (pass -1 for secondary when the weapon has none); true when
	/// the primary magazine grew (or was seen for the first time) and the primary count started again.
	/// </summary>
	public bool Seen( int clip, int secondary )
	{
		SeenSecondary( secondary );
		if ( clip < 0 ) return false;
		if ( Clip < 0 || clip > Clip )
		{
			Clip = clip;
			Balance = 0;
			Shots = 0;
			Spent = 0;
			return true;
		}

		if ( clip == Clip ) return false;
		var given = Clip - clip;
		Spent += given;
		Balance = Math.Min( Balance + given, MostCredit );
		Clip = clip;
		return false;
	}

	void SeenSecondary( int secondary )
	{
		if ( secondary < 0 ) return;
		if ( Secondary < 0 || secondary > Secondary )
		{
			Secondary = secondary;
			SecondaryCredit = 0;
			return;
		}

		if ( secondary == Secondary ) return;
		var given = Secondary - secondary;
		Secondary = secondary;
		// A secondary shot heard just before its round synced owed a primary round: settle that first
		if ( Balance < 0 )
		{
			var paid = Math.Min( given, -Balance );
			Balance += paid;
			Shots = Math.Max( 0, Shots - paid );
			given -= paid;
		}

		if ( given > 0 ) SecondaryCredit = Math.Min( SecondaryCredit + given, MostCredit );
	}

	/// <summary>One shot heard (after <see cref="Seen"/> with the pools at that moment).</summary>
	public void Shot()
	{
		if ( SecondaryCredit > 0 )
		{
			SecondaryCredit--;
			return;
		}

		Shots++;
		Balance--;
	}

	/// <summary>More shots than rounds by over <paramref name="slack"/>.</summary>
	public bool Owes( int slack ) => Balance < -slack;
}
