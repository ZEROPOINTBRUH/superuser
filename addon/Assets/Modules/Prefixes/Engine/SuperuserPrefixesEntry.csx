/// <summary>
/// One online player's prefixed name on this machine: their prefix, the line that draws it frame by frame and its rich
/// markup as of the last frame. A line whose keyframes loop or stand still with few frames (at most
/// <see cref="MostComposed"/> pairs of tag and name frames) is composed once per pair and kept, so it stops allocating
/// after its first loop; longer loops are composed on each change, which the frame budget bounds, and never kept (no
/// memory per player, no cache refilled forever). <see cref="Stamp"/> goes up when the markup changed.
/// </summary>
public sealed class SuperuserPrefixesEntry
{
	public const int MostComposed = 64;

	Dictionary<long, string> _composed = new Dictionary<long, string>();

	/// <summary>A number of its own (script objects can't be compared), unique on this machine.</summary>
	public int Serial { get; private set; }

	public Guid Connection { get; private set; }
	public string SteamId { get; private set; }

	/// <summary>The player's name as the line draws it.</summary>
	public string Name { get; private set; }

	public SuperuserPrefix Prefix { get; private set; }
	public SuperuserPrefixLine Line { get; private set; } = new SuperuserPrefixLine();

	/// <summary>The type line of the body tag: the prefix's name in capitals.</summary>
	public string Role { get; private set; }

	/// <summary>The line's rich markup as of the last frame (plain white left to the surrounding colour); "" until its first frame (<see cref="Stamp"/> 0).</summary>
	public string Markup { get; private set; } = "";
	public int Stamp { get; private set; }

	public SuperuserPrefixesEntry( int serial, Guid connection, string steamId, string name, SuperuserPrefix prefix,
		SuperuserPrefixKeyframes tag, SuperuserPrefixKeyframes nameFrames )
	{
		Serial = serial;
		Connection = connection;
		SteamId = steamId;
		Name = name;
		Prefix = prefix;
		Role = prefix.Name.ToUpperInvariant();
		Line.Set( prefix, tag, nameFrames, name );
	}

	/// <summary>Whether a script of its prefix was still waiting to compile when its keyframes were made (it draws plain until <see cref="Reframe"/>).</summary>
	public bool Waited { get; set; }

	/// <summary>Takes keyframes made again once its scripts compiled (<paramref name="waited"/>: some still wait).</summary>
	public void Reframe( SuperuserPrefixKeyframes tag, SuperuserPrefixKeyframes nameFrames, bool waited )
	{
		Line.Set( Prefix, tag, nameFrames, Name );
		_composed.Clear();
		Waited = waited;
	}

	/// <summary>The line looks different since the last frame: its markup is composed (or taken from those kept).</summary>
	public void Compose()
	{
		var tag = Line.TagKey;
		var name = Line.NameKey;
		var pairs = (long)Math.Max( 1, Line.TagFrames ) * Math.Max( 1, Line.NameFrames );
		var kept = tag >= 0 && name >= 0 && tag < 65536 && name < 65536 && pairs <= MostComposed;
		var key = tag * 65536 + name;
		if ( kept && _composed.ContainsKey( key ) ) Markup = _composed[key];
		else
		{
			Markup = Inherit( Line.Markup() );
			if ( kept )
			{
				// Frame keys are numbers below the frame count, so this holds at most MostComposed lines
				if ( _composed.Count >= MostComposed ) _composed.Clear();
				_composed[key] = Markup;
			}
		}

		Stamp++;
	}

	// Plain white letters take the colour of the text around them (dark on Sandbox's light scoreboard, the accent on a
	// nameplate), so a plain part or an effect's white reads like the game's own name
	static string Inherit( string markup ) => markup.Replace( "<span style=\"color: #FFFFFF\">", "<span>" ).Replace( "color: #FFFFFF; ", "" );
}
