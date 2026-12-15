/// <summary>
/// Screenshots on this machine. As a player: answers the host's requests (<see cref="SuperuserScreenshotCapture"/>).
/// As staff: asks the host to take, list, fetch and delete screenshots, and keeps what it heard back: records, the
/// last list per player, images that arrived (decoded to textures, the latest few only), requests waiting for an
/// answer and refusals. A screenshot this machine asked for opens in the viewer when it arrives, and /screenshots
/// opens a player's (<see cref="SuperuserScreenshotScreen"/>). <see cref="Version"/> goes up on every change, for the
/// viewer to redraw.
/// </summary>
public sealed class SuperuserScreenshotClient
{
	const int KeptRecords = 64;
	const int KeptImages = 6;
	const int KeptLists = 8;
	const string SavedFolder = "superuser/saved-screenshots";

	SuperuserScreenshotCapture _capture = new SuperuserScreenshotCapture();
	List<SuperuserScreenshotRecord> _records = new List<SuperuserScreenshotRecord>();
	List<bool> _mayDelete = new List<bool>();
	List<SuperuserScreenshotParts> _incoming = new List<SuperuserScreenshotParts>();
	List<string> _imageIds = new List<string>();
	List<Texture> _textures = new List<Texture>();
	List<string> _imageTexts = new List<string>();
	Dictionary<string, string> _pending = new Dictionary<string, string>();
	Dictionary<string, string> _refusals = new Dictionary<string, string>();
	Dictionary<string, string> _problems = new Dictionary<string, string>();
	Dictionary<string, List<string>> _lists = new Dictionary<string, List<string>>();
	Dictionary<string, int> _totals = new Dictionary<string, int>();
	List<string> _deleting = new List<string>();
	List<float> _deleteAt = new List<float>();
	Dictionary<string, int> _pages = new Dictionary<string, int>();
	string _general = "";
	float _generalAt = -1f;
	// What to open in the viewer next frame (the host's news arrives in an RPC): a player, and a screenshot or ""
	string _openTarget;
	string _openId = "";

	public int Version { get; private set; }

	public void Update( SuperuserHost host )
	{
		_capture.Update( host );
		var now = RealTime.Now;
		for ( var i = _incoming.Count - 1; i >= 0; i-- )
		{
			if ( !_incoming[i].Expired( now, SuperuserScreenshotLimits.ReceiveSeconds ) ) continue;
			_problems[_incoming[i].Key] = "The image didn't arrive; open it again to retry.";
			_incoming.RemoveAt( i );
			Version++;
		}

		for ( var i = _deleting.Count - 1; i >= 0; i-- )
		{
			if ( now < _deleteAt[i] ) continue;
			Send( host, "delete", "id", _deleting[i], "", 0 );
			_deleting.RemoveAt( i );
			_deleteAt.RemoveAt( i );
		}

		if ( _openTarget is null ) return;
		var target = _openTarget;
		_openTarget = null;
		SuperuserScreenshotScreen.Show( host.Scene, target, _openId );
	}

	/// <summary>The host asks this machine for its screen.</summary>
	public void Capture( SuperuserHost host, string nonce ) => _capture.Begin( host, nonce );

	/// <summary>What this machine's last answer to the host cost, per step ("" before one).</summary>
	public string CaptureTimings => _capture.Timings;

	public void Stop()
	{
		_capture.Stop();
		foreach ( var texture in _textures )
			if ( texture is not null ) texture.Dispose();
		_textures.Clear();
		_imageIds.Clear();
		_imageTexts.Clear();
	}

	// ---- Asking the host (staff)

	/// <summary>Asks the host to take a screenshot of the player with this Steam ID (it runs /screenshot for this player).</summary>
	public void Take( SuperuserHost host, string steamId, string reason )
	{
		_refusals.Remove( steamId ?? "" );
		Send( host, "take", "target", steamId ?? "", SuperuserScreenshotLimits.FitReason( SuperuserAuditEntry.Brief( reason, SuperuserScreenshotLimits.MaximumReason ) ), 0 );
		Version++;
	}

