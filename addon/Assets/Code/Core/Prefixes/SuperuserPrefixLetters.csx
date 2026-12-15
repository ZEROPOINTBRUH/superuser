/// <summary>
/// A part's text split into letters once, so drawing it every frame allocates nothing. A letter is one character, or
/// a surrogate pair kept together so emoji survive. Only the first <see cref="MaximumLetters"/> letters are kept.
/// </summary>
public sealed class SuperuserPrefixLetters
{
	public const int MaximumLetters = 64;

	string[] _letters = new string[MaximumLetters];

	public string Text { get; private set; } = "";
	public int Count { get; private set; }

	public SuperuserPrefixLetters( string text )
	{
		Set( text );
	}

	public string Letter( int index ) => _letters[index];

	public void Set( string text )
	{
		text ??= "";
		Count = 0;
		var position = 0;
		while ( position < text.Length && Count < MaximumLetters )
		{
			var pair = char.IsHighSurrogate( text[position] ) && position + 1 < text.Length && char.IsLowSurrogate( text[position + 1] );
			var length = pair ? 2 : 1;
			_letters[Count] = text.Substring( position, length );
			Count++;
			position += length;
		}

		Text = position < text.Length ? text.Substring( 0, position ) : text;
	}
}
