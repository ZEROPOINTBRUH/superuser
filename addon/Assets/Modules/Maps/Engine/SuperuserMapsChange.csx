/// <summary>
/// The one map change under way on the host. <see cref="Stage"/>: "" (none), "checking" (sbox.game is asked about the
/// map), "counting" (the countdown runs), "loading" (/map or /restart ran; the server reloads). Plain data, kept by
/// <see cref="SuperuserMapsHost"/>.
/// </summary>
public sealed class SuperuserMapsChange
{
	public string Stage { get; private set; } = "";

	/// <summary>The map's ident (the current map for a restart).</summary>
	public string Map { get; private set; } = "";

	/// <summary>Its title on sbox.game once checked, else its ident.</summary>
	public string Title { get; private set; } = "";
	public bool Restart { get; private set; }

	/// <summary>The countdown asked for: 0, 10, 30 or 60 seconds.</summary>
	public int Seconds { get; private set; }

	/// <summary>Who asked (their connection's id) and their name.</summary>
	public Guid By { get; private set; }
	public string ByName { get; private set; } = "";

	/// <summary>Goes up with every change begun, so a late answer from sbox.game about an earlier one is ignored.</summary>
	public int Token { get; private set; }

	/// <summary>When the current stage began, and when the countdown ends (RealTime).</summary>
	public float StartedAt { get; private set; }
	public float At { get; private set; }

	/// <summary>Whether the 10 seconds' warning was announced.</summary>
	public bool Warned { get; set; }

	/// <summary>The check passed and /mapcountdown may start this change's countdown.</summary>
	public bool Approved { get; private set; }

	public void Begin( string map, bool restart, int seconds, Connection by )
	{
		Token++;
		Stage = "checking";
		Map = map;
		Title = map;
		Restart = restart;
		Seconds = seconds;
		By = by.Id;
		ByName = by.DisplayName ?? "";
		StartedAt = RealTime.Now;
		Warned = false;
		Approved = false;
	}

	public void Approve( string title )
	{
		Title = title;
		Approved = true;
	}

	public void Count( string title, float now )
	{
		Stage = "counting";
		Title = title;
		StartedAt = now;
		At = now + Seconds;
	}

	public void Loading( float now )
	{
		Stage = "loading";
		StartedAt = now;
	}

	public void Clear()
	{
		Token++;
		Stage = "";
		Map = "";
		Title = "";
		Restart = false;
		ByName = "";
		Approved = false;
	}
}
