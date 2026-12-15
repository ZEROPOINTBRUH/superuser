/// <summary>
/// Screenshot images as they travel and are kept: JPEG bytes as base64 text (made and read by the engine's JSON, so no
/// script loop touches a byte), decoded to check them on the host and to show them on staff machines.
/// </summary>
public static class SuperuserScreenshotImage
{
	/// <summary>Bytes as base64 text.</summary>
	public static string Text( byte[] bytes )
	{
		var json = Sandbox.Json.Serialize( bytes );
		return json.Length < 2 ? "" : json.Substring( 1, json.Length - 2 );
	}

	/// <summary>Base64 text as bytes; throws when it isn't base64 (<see cref="SuperuserScreenshotParts"/> already refused quotes and backslashes).</summary>
	public static byte[] Bytes( string text ) => Sandbox.Json.Deserialize<byte[]>( "\"" + text + "\"" );

	/// <summary>
	/// Null when <c>text</c> is a whole baseline JPEG of exactly <c>width</c> × <c>height</c> that decodes; else what is
	/// wrong. The header is read first (<see cref="SuperuserScreenshotJpeg"/>): nothing else reaches the decoder.
	/// </summary>
	public static string Check( string text, int width, int height )
	{
		Bitmap bitmap = null;
		try
		{
			var bytes = Bytes( text );
			var problem = SuperuserScreenshotJpeg.Problem( bytes, width, height );
			if ( problem is not null ) return problem;
			bitmap = Bitmap.CreateFromBytes( bytes );
			if ( bitmap is null ) return "it doesn't decode as an image";
			if ( bitmap.Width != width || bitmap.Height != height ) return $"an image of {bitmap.Width}x{bitmap.Height}, not {width}x{height}";
			return null;
		}
		catch ( Exception e )
		{
			return "it doesn't decode as an image (" + e.Message + ")";
		}
		finally
		{
			if ( bitmap is not null ) bitmap.Dispose();
		}
	}

	/// <summary>A texture to show, or null when the text isn't a JPEG of the record's size or doesn't decode (checked as on the host).</summary>
	public static Texture Show( string text, int width, int height )
	{
		Bitmap bitmap = null;
		try
		{
			var bytes = Bytes( text );
			var problem = SuperuserScreenshotJpeg.Problem( bytes, width, height );
			if ( problem is not null )
			{
				Log.Warning( "Superuser: a screenshot wasn't shown: " + problem );
				return null;
			}

			bitmap = Bitmap.CreateFromBytes( bytes );
			return bitmap is null ? null : bitmap.ToTexture( false );
		}
		catch ( Exception e )
		{
			Log.Warning( "Superuser: a screenshot couldn't be shown: " + e.Message );
			return null;
		}
		finally
		{
			if ( bitmap is not null ) bitmap.Dispose();
		}
	}
}