	/// <summary>
	/// Asks for page <c>page</c> (from 1) of a player's screenshots ("" for everyone's), newest first. The list kept
	/// for that player is dropped until the answer arrives, so nothing picks from an older one.
	/// </summary>
	public void Browse( SuperuserHost host, string steamId, int page )
	{
		var target = steamId ?? "";
		_lists.Remove( target );
		_pages.Remove( target );
		Send( host, "list", "target", target, "", Math.Max( 1, page ) );
	}

	/// <summary>
	/// Asks for a screenshot's record and image, unless the image is here or on its way. An image that doesn't come
	/// within <see cref="SuperuserScreenshotLimits.ReceiveSeconds"/> (a request the host dropped too) ends as a problem.
	/// </summary>
	public void Fetch( SuperuserHost host, string id )
	{
		if ( !SuperuserScreenshotRecord.IsId( id ) || HasImage( id ) || Incoming( id ) is not null ) return;
		_problems.Remove( id );
		var record = Record( id );
		if ( record is null || record.HasImage ) Expect( id );
		Send( host, "fetch", "id", id, "", 0 );
	}

	// An image is coming: its parts are awaited from now, and it isn't asked for again meanwhile
	void Expect( string id )
	{
		if ( Incoming( id ) is not null ) return;
		if ( _incoming.Count >= KeptImages ) _incoming.RemoveAt( 0 );
		_incoming.Add( new SuperuserScreenshotParts( id, RealTime.Now ) );
	}

	/// <summary>Deletes a screenshot after <see cref="SuperuserScreenshotLimits.DeleteUndoSeconds"/>, unless <see cref="Undelete"/> comes first.</summary>
	public void Delete( string id )
	{
		if ( _deleting.Contains( id ) ) return;
		_deleting.Add( id );
		_deleteAt.Add( RealTime.Now + SuperuserScreenshotLimits.DeleteUndoSeconds );
		Version++;
	}

	public void Undelete( string id )
	{
		var at = _deleting.IndexOf( id );
		if ( at < 0 ) return;
		_deleting.RemoveAt( at );
		_deleteAt.RemoveAt( at );
		Version++;
	}

	public bool IsDeleting( string id ) => _deleting.Contains( id );

	static void Send( SuperuserHost host, string what, string field, string value, string reason, int page )
	{
		var json = new JsonObject();
		json["do"] = JsonValue.Create( what );
		json[field] = JsonValue.Create( value );
		if ( what == "take" ) json["reason"] = JsonValue.Create( reason );
		if ( what == "list" ) json["page"] = JsonValue.Create( page );
		host.ScreenshotAsk( json.ToJsonString() );
	}

	// ---- What the host said

	/// <summary>News from the host (JSON with a "kind"); anything malformed is dropped.</summary>
	public void Heard( string json )
	{
		try
		{
			var news = SuperuserJson.Parse( json );
			string kind = SuperuserJson.Text( news, "kind", 16, "news" );
			switch ( kind )
			{
				case "record": Remember( news ); break;
				case "pending": _pending[SuperuserJson.Text( news, "target", 20, "news" )] = SuperuserJson.Text( news, "id", SuperuserScreenshotRecord.MaximumIdLength, "news" ); break;
				case "refused": _refusals[SuperuserJson.Text( news, "target", 20, "news" )] = SuperuserJson.Text( news, "text", 1024, "news" ); break;
				case "problem": HeardProblem( SuperuserJson.Text( news, "id", SuperuserScreenshotRecord.MaximumIdLength, "news" ), SuperuserJson.Text( news, "text", 1024, "news" ) ); break;
				case "list": HeardList( news ); break;
				case "deleted": Forget( SuperuserJson.Text( news, "id", SuperuserScreenshotRecord.MaximumIdLength, "news" ) ); break;
				case "open": OpenLater( SuperuserJson.Text( news, "target", 20, "news" ), "" ); break;
			}

			Version++;
		}
		catch ( Exception e )
		{
			Log.Warning( "Superuser: screenshot news from the host couldn't be read: " + e.Message );
		}
	}

