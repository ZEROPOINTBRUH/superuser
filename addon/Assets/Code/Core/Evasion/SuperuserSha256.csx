/// <summary>
/// SHA-256 of ASCII text, written out for scripts (no hashing API reaches them). Used for salted network hashes; the
/// input is a few dozen characters, a block or two.
/// </summary>
public static class SuperuserSha256
{
	const int MaximumLength = 1024;

	/// <summary>The digest as 64 lowercase hex digits. Throws for text that isn't ASCII or is longer than 1024 characters.</summary>
	public static string Hex( string text )
	{
		if ( text is null || text.Length > MaximumLength ) throw new Exception( $"Hash at most {MaximumLength} characters." );
		foreach ( var character in text )
			if ( character > '\u007f' ) throw new Exception( "Only ASCII text is hashed." );

		var state = new uint[] { 0x6a09e667, 0xbb67ae85, 0x3c6ef372, 0xa54ff53a, 0x510e527f, 0x9b05688c, 0x1f83d9ab, 0x5be0cd19 };
		var rounds = Rounds();
		var schedule = new uint[64];
		var blocks = (text.Length + 9 + 63) / 64;
		for ( var block = 0; block < blocks; block++ )
		{
			for ( var t = 0; t < 16; t++ )
			{
				var at = block * 64 + t * 4;
				schedule[t] = (Byte( text, at, blocks ) << 24) | (Byte( text, at + 1, blocks ) << 16) | (Byte( text, at + 2, blocks ) << 8) | Byte( text, at + 3, blocks );
			}

			for ( var t = 16; t < 64; t++ )
			{
				var a = schedule[t - 15];
				var b = schedule[t - 2];
				var s0 = Rotate( a, 7 ) ^ Rotate( a, 18 ) ^ (a >> 3);
				var s1 = Rotate( b, 17 ) ^ Rotate( b, 19 ) ^ (b >> 10);
				schedule[t] = schedule[t - 16] + s0 + schedule[t - 7] + s1;
			}

			Compress( state, schedule, rounds );
		}

		var hex = new StringBuilder();
		foreach ( var word in state ) hex.Append( word.ToString( "x8" ) );
		return hex.ToString();
	}

	static void Compress( uint[] state, uint[] schedule, uint[] rounds )
	{
		var a = state[0];
		var b = state[1];
		var c = state[2];
		var d = state[3];
		var e = state[4];
		var f = state[5];
		var g = state[6];
		var h = state[7];
		for ( var t = 0; t < 64; t++ )
		{
			var t1 = h + (Rotate( e, 6 ) ^ Rotate( e, 11 ) ^ Rotate( e, 25 )) + ((e & f) ^ (~e & g)) + rounds[t] + schedule[t];
			var t2 = (Rotate( a, 2 ) ^ Rotate( a, 13 ) ^ Rotate( a, 22 )) + ((a & b) ^ (a & c) ^ (b & c));
			h = g;
			g = f;
			f = e;
			e = d + t1;
			d = c;
			c = b;
			b = a;
			a = t1 + t2;
		}

		state[0] += a;
		state[1] += b;
		state[2] += c;
		state[3] += d;
		state[4] += e;
		state[5] += f;
		state[6] += g;
		state[7] += h;
	}

	// Byte `index` of the padded message: the text, 0x80, zeros, then the length in bits (big-endian, last 8 bytes)
	static uint Byte( string text, int index, int blocks )
	{
		if ( index < text.Length ) return text[index];
		if ( index == text.Length ) return 0x80;
		var fromEnd = blocks * 64 - 1 - index;
		if ( fromEnd >= 8 ) return 0;
		return (uint)((((long)text.Length * 8) >> (8 * fromEnd)) & 0xff);
	}

	static uint Rotate( uint value, int bits ) => (value >> bits) | (value << (32 - bits));

	// The round constants; made per call, since static arrays in script classes break on hotload
	static uint[] Rounds() => new uint[]
	{
		0x428a2f98, 0x71374491, 0xb5c0fbcf, 0xe9b5dba5, 0x3956c25b, 0x59f111f1, 0x923f82a4, 0xab1c5ed5,
		0xd807aa98, 0x12835b01, 0x243185be, 0x550c7dc3, 0x72be5d74, 0x80deb1fe, 0x9bdc06a7, 0xc19bf174,
		0xe49b69c1, 0xefbe4786, 0x0fc19dc6, 0x240ca1cc, 0x2de92c6f, 0x4a7484aa, 0x5cb0a9dc, 0x76f988da,
		0x983e5152, 0xa831c66d, 0xb00327c8, 0xbf597fc7, 0xc6e00bf3, 0xd5a79147, 0x06ca6351, 0x14292967,
		0x27b70a85, 0x2e1b2138, 0x4d2c6dfc, 0x53380d13, 0x650a7354, 0x766a0abb, 0x81c2c92e, 0x92722c85,
		0xa2bfe8a1, 0xa81a664b, 0xc24b8b70, 0xc76c51a3, 0xd192e819, 0xd6990624, 0xf40e3585, 0x106aa070,
		0x19a4c116, 0x1e376c08, 0x2748774c, 0x34b0bcb5, 0x391c0cb3, 0x4ed8aa4a, 0x5b9cca4f, 0x682e6ff3,
		0x748f82ee, 0x78a5636f, 0x84c87814, 0x8cc70208, 0x90befffa, 0xa4506ceb, 0xbef9a3f7, 0xc67178f2,
	};
}
