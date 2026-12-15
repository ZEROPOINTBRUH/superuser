/// <summary>
/// The maps state as this machine last heard it from the host (staff who asked only): the map being played, the
/// favourites, the recent maps and the map change under way, plus the host's last refusal. <see cref="Version"/> goes up
/// on every news, so the Maps page rebuilds only then. A message that can't be read is dropped with a warning.
/// </summary>
public sealed class SuperuserMapsSeen
{
	const int MostTitle = 256;

	List<string> _favourites = new List<string>();
	List<string> _recent = new List<string>();

	/// <summary>Goes up whenever anything here changes.</summary>
	public int Version { get; private set; }

	/// <summary>Whether the host has answered at all.</summary>
	public bool Heard { get; private set; }

	public string Map { get; private set; } = "";

	/// <summary>Whether this admin may start and cancel countdowns (maps.change).</summary>
	public bool Countdown { get; private set; }

	/// <summary>The change under way: "" (none), "checking", "counting" or "loading", with its map, title and who asked.</summary>
	public string Stage { get; private set; } = "";
	public string ChangeMap { get; private set; } = "";
	public string ChangeTitle { get; private set; } = "";
	public bool ChangeRestart { get; private set; }
	public string ChangeBy { get; private set; } = "";

	/// <summary>When the countdown ends on this machine's clock (RealTime).</summary>
	public float ChangeAt { get; private set; }

	/// <summary>The host's last refusal, and a number that goes up with each (so each is shown once).</summary>
	public string Refusal { get; private set; } = "";
	public int Refusals { get; private set; }

	public List<string> Favourites() => _favourites;

	public List<string> Recent() => _recent;

	public void Told( string json )
	{
		try
		{
			var root = SuperuserJson.Parse( json );
			Countdown = root["countdown"] is JsonValue countdown && countdown.ToJsonString() == "true";
			Map = SuperuserJson.Text( root, "map", SuperuserMapsLists.MostIdentLength * 4, "maps" );
			_favourites = SuperuserJson.Texts( root, "favourites", SuperuserMapsLists.MostFavourites, SuperuserMapsLists.MostIdentLength, "maps" );
			_recent = SuperuserJson.Texts( root, "recent", SuperuserMapsLists.MostRecent, SuperuserMapsLists.MostIdentLength, "maps" );
			Change( root.ContainsKey( "change" ) ? SuperuserJson.Object( root, "change", "maps" ) : null );
			Heard = true;
			Version++;
		}
		catch ( Exception e )
		{
			Log.Warning( "Superuser maps: the host's maps state couldn't be read: " + e.Message );
		}
	}

	void Change( JsonObject change )
	{
		if ( change is null )
		{
			Stage = "";
			ChangeMap = "";
			ChangeTitle = "";
			ChangeBy = "";
			ChangeRestart = false;
			return;
		}

		Stage = SuperuserJson.Text( change, "stage", 16, "maps change" );
		ChangeMap = SuperuserJson.Text( change, "map", SuperuserMapsLists.MostIdentLength * 4, "maps change" );
		ChangeTitle = SuperuserJson.Text( change, "title", MostTitle, "maps change" );
		ChangeBy = SuperuserJson.Text( change, "by", MostTitle, "maps change" );
		ChangeRestart = change["restart"] is JsonValue restart && restart.ToJsonString() == "true";
		long left = SuperuserJson.Long( change, "left", "maps change" );
		ChangeAt = RealTime.Now + (left < 0 ? 0 : left > 60 ? 60 : left);
	}

	public void Refused( string text )
	{
		Refusal = (text ?? "").Length > MostTitle * 2 ? text.Substring( 0, MostTitle * 2 ) : text ?? "";
		Refusals++;
		Version++;
	}
}
