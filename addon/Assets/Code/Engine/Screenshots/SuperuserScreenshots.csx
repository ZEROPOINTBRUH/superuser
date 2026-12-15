/// <summary>
/// Screenshots on the host. Staff (with <see cref="SuperuserPermissions.Screenshot"/>, through /screenshot) and
/// modules (<see cref="Superuser.RequestScreenshot"/>) ask a player's machine for its rendered frame; the host gives
/// the request a nonce, waits at most <see cref="SuperuserScreenshotLimits.AnswerSeconds"/> for the parts (only from
/// that player's connection, checked by <see cref="SuperuserScreenshotParts"/>), decodes the image to prove it is one,
/// keeps it in superuser/screenshots/ (bounded, oldest removed) and sends it to the staff member who asked. A player
/// who never answers or leaves first is recorded too. Requests are rate limited per staff member and per player, one
/// at a time per player. Staff machines list, fetch and delete kept screenshots through <see cref="Ask"/>.
/// </summary>
public sealed class SuperuserScreenshots
{
	public const string Folder = "superuser/screenshots";
	public const string Command = "screenshot";
	const int MaximumWaiting = 16;
	const int MaximumDeliveries = 16;
	const int PartsPerFrame = 2;
	// Files read from the folder at start: a record and an image for each kept screenshot, with room for strays
	const int MaximumFiles = 800;

	SuperuserScreenshotShelf _shelf = new SuperuserScreenshotShelf();
	bool _loaded;
	List<SuperuserScreenshotRequest> _waiting = new List<SuperuserScreenshotRequest>();
	List<SuperuserScreenshotDelivery> _deliveries = new List<SuperuserScreenshotDelivery>();
	SuperuserRateLimiter _staff = new SuperuserRateLimiter( SuperuserScreenshotLimits.StaffBurst, 1.0 / SuperuserScreenshotLimits.StaffRefillSeconds );
	SuperuserRateLimiter _targets = new SuperuserRateLimiter( SuperuserScreenshotLimits.TargetBurst, 1.0 / SuperuserScreenshotLimits.TargetRefillSeconds );
	SuperuserRateLimiter _asks = new SuperuserRateLimiter( 10, 2 );

	/// <summary>Why the last <see cref="Request"/> was refused ("" after one that wasn't).</summary>
	public string Refusal { get; private set; } = "";

	/// <summary>How many screenshots are kept, and how many requests are waiting for an answer.</summary>
	public int Kept => _shelf.Count;
	public int Waiting => _waiting.Count;

	static string ImagePath( string id ) => $"{Folder}/{id}.image";
	static string RecordPath( string id ) => $"{Folder}/{id}.json";

	// ---- Asking a player's machine

	/// <summary>
	/// Asks <c>target</c>'s machine for a screenshot for <c>taker</c> (null: the console or a module, named
	/// <c>takerName</c>). The request, or null when refused (<see cref="Refusal"/> says why): the player isn't online,
	/// one is already on its way, too many asks.
	/// </summary>
	public SuperuserScreenshotRequest Request( SuperuserHostState state, SuperuserHost host, Connection taker, string takerName, Connection target, string reason )
	{
		Refusal = "";
		var targetId = SuperuserHostState.PlayerId( target );
		var takerId = taker is null ? SuperuserRankResolver.Console : SuperuserHostState.PlayerId( taker );
		if ( takerId is null ) return Refuse( "Your Steam ID couldn't be read." );
		var now = RealTime.Now;
		var staffKey = taker is null ? takerName ?? "" : takerId;
		var blocked = Blocked( state, staffKey, target, now );
		if ( blocked is not null ) return Refuse( blocked );
		// Spent only once nothing refuses it
		_targets.Allow( targetId, now, 1 );
		_staff.Allow( staffKey, now, 1 );
		var time = SuperuserHostState.Now();
		var request = new SuperuserScreenshotRequest( SuperuserScreenshotRecord.NewId( time, Guid.NewGuid().ToString() ), Guid.NewGuid().ToString(), time, now,
			targetId, target.DisplayName, target.Id.ToString(), takerId, taker is null ? takerName ?? "" : taker.DisplayName, taker is null ? "" : taker.Id.ToString(),
			SuperuserAuditEntry.Brief( reason, SuperuserScreenshotLimits.MaximumReason ) );
		_waiting.Add( request );
		host.SendScreenshotCapture( target, request.Nonce );
		if ( taker is not null ) host.SendScreenshotNews( taker, Pending( request ) );
		return request;
	}