	void Remember( JsonObject item )
	{
		var record = SuperuserScreenshotRecord.Read( SuperuserJson.Object( item, "record", "news" ) );
		var mayDelete = item["mayDelete"] is JsonValue value && value.GetValue<bool>();
		var at = RecordIndex( record.Id );
		if ( at >= 0 )
		{
			_records[at] = record;
			_mayDelete[at] = mayDelete;
		}
		else
		{
			if ( _records.Count >= KeptRecords )
			{
				_records.RemoveAt( 0 );
				_mayDelete.RemoveAt( 0 );
			}

			_records.Add( record );
			_mayDelete.Add( mayDelete );
		}

		if ( !record.HasImage ) Drop( record.Id );
		// A request from this machine that ended: no longer waiting, and the viewer opens on it (its image follows)
		if ( !_pending.ContainsKey( record.Target ) || _pending[record.Target] != record.Id ) return;
		_pending.Remove( record.Target );
		if ( record.HasImage ) Expect( record.Id );
		OpenLater( record.Target, record.Id );
	}

	void OpenLater( string target, string id )
	{
		if ( !SuperuserSteamId.IsValid( target ) ) return;
		_openTarget = target;
		_openId = id ?? "";
	}

	// A refusal of a request about no screenshot in particular (a list, or one the host couldn't read) is kept with its time
	void HeardProblem( string id, string text )
	{
		if ( id != "" )
		{
			Drop( id );
			_problems[id] = text;
			return;
		}

		_general = text;
		_generalAt = RealTime.Now;
	}

	void HeardList( JsonObject news )
	{
		var target = SuperuserJson.Text( news, "target", 20, "news" );
		var shots = SuperuserJson.Array( news, "shots", SuperuserScreenshotLimits.PageSize, "news" );
		var ids = new List<string>();
		for ( var i = 0; i < shots.Count; i++ )
		{
			var item = SuperuserJson.Item( shots, i, "news" );
			Remember( item );
			ids.Add( SuperuserJson.Text( SuperuserJson.Object( item, "record", "news" ), "id", SuperuserScreenshotRecord.MaximumIdLength, "news" ) );
		}

		if ( !_lists.ContainsKey( target ) && _lists.Count >= KeptLists )
		{
			_lists.Clear();
			_totals.Clear();
			_pages.Clear();
		}

		_lists[target] = ids;
		_totals[target] = (int)Math.Clamp( SuperuserJson.Long( news, "total", "news" ), 0L, 100000L );
		_pages[target] = (int)Math.Clamp( SuperuserJson.Long( news, "page", "news" ), 1L, 1000L );
	}

	/// <summary>A part of an image the host is sending.</summary>
	public void Piece( string id, int index, int count, string text )
	{
		if ( !SuperuserScreenshotRecord.IsId( id ) ) return;
		var parts = Incoming( id );
		if ( parts is null )
		{
			if ( index != 0 ) return;
			if ( _incoming.Count >= KeptImages ) _incoming.RemoveAt( 0 );
			parts = new SuperuserScreenshotParts( id, RealTime.Now );
			_incoming.Add( parts );
		}

		var problem = parts.Accept( id, index, count, text );
		if ( problem is not null )
		{
			_problems[id] = "The image arrived damaged (" + problem + "); open it again to retry.";
			Drop( id );
			Version++;
			return;
		}

		if ( !parts.IsComplete ) return;
		Drop( id );
		Store( id, parts.Text() );
		Version++;
	}

	// Checked as on the host before anything decodes it: a whole baseline JPEG of the record's size
	void Store( string id, string text )
	{
		var record = Record( id );
		var texture = record is null ? null : SuperuserScreenshotImage.Show( text, record.Width, record.Height );
		if ( texture is null )
		{
			_problems[id] = "The image doesn't decode.";
			return;
		}

		if ( _imageIds.Count >= KeptImages )
		{
			if ( _textures[0] is not null ) _textures[0].Dispose();
			_imageIds.RemoveAt( 0 );
			_textures.RemoveAt( 0 );
			_imageTexts.RemoveAt( 0 );
		}

		_imageIds.Add( id );
		_textures.Add( texture );
		_imageTexts.Add( text );
		_problems.Remove( id );
	}

