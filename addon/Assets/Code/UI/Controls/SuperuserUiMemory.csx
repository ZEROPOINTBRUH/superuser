/// <summary>
/// What the admin UI remembers between plays on this admin's machine, in <c>superuser/ui.json</c> (FileSystem.Data):
/// which sections are open, each screen's last tab, sort, filters and list page, window layout choices. Keys are
/// "screen/thing" ("players/sort"), values text. A change is kept in memory at once and written half a second after
/// the last one (<see cref="Flush"/>, called by the menu every frame with false and with true when it closes), never per
/// frame. The one instance lives on <see cref="SuperuserUiSystem.UiMemory"/>; with no scene, reads give the fallback
/// and writes are dropped.
/// </summary>
public sealed class SuperuserUiMemory
{
	const string FilePath = "superuser/ui.json";
	const float SaveDelay = 0.5f;

	Dictionary<string, string> _values;
	bool _dirty;
	float _changedAt;

	static SuperuserUiMemory Mine()
	{
		var system = SuperuserUiSystem.Current();
		return system is null ? null : system.UiMemory;
	}

	/// <summary>What <paramref name="key"/> holds, or <paramref name="fallback"/> when nothing was kept.</summary>
	public static string Get( string key, string fallback )
	{
		var memory = Mine();
		return memory is null ? fallback : memory.Read( key, fallback );
	}

	public static void Set( string key, string value )
	{
		var memory = Mine();
		if ( memory is not null ) memory.Write( key, value );
	}

	public static int GetNumber( string key, int fallback )
	{
		var memory = Mine();
		return memory is null ? fallback : memory.ReadNumber( key, fallback );
	}

	/// <summary>A count or page (0 or more).</summary>
	public static void SetNumber( string key, int value ) => Set( key, Math.Max( 0, value ).ToString() );

	public static bool GetFlag( string key, bool fallback )
	{
		var memory = Mine();
		return memory is null ? fallback : memory.ReadFlag( key, fallback );
	}

	public static void SetFlag( string key, bool value ) => Set( key, value ? "1" : "0" );

	/// <summary>Writes the changes once they have settled; <paramref name="now"/> writes them at once (the menu closing).</summary>
	public static void Flush( bool now )
	{
		var memory = Mine();
		if ( memory is not null ) memory.Save( now );
	}

	/// <summary>What <paramref name="key"/> holds here, or <paramref name="fallback"/> when nothing was kept.</summary>
	public string Read( string key, string fallback )
	{
		var values = Values();
		return values.ContainsKey( key ) ? values[key] : fallback;
	}

	/// <summary>Whether the flag at <paramref name="key"/> is set here ("1").</summary>
	public bool ReadFlag( string key, bool fallback )
	{
		var text = Read( key, "" );
		return text == "" ? fallback : text == "1";
	}

	/// <summary>The number at <paramref name="key"/> here, or <paramref name="fallback"/>.</summary>
	public int ReadNumber( string key, int fallback )
	{
		var text = Read( key, "" );
		if ( text == "" || text.Length > 9 ) return fallback;
		for ( int i = 0; i < text.Length; i++ )
			if ( text[i] < '0' || text[i] > '9' ) return fallback;
		return int.Parse( text );
	}

	public void Write( string key, string value )
	{
		var values = Values();
		if ( values.ContainsKey( key ) && values[key] == value ) return;
		values[key] = value;
		_dirty = true;
		_changedAt = RealTime.Now;
	}

	/// <summary>Writes the changes once they have settled; <paramref name="now"/> writes them at once.</summary>
	public void Save( bool now )
	{
		if ( !_dirty ) return;
		if ( !now && RealTime.Now - _changedAt < SaveDelay ) return;
		_dirty = false;
		try
		{
			FileSystem.Data.CreateDirectory( "superuser" );
			FileSystem.Data.WriteAllText( FilePath, Json.Serialize( _values ) );
		}
		catch ( System.Exception e )
		{
			Log.Warning( "Superuser: couldn't write " + FilePath + ": " + e.Message );
		}
	}

	Dictionary<string, string> Values()
	{
		if ( _values is not null ) return _values;
		try
		{
			if ( FileSystem.Data.FileExists( FilePath ) )
				_values = Json.Deserialize<Dictionary<string, string>>( FileSystem.Data.ReadAllText( FilePath ) );
		}
		catch ( System.Exception e )
		{
			Log.Warning( "Superuser: couldn't read " + FilePath + ": " + e.Message );
		}
		if ( _values is null ) _values = new Dictionary<string, string>();
		return _values;
	}
}