	SuperuserScreenshotRequest Refuse( string why )
	{
		Refusal = why;
		return null;
	}

	/// <summary>Why a request for <c>target</c> by <c>staffKey</c> would be refused now, or null; spends nothing.</summary>
	string Blocked( SuperuserHostState state, string staffKey, Connection target, double now )
	{
		var targetId = SuperuserHostState.PlayerId( target );
		if ( targetId is null || state.FindPlayer( targetId ) is null ) return "That player isn't online.";
		foreach ( var waiting in _waiting )
			if ( waiting.Target == targetId ) return $"Already waiting for {target.DisplayName}'s screenshot; it arrives or times out within {SuperuserScreenshotLimits.AnswerSeconds:0} s.";
		if ( _waiting.Count >= MaximumWaiting ) return "Too many screenshots are on their way; try again in a moment.";
		if ( !_staff.Has( staffKey, now, 1 ) ) return $"You're asking for screenshots too often; one more every {SuperuserScreenshotLimits.StaffRefillSeconds:0} s.";
		if ( !_targets.Has( targetId, now, 1 ) ) return $"{target.DisplayName} was asked for a screenshot moments ago; wait a little.";
		return null;
	}

	/// <summary>A part (or, with <c>count</c> 0, a failure report in <c>details</c>) from a player's machine.</summary>
	public void Part( SuperuserHostState state, SuperuserHost host, Connection caller, string nonce, int index, int count, string text, string details )
	{
		if ( caller is null || nonce is null ) return;
		var request = Find( nonce );
		if ( request is null || request.TargetConnection != caller.Id.ToString() )
		{
			// Late parts of a request that timed out arrive here too: only recorded, throttled, never acted on
			var id = SuperuserHostState.PlayerId( caller );
			if ( id is not null ) state.AuditRefusal( "screenshotpart|" + id, id, caller.DisplayName, Command, "", null, "A screenshot part nobody asked this player for." );
			return;
		}

		if ( (details ?? "").Length > SuperuserScreenshotLimits.MaximumDetails )
		{
			Finish( state, host, request, SuperuserScreenshotRecord.Failed, "Their machine sent details longer than any real ones.", null );
			return;
		}

		if ( count == 0 )
		{
			Finish( state, host, request, SuperuserScreenshotRecord.Failed, "Their machine couldn't take it: " + SuperuserAuditEntry.Brief( details, 160 ), null );
			return;
		}

		var problem = index == 0 ? request.Describe( details ?? "" ) : null;
		if ( problem is null && index != 0 && !string.IsNullOrEmpty( details ) ) problem = "details after the first part";
		problem ??= request.Parts.Accept( nonce, index, count, text );
		if ( problem is not null )
		{
			Finish( state, host, request, SuperuserScreenshotRecord.Failed, "Their machine sent " + problem + ".", null );
			return;
		}

		if ( request.Parts.IsComplete ) Arrived( state, host, request );
	}

	// The whole image is here: it must decode to the size the machine announced, then it is kept and delivered
	void Arrived( SuperuserHostState state, SuperuserHost host, SuperuserScreenshotRequest request )
	{
		var text = request.Parts.Text();
		var problem = SuperuserScreenshotImage.Check( text, request.Width, request.Height );
		if ( problem is not null )
		{
			Finish( state, host, request, SuperuserScreenshotRecord.Failed, "Their machine sent something that isn't the image it described: " + problem + ".", null );
			return;
		}

		Finish( state, host, request, SuperuserScreenshotRecord.Ok, "", text );
	}