	void Drop( string id )
	{
		for ( var i = _incoming.Count - 1; i >= 0; i-- )
			if ( _incoming[i].Key == id ) _incoming.RemoveAt( i );
	}

	void Forget( string id )
	{
		var at = RecordIndex( id );
		if ( at >= 0 )
		{
			_records.RemoveAt( at );
			_mayDelete.RemoveAt( at );
		}

		var image = _imageIds.IndexOf( id );
		if ( image >= 0 )
		{
			if ( _textures[image] is not null ) _textures[image].Dispose();
			_imageIds.RemoveAt( image );
			_textures.RemoveAt( image );
			_imageTexts.RemoveAt( image );
		}

		foreach ( var list in _lists.Values ) list.Remove( id );
	}

	SuperuserScreenshotParts Incoming( string id )
	{
		foreach ( var parts in _incoming )
			if ( parts.Key == id ) return parts;
		return null;
	}

	int RecordIndex( string id )
	{
		for ( var i = 0; i < _records.Count; i++ )
			if ( _records[i].Id == id ) return i;
		return -1;
	}

	// ---- Read by the viewer

	public SuperuserScreenshotRecord Record( string id )
	{
		var at = RecordIndex( id ?? "" );
		return at < 0 ? null : _records[at];
	}

	public bool MayDelete( string id )
	{
		var at = RecordIndex( id ?? "" );
		return at >= 0 && _mayDelete[at];
	}

	public bool HasImage( string id ) => _imageIds.Contains( id ?? "" );

	/// <summary>The image as a texture, or null while it isn't here.</summary>
	public Texture Picture( string id )
	{
		var at = _imageIds.IndexOf( id ?? "" );
		return at < 0 ? null : _textures[at];
	}

	/// <summary>How much of an image on its way has arrived (0-1), or -1 when none is.</summary>
	public float Progress( string id )
	{
		var parts = Incoming( id ?? "" );
		return parts is null || parts.Expected == 0 ? -1f : (float)parts.Received / parts.Expected;
	}

	/// <summary>The id of the screenshot of this player the host is waiting for (asked from this machine), or "".</summary>
	public string Pending( string steamId ) => _pending.ContainsKey( steamId ?? "" ) ? _pending[steamId] : "";

	/// <summary>Why the host refused the last request for this player from this machine, or "".</summary>
	public string Refused( string steamId ) => _refusals.ContainsKey( steamId ?? "" ) ? _refusals[steamId] : "";

	/// <summary>What went wrong fetching a screenshot, or "".</summary>
	public string Problem( string id ) => _problems.ContainsKey( id ?? "" ) ? _problems[id] : "";

	/// <summary>The ids of the last list heard for a player ("" for everyone's), newest first (a copy); empty until it arrives.</summary>
	public List<string> Listed( string steamId ) => _lists.ContainsKey( steamId ?? "" ) ? _lists[steamId].ToList() : new List<string>();

	public int ListedTotal( string steamId ) => _totals.ContainsKey( steamId ?? "" ) ? _totals[steamId] : 0;

	/// <summary>The page (from 1) of the last list heard for a player, or 0 before one arrived.</summary>
	public int ListedPage( string steamId ) => _pages.ContainsKey( steamId ?? "" ) ? _pages[steamId] : 0;

	/// <summary>The host's last refusal about no screenshot in particular, when it came after <c>since</c> (RealTime); else "".</summary>
	public string RefusedSince( float since ) => _generalAt >= since ? _general : "";

	/// <summary>Writes the image to this machine's data folder as a .jpg; the path, or why not ("!" first).</summary>
	public string Save( string id )
	{
		var at = _imageIds.IndexOf( id ?? "" );
		var record = Record( id );
		if ( at < 0 || record is null ) return "!The image isn't here yet.";
		try
		{
			var path = $"{SavedFolder}/{record.Target}-{record.Id}.jpg";
			FileSystem.Data.CreateDirectory( SavedFolder );
			FileSystem.Data.WriteAllBytes( path, SuperuserScreenshotImage.Bytes( _imageTexts[at] ) );
			return FileSystem.Data.GetFullPath( path ) ?? path;
		}
		catch ( Exception e )
		{
			return "!" + e.Message;
		}
	}
}
