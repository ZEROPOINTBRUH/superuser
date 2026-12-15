/// <summary>
/// The screenshot JPEG as a hostile player's machine may send it, read before any decoder sees it: only a whole
/// baseline JPEG (start and end markers, SOF0 before the image data) whose frame is exactly the size the machine
/// announced, within <see cref="SuperuserScreenshotLimits.MaximumWidth"/> × <see cref="SuperuserScreenshotLimits.MaximumHeight"/>.
/// A decoder allocates from the frame header and fills a cut-short file, so a few hundred bytes could otherwise ask
/// the host for gigabytes; anything that isn't a JPEG never reaches the other image loaders. Reads a bounded number of
/// segments and allocates nothing.
/// </summary>
public static class SuperuserScreenshotJpeg
{
	// Segments before the frame header: what the engine's encoder writes (JFIF, quantisation tables) with room to spare
	const int MaximumHeaderSegments = 32;

	/// <summary>Null when <c>bytes</c> are a whole baseline JPEG of exactly <c>width</c> × <c>height</c>; else what is wrong.</summary>
	public static string Problem( byte[] bytes, int width, int height )
	{
		if ( bytes is null || bytes.Length < 4 || bytes[0] != 0xFF || bytes[1] != 0xD8 ) return "it isn't a JPEG";
		// A cut-short file would be decoded with its missing rows filled in
		if ( bytes[bytes.Length - 2] != 0xFF || bytes[bytes.Length - 1] != 0xD9 ) return "a JPEG cut short";
		if ( width < 1 || height < 1 || width > SuperuserScreenshotLimits.MaximumWidth || height > SuperuserScreenshotLimits.MaximumHeight )
			return $"a size of {width}x{height}";
		var at = 2;
		for ( var segment = 0; segment < MaximumHeaderSegments; segment++ )
		{
			if ( at + 4 > bytes.Length || bytes[at] != 0xFF ) return "a JPEG whose header is broken";
			var marker = bytes[at + 1];
			var length = (bytes[at + 2] << 8) | bytes[at + 3];
			if ( marker == 0xC0 ) return Frame( bytes, at, length, width, height );
			// Every other frame kind (extended, progressive, lossless, arithmetic, hierarchical) is refused
			if ( marker >= 0xC1 && marker <= 0xCF && marker != 0xC4 && marker != 0xC8 && marker != 0xCC || marker == 0xDE ) return "not a baseline JPEG";
			// Image data, the end or a marker without a length before any frame header
			if ( marker == 0xDA || marker == 0xD9 || marker == 0xD8 || marker == 0x01 || marker == 0xFF || marker >= 0xD0 && marker <= 0xD7 )
				return "a JPEG without a frame header";
			if ( length < 2 ) return "a JPEG whose header is broken";
			at += 2 + length;
		}

		return "a JPEG without a frame header";
	}

	// SOF0: length, 8-bit precision, height, width, 1-4 components of 3 bytes each
	static string Frame( byte[] bytes, int at, int length, int width, int height )
	{
		if ( at + 10 > bytes.Length || length < 11 || at + 2 + length > bytes.Length ) return "a JPEG whose frame header is broken";
		var components = bytes[at + 9];
		if ( bytes[at + 4] != 8 || components < 1 || components > 4 || length != 8 + 3 * components ) return "not a baseline JPEG";
		var frameHeight = (bytes[at + 5] << 8) | bytes[at + 6];
		var frameWidth = (bytes[at + 7] << 8) | bytes[at + 8];
		return frameWidth == width && frameHeight == height ? null : $"a JPEG of {frameWidth}x{frameHeight}, not {width}x{height}";
	}
}