	// Recorded, kept, audited; the staff member who asked hears how it ended and gets the image
	void Finish( SuperuserHostState state, SuperuserHost host, SuperuserScreenshotRequest request, string status, string detail, string text )
	{
		// Script objects can't be compared, so by id
		for ( var i = _waiting.Count - 1; i >= 0; i-- )
			if ( _waiting[i].Id == request.Id ) _waiting.RemoveAt( i );
		var ok = status == SuperuserScreenshotRecord.Ok;
		var record = SuperuserScreenshotRecord.Create( request.Id, request.Time, request.Target, request.TargetName, request.Taker, request.TakerName,
			request.Reason, status, detail, ok ? request.Width : 0, ok ? request.Height : 0, ok ? text.Length : 0, request.CaptureMs, request.EncodeMs );
		var unsaved = Keep( state, host, record, text );
		state.Audit( Guid.NewGuid().ToString(), SuperuserAuditStage.Outcome, request.Taker, request.TakerName, Command, request.Id,
			new List<string> { request.Target }, ok ? "success" : "failed", Summary( record ) + (unsaved is null ? "" : " Not kept: " + unsaved) );
		var taker = Online( request.TakerConnection );
		if ( taker is null || !state.Has( request.Taker, SuperuserPermissions.Screenshot ) ) return;
		host.SendScreenshotNews( taker, RecordNews( state, request.Taker, record ) );
		if ( unsaved is not null ) state.Notify( host, taker, $"The screenshot of {request.TargetName} arrived but couldn't be kept on the server: {unsaved}" );
		if ( ok ) Deliver( taker, record.Id, text );
	}

	/// <summary>What happened, in one line for the audit log and chat.</summary>
	public static string Summary( SuperuserScreenshotRecord record )
	{
		if ( record.Status == SuperuserScreenshotRecord.Ok )
			return $"Screenshot {record.Id} of {record.TargetName}: {record.Width}x{record.Height}, {record.Characters * 3 / 4 / 1024} KB, captured in {record.CaptureMs} ms, encoded in {record.EncodeMs} ms.";
		if ( record.Status == SuperuserScreenshotRecord.NoAnswer )
			return $"{record.TargetName} didn't answer the screenshot request within {SuperuserScreenshotLimits.AnswerSeconds:0} s.";
		if ( record.Status == SuperuserScreenshotRecord.Left ) return $"{record.TargetName} left before their screenshot arrived.";
		return $"No screenshot of {record.TargetName}: {record.Detail}";
	}

	/// <summary>Requests that ran out of time; images going out to staff, a few parts a frame.</summary>
	public void Update( SuperuserHostState state, SuperuserHost host )
	{
		if ( !_loaded ) Load( state, host );
		var now = RealTime.Now;
		for ( var i = _waiting.Count - 1; i >= 0; i-- )
			if ( i < _waiting.Count && _waiting[i].Parts.Expired( now, SuperuserScreenshotLimits.AnswerSeconds ) )
				Finish( state, host, _waiting[i], SuperuserScreenshotRecord.NoAnswer, "", null );
		Pump( host );
	}

	/// <summary>A connection went away: its waiting screenshot ends as "left", images going to it stop.</summary>
	public void Left( SuperuserHostState state, SuperuserHost host, Connection connection )
	{
		var key = connection.Id.ToString();
		for ( var i = _waiting.Count - 1; i >= 0; i-- )
			if ( i < _waiting.Count && _waiting[i].TargetConnection == key ) Finish( state, host, _waiting[i], SuperuserScreenshotRecord.Left, "", null );
		for ( var i = _deliveries.Count - 1; i >= 0; i-- )
			if ( _deliveries[i].To == key ) _deliveries.RemoveAt( i );
		_asks.Forget( key );
	}

	SuperuserScreenshotRequest Find( string nonce )
	{
		foreach ( var request in _waiting )
			if ( request.Nonce == nonce ) return request;
		return null;
	}

	/// <summary>A kept screenshot's record, or null.</summary>
	public SuperuserScreenshotRecord Record( string id ) => _shelf.Find( id ?? "" );

