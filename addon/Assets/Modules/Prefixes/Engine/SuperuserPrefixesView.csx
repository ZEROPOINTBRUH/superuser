/// <summary>
/// What this machine draws of prefixes: it reads the host's display when it changes, keeps an entry per online player
/// who wears a prefix (and the Prefixes page's previews), and once a frame brings every line up to the shared clock
/// through <see cref="SuperuserPrefixFrame"/>, so effects stay within the prefix budget (live parts and preparing
/// share one frame's work). Keyframes are kept by what they draw, so a new display (a player joined) prepares only
/// what is new. Effect scripts compile a few a frame (<see cref="CompilesPerFrame"/>): a part whose script waits draws
/// plain and is made again next frame, so a display with many long scripts never runs past one frame's instruction
/// budget. It then keeps the scoreboard and nameplate inserts and the body tags up to date.
/// </summary>
public sealed class SuperuserPrefixesView
{
	public const int MostPreviews = 24;
	const int MostKeyframes = 256;
	const float RosterSeconds = 0.5f;
	const int MostOnline = 256;
	/// <summary>New effect scripts compiled in one frame (a long one costs a few hundred thousand instructions).</summary>
	public const int CompilesPerFrame = 1;

	SuperuserPrefixesDisplay _display = new SuperuserPrefixesDisplay();
	string _text;
	Dictionary<Guid, SuperuserPrefixesEntry> _entries = new Dictionary<Guid, SuperuserPrefixesEntry>();
	List<SuperuserPrefixesEntry> _drawn = new List<SuperuserPrefixesEntry>();
	List<SuperuserPrefixesEntry> _previews = new List<SuperuserPrefixesEntry>();
	List<SuperuserPrefixLine> _lines = new List<SuperuserPrefixLine>();
	List<SuperuserPrefixKeyframes> _pending = new List<SuperuserPrefixKeyframes>();
	List<int> _changed = new List<int>();
	Dictionary<string, SuperuserPrefixEffectProgram> _programs = new Dictionary<string, SuperuserPrefixEffectProgram>();
	Dictionary<string, SuperuserPrefixKeyframes> _keyframes = new Dictionary<string, SuperuserPrefixKeyframes>();
	HashSet<string> _used = new HashSet<string>();
	List<Guid> _rosterIds = new List<Guid>();
	List<string> _rosterNames = new List<string>();
	SuperuserPrefixFrame _frame = new SuperuserPrefixFrame();
	SuperuserPrefixesInserts _inserts = new SuperuserPrefixesInserts();
	SuperuserPrefixesBodyTags _tags;
	float _rosterAt = -100f;
	int _serial;
	int _compiles;
	bool _deferred;
	bool _waiting;
	bool _stopped;

	/// <summary>The display settings the host sent.</summary>
	public SuperuserPrefixesSettings Settings => _display.Settings;

	/// <summary>Goes up whenever the players' entries are made again (lookups of <see cref="Entry"/> can be kept until then).</summary>
	public int Version { get; private set; }

	/// <summary>How many lines were drawn last frame (players and previews).</summary>
	public int LineCount => _lines.Count;

	/// <summary>Parts still being prepared.</summary>
	public int PendingCount => _pending.Count;

	/// <summary>The shared clock: milliseconds of UTC time, the same on every machine (effects loop in step).</summary>
	public static double Now() => DateTime.UtcNow.Ticks / 10000.0;

	/// <summary>The entry of the player on this connection, or null when they wear no prefix.</summary>
	public SuperuserPrefixesEntry Entry( Guid connection ) => _entries.ContainsKey( connection ) ? _entries[connection] : null;

	public void Tick( string text )
	{
		if ( _stopped ) return;
		_compiles = 0;
		if ( text != _text )
		{
			_text = text;
			Read( text );
		}
		else if ( _waiting )
		{
			// Scripts that waited last frame compile now, in the entries that waited (the others keep theirs)
			_waiting = false;
			for ( var i = 0; i < _drawn.Count; i++ )
				if ( _drawn[i].Waited ) Reframe( _drawn[i] );
			for ( var i = 0; i < _previews.Count; i++ )
				if ( _previews[i].Waited ) Reframe( _previews[i] );
			Relines();
		}

		var now = RealTime.Now;
		if ( now - _rosterAt >= RosterSeconds )
		{
			_rosterAt = now;
			if ( RosterChanged() ) Rebuild();
		}

		Draw();
		_inserts.Tick( this );
		BodyTags();
	}

