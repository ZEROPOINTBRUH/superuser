/// <summary>
/// Why staff should look at a player who just joined (a returning offender or a flagged account): the lines say what
/// was found ("Ban for 'Cheating' ended 2d ago.", "Ban evasion: …", a module's flag). Kept on the host while the
/// player is online, for staff's Home and /alerts.
/// </summary>
public sealed class SuperuserJoinAlert
{
	public const int MaximumLines = 12;
	public const int MaximumLineLength = 256;

	List<string> _lines = new List<string>();
	// The permission a staff member needs to see each line (a ban-evasion finding needs evasion review)
	List<string> _permissions = new List<string>();

	public string SteamId { get; private set; }
	public string Name { get; private set; }

	/// <summary>When the player joined (UTC Unix seconds).</summary>
	public long Since { get; private set; }

	public SuperuserJoinAlert( string steamId, string name, long since )
	{
		SteamId = steamId;
		Name = name ?? "";
		Since = since;
	}

	/// <summary>How many lines it has.</summary>
	public int Count => _lines.Count;

	/// <summary>Line <c>index</c> (oldest first).</summary>
	public string Line( int index ) => _lines[index];

	/// <summary>The permission needed to see line <c>index</c>.</summary>
	public string Permission( int index ) => _permissions[index];

	/// <summary>
	/// The same alert with only the lines whose permission is in <c>allowed</c>; null when none is left. What one staff
	/// member may see (/alerts, Home).
	/// </summary>
	public SuperuserJoinAlert For( HashSet<string> allowed )
	{
		var seen = new SuperuserJoinAlert( SteamId, Name, Since );
		for ( var i = 0; i < _lines.Count; i++ )
			if ( allowed is not null && allowed.Contains( _permissions[i] ) ) seen.Add( _lines[i], _permissions[i] );
		return seen.Count == 0 ? null : seen;
	}

	/// <summary>What was found, oldest first (a copy).</summary>
	public List<string> Lines() => _lines.ToList();

	/// <summary>
	/// Adds a line (cut to fit, control characters made spaces) that holders of <c>permission</c> may see; false when it
	/// was already there, is empty or the alert is full.
	/// </summary>
	public bool Add( string line, string permission )
	{
		var text = Clean( line );
		if ( text.Length > MaximumLineLength ) text = text.Substring( 0, MaximumLineLength - 1 ) + "…";
		if ( text == "" || !SuperuserKey.IsValid( permission ) || _lines.Contains( text ) || _lines.Count >= MaximumLines ) return false;
		_lines.Add( text );
		_permissions.Add( permission );
		return true;
	}

	static string Clean( string line )
	{
		var text = (line ?? "").Trim();
		if ( text.Length > MaximumLineLength * 2 ) text = text.Substring( 0, MaximumLineLength * 2 );
		var chars = text.ToCharArray();
		for ( var i = 0; i < chars.Length; i++ )
			if ( char.IsControl( chars[i] ) ) chars[i] = ' ';
		return new string( chars ).Trim();
	}
}