	/// <summary>"waiting", a record's status, or "" for an id the host doesn't know (never asked, or removed).</summary>
	public string Status( string id )
	{
		foreach ( var request in _waiting )
			if ( request.Id == id ) return "waiting";
		var record = _shelf.Find( id ?? "" );
		return record is null ? "" : record.Status;
	}

	// ---- Keeping: an image file, then its record (a record means the image is whole); the oldest go past the caps

	string Keep( SuperuserHostState state, SuperuserHost host, SuperuserScreenshotRecord record, string text )
	{
		var store = state.Store;
		var failed = text is null ? null : store.Write( ImagePath( record.Id ), text );
		failed ??= store.Write( RecordPath( record.Id ), record.Write() );
		if ( failed is not null )
		{
			store.Delete( ImagePath( record.Id ) );
			state.NotifyStaff( host, $"A screenshot couldn't be kept in {Folder}/: {failed}" );
			return failed;
		}

		foreach ( var old in _shelf.Add( record ) ) Prune( state, old );
		return null;
	}

	// An old screenshot past the caps; one whose record can't be removed comes back at the next start, and goes then
	void Prune( SuperuserHostState state, string id )
	{
		if ( !Remove( state, id ) ) Log.Warning( $"Superuser: the old screenshot {id} couldn't be removed from {Folder}/." );
	}

	// The record first, then the image (an image left without a record is cleared at the next start). False when the
	// record is still on disk: the screenshot stays kept
	bool Remove( SuperuserHostState state, string id )
	{
		if ( !state.Store.Delete( RecordPath( id ) ) ) return false;
		_shelf.Remove( id );
		state.Store.Delete( ImagePath( id ) );
		return true;
	}

	// The kept records, read once at start. A record that can't be read (damaged, an unknown schema from a later
	// Superuser) is left on disk with its image and skipped, and staff hear once; only an image without any record
	// (a write cut short: the image is written first) is removed
	void Load( SuperuserHostState state, SuperuserHost host )
	{
		_loaded = true;
		var files = state.Store.Files( Folder );
		var unreadable = 0;
		for ( var i = 0; i < files.Count && i < MaximumFiles; i++ )
		{
			if ( !files[i].EndsWith( ".json" ) ) continue;
			var id = files[i].Substring( 0, files[i].Length - 5 );
			try
			{
				var record = SuperuserScreenshotRecord.Read( SuperuserJson.Parse( state.Store.Read( RecordPath( id ) ) ) );
				if ( record.Id != id ) throw new Exception( "its id doesn't match its file name" );
				if ( record.HasImage && !files.Contains( id + ".image" ) ) throw new Exception( "its image is missing" );
				foreach ( var old in _shelf.Add( record ) ) Prune( state, old );
			}
			catch ( Exception e )
			{
				unreadable++;
				Log.Warning( $"Superuser: the screenshot record {Folder}/{files[i]} was left on disk and skipped: {e.Message}" );
			}
		}

		for ( var i = 0; i < files.Count && i < MaximumFiles; i++ )
			if ( files[i].EndsWith( ".image" ) && !files.Contains( files[i].Substring( 0, files[i].Length - 6 ) + ".json" ) ) state.Store.Delete( Folder + "/" + files[i] );
		if ( unreadable > 0 )
			state.NotifyStaff( host, $"{unreadable} screenshot record{(unreadable == 1 ? "" : "s")} in {Folder}/ couldn't be read and {(unreadable == 1 ? "was" : "were")} left on disk (see the server log)." );
	}

	// ---- Staff machines: list, fetch, delete, take

