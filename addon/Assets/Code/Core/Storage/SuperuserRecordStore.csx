/// <summary>
/// A small binary journal: each record is a length-prefixed UTF-16 string. Engine-free, so tests can round-trip
/// bytes without the file system. The host writes the bytes through its existing store.
/// </summary>
public static class SuperuserRecordStore
{
	public const byte Version = 1;

	public static byte[] Write( List<string> records )
	{
		var payload = new List<byte> { Version };
		foreach ( var record in records ?? new List<string>() )
		{
			var text = record ?? "";
			if ( text.Length > 32767 ) throw new Exception( "A record is at most 32767 characters." );
			payload.Add( (byte)(text.Length & 255) );
			payload.Add( (byte)((text.Length >> 8) & 255) );
			for ( var i = 0; i < text.Length; i++ )
			{
				payload.Add( (byte)(text[i] & 255) );
				payload.Add( (byte)(text[i] >> 8) );
			}
		}
		return payload.ToArray();
	}

	public static List<string> Read( byte[] data )
	{
		var records = new List<string>();
		if ( data is null || data.Length == 0 ) return records;
		if ( data[0] != Version ) throw new Exception( "This record file is from another version." );
		var at = 1;
		while ( at + 2 <= data.Length )
		{
			var length = data[at] | (data[at + 1] << 8);
			at += 2;
			if ( length < 0 || at + length * 2 > data.Length ) throw new Exception( "A record is cut off." );
			var chars = new char[length];
			for ( var i = 0; i < length; i++ )
			{
				chars[i] = (char)(data[at] | (data[at + 1] << 8));
				at += 2;
			}
			records.Add( new string( chars ) );
		}
		if ( at != data.Length ) throw new Exception( "A record is cut off." );
		return records;
	}
}