	void Read( string text )
	{
		if ( text == "" ) return;
		try
		{
			SuperuserPrefixesFormat.ReadDisplay( text, _display );
			if ( _display.Problem != "" ) Log.Warning( "Superuser prefixes: a prefix couldn't be shown: " + _display.Problem );
		}
		catch ( Exception e )
		{
			Log.Warning( "Superuser prefixes: the host's display couldn't be read: " + e.Message );
		}

		Rebuild();
	}

	// Whether the players online (or a name) changed since the entries were made
	bool RosterChanged()
	{
		var index = 0;
		var changed = false;
		foreach ( var connection in Connection.All )
		{
			if ( index >= MostOnline ) break;
			if ( index >= _rosterIds.Count || _rosterIds[index] != connection.Id || _rosterNames[index] != connection.DisplayName ) changed = true;
			index++;
		}

		return changed || index != _rosterIds.Count;
	}

	void Rebuild()
	{
		Version++;
		_waiting = false;
		_rosterIds.Clear();
		_rosterNames.Clear();
		_entries.Clear();
		_drawn.Clear();
		_used.Clear();
		var time = Now();
		foreach ( var connection in Connection.All )
		{
			if ( _rosterIds.Count >= MostOnline ) break;
			_rosterIds.Add( connection.Id );
			_rosterNames.Add( connection.DisplayName );
			var steamId = connection.SteamId.ToString();
			var prefix = _display.Of( steamId );
			if ( prefix is null ) continue;
			var entry = Make( connection.Id, steamId, connection.DisplayName ?? "", prefix, time );
			_entries[connection.Id] = entry;
			_drawn.Add( entry );
		}

		for ( var i = 0; i < _previews.Count; i++ ) Reframe( _previews[i] );
		Forget();
		Relines();
	}

	SuperuserPrefixesEntry Make( Guid connection, string steamId, string name, SuperuserPrefix prefix, double time )
	{
		var seed = SuperuserPrefixSeed.Of( steamId );
		var tag = Frames( prefix, prefix.TagStyle, prefix.Tag, "tag", seed, name, time );
		var waited = _deferred;
		var frames = Frames( prefix, prefix.NameStyle, name, "name", seed, name, time );
		waited = waited || _deferred;
		if ( waited ) _waiting = true;
		_serial++;
		var entry = new SuperuserPrefixesEntry( _serial, connection, steamId, name, prefix, tag, frames );
		entry.Waited = waited;
		return entry;
	}

	// One part's keyframes, shared by every line that draws the same thing (kept across displays)
	SuperuserPrefixKeyframes Frames( SuperuserPrefix prefix, SuperuserPrefixStyle style, string text, string part, int seed, string name, double time )
	{
		_deferred = false;
		var program = Program( style.Source );
		if ( _deferred ) return new SuperuserPrefixKeyframes( null, new SuperuserPrefixLetters( text ), part, prefix.Palette, seed, name, prefix.Tag, time );
		var personal = program is not null && (program.UsesSeed || program.UsesName);
		var key = part + "\n" + style.Text() + "\n" + string.Join( ",", prefix.Palette.Hex() ) + "\n" + text + "\n" + prefix.Tag
			+ (personal ? "\n" + seed + "\n" + name : "");
		_used.Add( key );
		if ( _keyframes.ContainsKey( key ) ) return _keyframes[key];
		var frames = new SuperuserPrefixKeyframes( program, new SuperuserPrefixLetters( text ), part, prefix.Palette, seed, name, prefix.Tag, time );
		if ( _keyframes.Count >= MostKeyframes ) _keyframes.Clear();
		_keyframes[key] = frames;
		if ( _pending.Count < SuperuserPrefixFrame.MaximumPending ) _pending.Add( frames );
		return frames;
	}

	SuperuserPrefixEffectProgram Program( string source )
	{
		if ( _programs.ContainsKey( source ) ) return _programs[source];
		if ( _compiles >= CompilesPerFrame )
		{
			_deferred = true;
			return null;
		}

		_compiles++;
		if ( _programs.Count >= MostKeyframes ) _programs.Clear();
		var program = SuperuserPrefixEffectCompiler.Compile( source ).Program;
		_programs[source] = program;
		return program;
	}