	/// <summary>
	/// A staff machine's request ({"do":"list|fetch|delete|take", ...}): checked, rate limited, answered with news. Every
	/// refusal is answered, so the viewer never waits for nothing.
	/// </summary>
	public void Ask( SuperuserHostState state, SuperuserHost host, Connection caller, string json )
	{
		var actor = SuperuserHostState.PlayerId( caller );
		if ( actor is null || !state.IsReady || json is null ) return;
		if ( json.Length > SuperuserScreenshotLimits.MaximumAsk )
		{
			host.SendScreenshotNews( caller, Problem( "", "That request is too long." ) );
			return;
		}

		string what;
		JsonObject request;
		try
		{
			request = SuperuserJson.Parse( json );
			what = SuperuserJson.Text( request, "do", 16, "request" );
		}
		catch ( Exception e )
		{
			host.SendScreenshotNews( caller, Problem( "", "That request couldn't be read: " + e.Message ) );
			return;
		}

		if ( !_asks.Allow( caller.Id.ToString(), RealTime.Now, 1 ) )
		{
			Refused( host, caller, what, request, "Too many requests; wait a moment." );
			return;
		}

		if ( what == "take" )
		{
			Take( state, host, caller, actor, request );
			return;
		}

		if ( !state.Has( actor, SuperuserPermissions.Screenshot ) )
		{
			state.AuditRefusal( actor + "|" + Command, actor, caller.DisplayName, Command, what, null, "No permission to see screenshots." );
			host.SendScreenshotNews( caller, Problem( "", "You can't see screenshots (admin.players.screenshot)." ) );
			return;
		}

		try
		{
			if ( what == "list" ) Browse( state, host, caller, actor, request );
			else if ( what == "fetch" ) Fetch( state, host, caller, actor, SuperuserJson.Text( request, "id", SuperuserScreenshotRecord.MaximumIdLength, "request" ) );
			else if ( what == "delete" ) Delete( state, host, caller, actor, SuperuserJson.Text( request, "id", SuperuserScreenshotRecord.MaximumIdLength, "request" ) );
			else host.SendScreenshotNews( caller, Problem( "", $"'{what}' isn't a screenshot request." ) );
		}
		catch ( Exception e )
		{
			Refused( host, caller, what, request, "That request couldn't be read: " + e.Message );
		}
	}

	// A refusal reaches the request it answers: a take's player, a fetch's or delete's screenshot, else the viewer at large
	static void Refused( SuperuserHost host, Connection caller, string what, JsonObject request, string text )
	{
		if ( what == "take" ) host.SendScreenshotNews( caller, TakeRefused( Field( request, "target", 20 ), text ) );
		else host.SendScreenshotNews( caller, Problem( what == "list" ? "" : Field( request, "id", SuperuserScreenshotRecord.MaximumIdLength ), text ) );
	}

	// A text field of a request, or "" when it is missing or invalid (only to address a refusal)
	static string Field( JsonObject request, string name, int maximum )
	{
		try
		{
			return SuperuserJson.Text( request, name, maximum, "request" );
		}
		catch ( Exception )
		{
			return "";
		}
	}

	// Taking goes through the /screenshot command, so the dispatcher checks rank and immunity and the audit has it. It
	// spends the caller's command budget like a typed command, and a request the screenshot limits refuse anyway is
	// answered before the command runs (nothing is audited or journaled for it)
	void Take( SuperuserHostState state, SuperuserHost host, Connection caller, string actor, JsonObject request )
	{
		var target = Field( request, "target", 20 );
		var reason = Field( request, "reason", SuperuserScreenshotLimits.MaximumReason );
		string refusal = null;
		if ( !SuperuserSteamId.IsValid( target ) ) refusal = "That isn't a player's Steam ID.";
		else if ( !state.SpendRequest( caller ) ) refusal = "You're sending commands too fast; wait a moment.";
		// Only for a player the asker may act on: otherwise the dispatcher refuses first, and nothing tells them about
		// another request for that player
		else if ( state.Resolver is not null && state.Resolver.MayAct( actor, SuperuserPermissions.Screenshot, target ).IsAllowed ) refusal = Blocked( state, actor, state.FindPlayer( target ), RealTime.Now );
		if ( refusal is null )
		{
			var line = Command + " " + target + (reason.Trim() == "" ? "" : " " + reason.Replace( '\n', ' ' ).Replace( '\r', ' ' ));
			var result = SuperuserCommandRunner.Run( state, host, caller, line );
			if ( result.Outcome == "success" ) return;
			refusal = result.Message ?? "";
		}

		host.SendScreenshotNews( caller, TakeRefused( target, refusal ) );
	}

