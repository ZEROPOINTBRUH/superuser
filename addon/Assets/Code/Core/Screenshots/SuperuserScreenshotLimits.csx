/// <summary>
/// Bounds on screenshots: the image a player's machine sends (size, encoding), how it travels (base64 text in parts,
/// within the answer time), how often staff may ask, and what the host keeps on disk.
/// </summary>
public static class SuperuserScreenshotLimits
{
	/// <summary>The image is scaled down to fit this box (pixels), keeping its shape.</summary>
	public const int MaximumWidth = 1280;
	public const int MaximumHeight = 1280;

	/// <summary>JPEG quality (0-100) the player's machine encodes at.</summary>
	public const int Quality = 80;

	/// <summary>The image travels as base64 text in parts of this many characters (the last may be shorter).</summary>
	public const int PartCharacters = 60000;

	/// <summary>The most base64 characters an image may take (768 KB of JPEG).</summary>
	public const int MaximumCharacters = 1048576;

	/// <summary>The most parts an image may come in (<see cref="MaximumCharacters"/> / <see cref="PartCharacters"/>, rounded up).</summary>
	public const int MaximumParts = 18;

	/// <summary>Seconds a player's machine has to send the whole image; after that it counts as "no answer".</summary>
	public const float AnswerSeconds = 20f;

	/// <summary>Seconds a staff member's machine waits for an image the host is sending before giving up.</summary>
	public const float ReceiveSeconds = 30f;

	/// <summary>Requests: each staff member (or the modules together) may ask this many at once, then one more every <see cref="StaffRefillSeconds"/>.</summary>
	public const int StaffBurst = 4;
	public const float StaffRefillSeconds = 15f;

	/// <summary>Each player may be asked this many times at once, then once more every <see cref="TargetRefillSeconds"/>.</summary>
	public const int TargetBurst = 2;
	public const float TargetRefillSeconds = 30f;

	/// <summary>The host keeps at most this many screenshots (answers and "no answer" records), oldest removed first.</summary>
	public const int MaximumKept = 200;

	/// <summary>And at most this many characters of images (64M, about 64 MB on disk as base64), oldest removed first.</summary>
	public const long MaximumKeptCharacters = 67108864;

	/// <summary>Screenshots per page when staff list a player's.</summary>
	public const int PageSize = 20;

	/// <summary>A request's reason, as long as a moderation reason may be.</summary>
	public const int MaximumReason = 256;

	/// <summary>The most characters a reason may take once JSON escapes it (every character past ASCII becomes \uXXXX).</summary>
	public const int MaximumReasonEncoded = 1536;

	/// <summary>The most characters a staff machine's request (take, list, fetch, delete) may have: a whole encoded reason fits.</summary>
	public const int MaximumAsk = 4096;

	/// <summary>The most characters of the capture details a player's machine sends with the first part.</summary>
	public const int MaximumDetails = 512;

	/// <summary>Seconds of grace for Undo after staff delete a screenshot, before the host is asked to delete it.</summary>
	public const float DeleteUndoSeconds = 8f;

	/// <summary>Seconds the viewer waits past <see cref="AnswerSeconds"/> for the host to say how a request ended.</summary>
	public const float AnswerMarginSeconds = 10f;

	/// <summary>
	/// <c>reason</c> cut before it is sent: at most <see cref="MaximumReason"/> characters and at most
	/// <see cref="MaximumReasonEncoded"/> once escaped, never between the halves of a character outside the BMP.
	/// </summary>
	public static string FitReason( string reason )
	{
		var text = reason ?? "";
		var encoded = 0;
		var end = 0;
		while ( end < text.Length && end < MaximumReason )
		{
			var pair = char.IsHighSurrogate( text[end] ) && end + 1 < text.Length && char.IsLowSurrogate( text[end + 1] );
			var units = pair ? 2 : 1;
			var cost = pair ? 12 : Encoded( text[end] );
			if ( end + units > MaximumReason || encoded + cost > MaximumReasonEncoded ) break;
			encoded += cost;
			end += units;
		}

		return end == text.Length ? text : text.Substring( 0, end );
	}

	/// <summary>Characters one UTF-16 unit takes in JSON at most (the engine's encoder escapes markup and everything past ASCII as \uXXXX).</summary>
	public static int Encoded( char c )
	{
		if ( c < ' ' || c > '~' || c == '"' || c == '\\' || c == '<' || c == '>' || c == '&' || c == '\'' || c == '+' || c == '`' ) return 6;
		return 1;
	}
}
