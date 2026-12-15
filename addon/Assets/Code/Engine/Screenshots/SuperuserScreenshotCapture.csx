/// <summary>
/// A player's machine answering the host's screenshot request, a step a frame so no frame carries more than one heavy
/// step: a command list on the scene's camera grabs the rendered frame after post-processing (the game's own image:
/// no UI, nothing drawn outside the game); a later frame reads it back; the next scales it down to fit
/// <see cref="SuperuserScreenshotLimits.MaximumWidth"/> × <see cref="SuperuserScreenshotLimits.MaximumHeight"/>; the
/// next encodes it as JPEG and cuts it into parts, then sent one a frame with the request's nonce. When it can't, it
/// says so (a part count of 0) so the host doesn't wait for nothing.
/// </summary>
public sealed class SuperuserScreenshotCapture
{
	const string Token = "SuperuserScreenshotFrame";
	const int MostWaitFrames = 30;
	const int MaximumNonce = 64;
	// Late in the stage, so anything else drawn after post-processing is in the grab
	const int Order = 100000;

	string _nonce = "";
	Sandbox.Rendering.CommandList _list;
	CameraComponent _camera;
	int _frames;
	// The frame read back, and scaled (when it was larger than the box), between steps
	Bitmap _frame;
	Bitmap _scaled;
	bool _resized;
	int _width;
	int _height;
	long _readMs;
	long _resizeMs;
	List<string> _parts;
	int _sent;
	string _details = "";

	/// <summary>What the last answer cost this machine, per step and frame ("" before one).</summary>
	public string Timings { get; private set; } = "";

	/// <summary>Whether a request is being answered (another waits for the host to ask again).</summary>
	public bool Busy => _nonce != "";

	/// <summary>The host asks: starts grabbing. A request while one is answered is ignored (the host times it out).</summary>
	public void Begin( SuperuserHost host, string nonce )
	{
		if ( Busy || string.IsNullOrEmpty( nonce ) || nonce.Length > MaximumNonce ) return;
		_nonce = nonce;
		_frames = 0;
		_parts = null;
		_sent = 0;
		var camera = host.Scene.Camera;
		if ( camera is null || !camera.IsValid() )
		{
			Fail( host, "there is no camera to capture" );
			return;
		}

		try
		{
			_list = new Sandbox.Rendering.CommandList( "Superuser screenshot" );
			_list.Attributes.GrabFrameTexture( Token );
			camera.AddCommandList( _list, Sandbox.Rendering.Stage.AfterPostProcess, Order );
			_camera = camera;
		}
		catch ( Exception e )
		{
			Fail( host, "the frame couldn't be grabbed (" + e.Message + ")" );
		}
	}

	public void Update( SuperuserHost host )
	{
		if ( !Busy ) return;
		if ( _parts is not null )
		{
			Send( host );
			return;
		}

		if ( _frame is not null )
		{
			if ( _resized ) Encode( host );
			else Resize( host );
			return;
		}

		if ( _list is null ) return;
		_frames++;
		// The grab runs while the frame renders: read it back from the next frame on
		if ( _frames < 2 ) return;
		var target = _list.Attributes.GetRenderTarget( Token );
		var texture = target is null ? null : target.ColorTarget;
		if ( texture is null && _frames < MostWaitFrames ) return;
		Detach();
		if ( texture is null )
		{
			Fail( host, "the frame couldn't be grabbed" );
			return;
		}

		ReadBack( host, texture );
	}

	// Step 1: the frame back from the GPU (the one step that waits on it)
	void ReadBack( SuperuserHost host, Texture texture )
	{
		try
		{
			var started = DateTime.UtcNow.Ticks;
			_frame = texture.GetBitmap( 0 );
			if ( _frame is null ) throw new Exception( "the frame couldn't be read back" );
			_readMs = (DateTime.UtcNow.Ticks - started) / 10000;
			var scale = Math.Min( 1.0, Math.Min( (double)SuperuserScreenshotLimits.MaximumWidth / _frame.Width, (double)SuperuserScreenshotLimits.MaximumHeight / _frame.Height ) );
			_width = Math.Max( 1, (int)Math.Round( _frame.Width * scale ) );
			_height = Math.Max( 1, (int)Math.Round( _frame.Height * scale ) );
			_resized = _width == _frame.Width && _height == _frame.Height;
			_resizeMs = 0;
		}
		catch ( Exception e )
		{
			Fail( host, e.Message );
		}
	}

	// Step 2 (only for a frame larger than the box): scaled down, on its own frame
	void Resize( SuperuserHost host )
	{
		try
		{
			var started = DateTime.UtcNow.Ticks;
			// Not smooth: measured 3.5 ms against 47 ms for a smooth scale of 1920x1080 or 3840x2160 down to 1280 wide
			_scaled = _frame.Resize( _width, _height, false );
			if ( _scaled is null ) throw new Exception( "the frame couldn't be scaled" );
			_resizeMs = (DateTime.UtcNow.Ticks - started) / 10000;
			_resized = true;
		}
		catch ( Exception e )
		{
			Fail( host, e.Message );
		}
	}

	// Step 3: JPEG and base64, then the parts go one a frame
	void Encode( SuperuserHost host )
	{
		try
		{
			var source = _scaled ?? _frame;
			var started = DateTime.UtcNow.Ticks;
			var text = SuperuserScreenshotImage.Text( source.ToJpg( SuperuserScreenshotLimits.Quality ) );
			var encodeMs = (DateTime.UtcNow.Ticks - started) / 10000;
			var parts = SuperuserScreenshotParts.Split( text );
			if ( parts.Count == 0 ) throw new Exception( $"the image came to {text.Length} characters (at most {SuperuserScreenshotLimits.MaximumCharacters})" );
			Timings = $"frame {_frame.Width}x{_frame.Height}: read back {_readMs} ms, resize {_resizeMs} ms, encode {encodeMs} ms, each on its own frame";
			_details = Details( _width, _height, _readMs, _resizeMs + encodeMs );
			Release();
			_parts = parts;
		}
		catch ( Exception e )
		{
			Fail( host, e.Message );
		}
	}

	void Release()
	{
		if ( _scaled is not null ) _scaled.Dispose();
		if ( _frame is not null ) _frame.Dispose();
		_scaled = null;
		_frame = null;
		_resized = false;
	}

	static string Details( int width, int height, long captureMs, long encodeMs )
	{
		var json = new JsonObject();
		json["width"] = JsonValue.Create( width );
		json["height"] = JsonValue.Create( height );
		json["captureMs"] = JsonValue.Create( captureMs );
		json["encodeMs"] = JsonValue.Create( encodeMs );
		return json.ToJsonString();
	}

	// One part a frame, so no single frame carries the whole image
	void Send( SuperuserHost host )
	{
		host.ScreenshotPart( _nonce, _sent, _parts.Count, _parts[_sent], _sent == 0 ? _details : "" );
		_sent++;
		if ( _sent >= _parts.Count ) Reset();
	}

	void Fail( SuperuserHost host, string why )
	{
		Detach();
		host.ScreenshotPart( _nonce, 0, 0, "", why ?? "" );
		Reset();
	}

	void Detach()
	{
		if ( _camera is not null && _camera.IsValid() && _list is not null ) _camera.RemoveCommandList( _list );
		_camera = null;
		_list = null;
	}

	void Reset()
	{
		_nonce = "";
		_parts = null;
		_details = "";
		_sent = 0;
		Release();
	}

	/// <summary>The machine stops answering (Superuser's object is going away).</summary>
	public void Stop()
	{
		Detach();
		Reset();
	}
}