	static string TakeRefused( string target, string text )
	{
		var news = new JsonObject();
		news["kind"] = JsonValue.Create( "refused" );
		news["target"] = JsonValue.Create( target ?? "" );
		news["text"] = JsonValue.Create( text ?? "" );
		return news.ToJsonString();
	}

	// A page of the screenshots the asker may see; the total counts only those
	void Browse( SuperuserHostState state, SuperuserHost host, Connection caller, string actor, JsonObject request )
	{
		var target = SuperuserJson.Text( request, "target", 20, "request" );
		var page = (int)Math.Clamp( SuperuserJson.Long( request, "page", "request" ), 1L, 1000L );
		if ( target != "" && !SuperuserSteamId.IsValid( target ) ) throw new Exception( "that isn't a player's Steam ID" );
		var shots = new JsonArray();
		var visible = 0;
		var skip = (page - 1) * SuperuserScreenshotLimits.PageSize;
		foreach ( var record in _shelf.Newest( target ) )
		{
			if ( !MaySee( state, actor, record ) ) continue;
			if ( visible >= skip && shots.Count < SuperuserScreenshotLimits.PageSize ) shots.Add( RecordItem( state, actor, record ) );
			visible++;
		}

		var news = new JsonObject();
		news["kind"] = JsonValue.Create( "list" );
		news["target"] = JsonValue.Create( target );
		news["page"] = JsonValue.Create( page );
		news["total"] = JsonValue.Create( visible );
		news["shots"] = shots;
		host.SendScreenshotNews( caller, news.ToJsonString() );
	}

	void Fetch( SuperuserHostState state, SuperuserHost host, Connection caller, string actor, string id )
	{
		var record = _shelf.Find( id );
		if ( record is null || !MaySee( state, actor, record ) )
		{
			host.SendScreenshotNews( caller, Problem( id, "That screenshot isn't kept (it may have been removed), or you can't see it." ) );
			return;
		}

		host.SendScreenshotNews( caller, RecordNews( state, actor, record ) );
		if ( !record.HasImage ) return;
		var text = state.Store.Read( ImagePath( id ) );
		if ( string.IsNullOrEmpty( text ) || text.Length != record.Characters )
		{
			host.SendScreenshotNews( caller, Problem( id, "The image file is missing or damaged on the server." ) );
			return;
		}

		Deliver( caller, id, text );
	}

	void Delete( SuperuserHostState state, SuperuserHost host, Connection caller, string actor, string id )
	{
		var record = _shelf.Find( id );
		if ( record is null || !MaySee( state, actor, record ) || !MayDelete( state, actor, record ) )
		{
			host.SendScreenshotNews( caller, Problem( id, "Only an owner or whoever took it can delete a screenshot." ) );
			return;
		}

		if ( !Remove( state, id ) )
		{
			state.Audit( Guid.NewGuid().ToString(), SuperuserAuditStage.Outcome, actor, caller.DisplayName, Command, "delete " + id, new List<string> { record.Target },
				"failed", $"The screenshot {id} of {record.TargetName} couldn't be removed from {Folder}/; it is still kept." );
			host.SendScreenshotNews( caller, Problem( id, $"Couldn't remove it from {Folder}/ on the server; it is still kept." ) );
			return;
		}

		state.Audit( Guid.NewGuid().ToString(), SuperuserAuditStage.Outcome, actor, caller.DisplayName, Command, "delete " + id, new List<string> { record.Target },
			"success", $"Deleted the screenshot {id} of {record.TargetName} taken by {record.TakerName}." );
		var news = new JsonObject();
		news["kind"] = JsonValue.Create( "deleted" );
		news["id"] = JsonValue.Create( id );
		host.SendScreenshotNews( caller, news.ToJsonString() );
	}

