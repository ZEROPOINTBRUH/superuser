/// <summary>The tokens of an effect script, in order: what each is, its exact text and where it sits in the source.</summary>
public sealed class SuperuserPrefixEffectTokens
{
	List<SuperuserPrefixEffectTokenKind> _kinds = new List<SuperuserPrefixEffectTokenKind>();
	List<string> _texts = new List<string>();
	List<int> _starts = new List<int>();
	List<int> _lengths = new List<int>();

	public int Count => _kinds.Count;

	public SuperuserPrefixEffectTokenKind Kind( int index ) => _kinds[index];

	public string Text( int index ) => _texts[index];

	public int Start( int index ) => _starts[index];

	public int Length( int index ) => _lengths[index];

	public void Add( SuperuserPrefixEffectTokenKind kind, string text, int start )
	{
		_kinds.Add( kind );
		_texts.Add( text );
		_starts.Add( start );
		_lengths.Add( text.Length );
	}
}