	// Keyframes no line draws any more go, and stop being prepared (script objects can't be compared: the pending
	// list is made again from those kept)
	void Forget()
	{
		var gone = new List<string>();
		foreach ( var key in _keyframes.Keys )
			if ( !_used.Contains( key ) ) gone.Add( key );
		foreach ( var key in gone ) _keyframes.Remove( key );
		_pending.Clear();
		foreach ( var frames in _keyframes.Values )
			if ( !frames.Ready && _pending.Count < SuperuserPrefixFrame.MaximumPending ) _pending.Add( frames );
	}

	// A preview's (or a player's) keyframes stay in use while it does; one that drew plain while its script waited
	// takes the compiled keyframes
	void Reframe( SuperuserPrefixesEntry entry )
	{
		var prefix = entry.Prefix;
		var seed = SuperuserPrefixSeed.Of( entry.SteamId );
		var time = Now();
		var tag = Frames( prefix, prefix.TagStyle, prefix.Tag, "tag", seed, entry.Name, time );
		var waited = _deferred;
		var name = Frames( prefix, prefix.NameStyle, entry.Name, "name", seed, entry.Name, time );
		waited = waited || _deferred;
		if ( waited ) _waiting = true;
		if ( entry.Waited ) entry.Reframe( tag, name, waited );
	}

	void Relines()
	{
		_lines.Clear();
		foreach ( var entry in _drawn ) _lines.Add( entry.Line );
		foreach ( var entry in _previews ) _lines.Add( entry.Line );
	}

	void Draw()
	{
		if ( _lines.Count == 0 && _pending.Count == 0 ) return;
		_frame.Draw( _lines, _pending, Now(), _changed );
		for ( var i = 0; i < _changed.Count; i++ )
		{
			var line = _changed[i];
			if ( line < _drawn.Count ) _drawn[line].Compose();
			else _previews[line - _drawn.Count].Compose();
		}
	}

	// ---- Previews for the Prefixes page (drawn in the same frame budget)

	/// <summary>A line drawing <paramref name="prefix"/> for a player called <paramref name="name"/>; null when there are too many. Release it when it leaves the screen.</summary>
	public SuperuserPrefixesEntry Preview( SuperuserPrefix prefix, string name )
	{
		if ( prefix is null || _previews.Count >= MostPreviews ) return null;
		var steamId = Connection.Local is null ? "" : Connection.Local.SteamId.ToString();
		var entry = Make( Guid.Empty, steamId, name ?? "", prefix, Now() );
		_previews.Add( entry );
		Relines();
		return entry;
	}

	/// <summary>Lets every preview go (the page closed).</summary>
	public void ReleasePreviews()
	{
		if ( _previews.Count == 0 ) return;
		_previews.Clear();
		Rekeep();
	}

	/// <summary>Lets one preview go (by its serial: script objects can't be compared).</summary>
	public void ReleasePreview( SuperuserPrefixesEntry preview )
	{
		if ( preview is null ) return;
		var serial = preview.Serial;
		var removed = false;
		for ( var i = _previews.Count - 1; i >= 0; i-- )
		{
			if ( _previews[i].Serial != serial ) continue;
			_previews.RemoveAt( i );
			removed = true;
		}

		if ( removed ) Rekeep();
	}

	void Rekeep()
	{
		_used.Clear();
		foreach ( var entry in _drawn ) Reframe( entry );
		foreach ( var entry in _previews ) Reframe( entry );
		Forget();
		Relines();
	}

	// ---- Body tags (a local screen panel, made the first time they are on)

	void BodyTags()
	{
		var on = Settings.BodyTag;
		if ( _tags is null || !_tags.IsValid() )
		{
			_tags = null;
			if ( !on || Game.ActiveScene is null ) return;
			_tags = SuperuserPrefixesBodyTags.Create( Game.ActiveScene );
		}

		_tags.Show( this, on );
	}

	/// <summary>The module stopped: inserts come out (names show as before) and the body tags go.</summary>
	public void Stop()
	{
		_stopped = true;
		_inserts.Clear();
		if ( _tags is not null && _tags.IsValid() ) _tags.GameObject.Destroy();
		_tags = null;
	}
}