	// Staff see screenshots of players they may act on, their own, and owners see all
	static bool MaySee( SuperuserHostState state, string actor, SuperuserScreenshotRecord record )
	{
		if ( IsOwner( state, actor ) || actor == record.Taker ) return true;
		return state.Resolver is not null && state.Resolver.MayAct( actor, SuperuserPermissions.Screenshot, record.Target ).IsAllowed;
	}

	static bool MayDelete( SuperuserHostState state, string actor, SuperuserScreenshotRecord record ) => IsOwner( state, actor ) || actor == record.Taker;

	static bool IsOwner( SuperuserHostState state, string actor ) => state.Resolver is not null && state.Resolver.RankGroup( actor ) == SuperuserGroup.OwnerId;

	// ---- News for staff machines (JSON with a "kind")

	/// <summary>/screenshots: the staff member's machine opens the viewer on <c>target</c>'s kept screenshots (it lists them itself).</summary>
	public void Open( SuperuserHost host, Connection caller, string target )
	{
		var news = new JsonObject();
		news["kind"] = JsonValue.Create( "open" );
		news["target"] = JsonValue.Create( target ?? "" );
		host.SendScreenshotNews( caller, news.ToJsonString() );
	}

	static string Pending( SuperuserScreenshotRequest request )
	{
		var news = new JsonObject();
		news["kind"] = JsonValue.Create( "pending" );
		news["id"] = JsonValue.Create( request.Id );
		news["target"] = JsonValue.Create( request.Target );
		news["targetName"] = JsonValue.Create( request.TargetName );
		news["reason"] = JsonValue.Create( request.Reason );
		news["time"] = JsonValue.Create( request.Time );
		return news.ToJsonString();
	}

	static JsonObject RecordItem( SuperuserHostState state, string actor, SuperuserScreenshotRecord record )
	{
		var item = new JsonObject();
		item["mayDelete"] = JsonValue.Create( MayDelete( state, actor, record ) );
		item["record"] = record.ToJson();
		return item;
	}

	static string RecordNews( SuperuserHostState state, string actor, SuperuserScreenshotRecord record )
	{
		var news = RecordItem( state, actor, record );
		news["kind"] = JsonValue.Create( "record" );
		return news.ToJsonString();
	}

	static string Problem( string id, string text )
	{
		var news = new JsonObject();
		news["kind"] = JsonValue.Create( "problem" );
		news["id"] = JsonValue.Create( id ?? "" );
		news["text"] = JsonValue.Create( text );
		return news.ToJsonString();
	}

	// ---- Images going out, a few parts a frame across every staff member

	void Deliver( Connection to, string id, string text )
	{
		var key = to.Id.ToString();
		for ( var i = _deliveries.Count - 1; i >= 0; i-- )
			if ( _deliveries[i].To == key && _deliveries[i].Id == id ) _deliveries.RemoveAt( i );
		if ( _deliveries.Count >= MaximumDeliveries ) _deliveries.RemoveAt( 0 );
		_deliveries.Add( new SuperuserScreenshotDelivery( key, id, SuperuserScreenshotParts.Split( text ) ) );
	}

	void Pump( SuperuserHost host )
	{
		for ( var sent = 0; sent < PartsPerFrame && _deliveries.Count > 0; sent++ )
		{
			var delivery = _deliveries[0];
			var to = Online( delivery.To );
			if ( to is null || delivery.Parts.Count == 0 )
			{
				_deliveries.RemoveAt( 0 );
				continue;
			}

			host.SendScreenshotPiece( to, delivery.Id, delivery.Next, delivery.Parts.Count, delivery.Parts[delivery.Next] );
			delivery.Sent();
			if ( delivery.Next >= delivery.Parts.Count ) _deliveries.RemoveAt( 0 );
		}
	}

	static Connection Online( string connection )
	{
		if ( string.IsNullOrEmpty( connection ) ) return null;
		foreach ( var candidate in Connection.All )
			if ( candidate.Id.ToString() == connection ) return candidate;
		return null;
	}
}
