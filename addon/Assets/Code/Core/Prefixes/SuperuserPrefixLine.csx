/// <summary>
/// One player's prefixed name, kept up to date frame by frame: the template's literal text plain, the tag and the
/// name through their keyframes. A part whose effect is missing or failed draws plain white, so a broken script never
/// hides a name, and a part whose keyframes aren't ready yet draws plain. <see cref="Update"/> compares keyframe keys;
/// the text is put together when it changed, from markup each keyframe builds once (shared by every player wearing the
/// same tag).
/// </summary>
public sealed class SuperuserPrefixLine
{
	List<string> _pieces = new List<string>();
	List<string> _literalMarkup = new List<string>();
	SuperuserPrefixKeyframes _tag;
	SuperuserPrefixKeyframes _name;
	bool _hasTag;
	bool _hasName;
	long _tagKey = long.MaxValue;
	long _nameKey = long.MaxValue;

	/// <summary>
	/// What to draw: the prefix's template, and keyframes for the tag and for the player's name (either may be shared
	/// with other players when its effect doesn't read <c>seed</c> or <c>%name%</c>).
	/// </summary>
	public void Set( SuperuserPrefix prefix, SuperuserPrefixKeyframes tag, SuperuserPrefixKeyframes name, string playerName )
	{
		_pieces = SuperuserPrefixTemplate.Split( prefix.Template );
		_literalMarkup.Clear();
		var runs = new SuperuserPrefixRuns();
		foreach ( var piece in _pieces )
		{
			runs.Clear();
			runs.Add( piece, SuperuserPrefixColor.White, 0, false, false );
			_literalMarkup.Add( runs.Markup() );
		}

		_tag = tag;
		_name = name;
		_hasTag = prefix.Tag.Length > 0;
		_hasName = !string.IsNullOrEmpty( playerName );
		_tagKey = long.MaxValue;
		_nameKey = long.MaxValue;
	}

	/// <summary>
	/// Brings the line to <c>time</c>; true when it looks different from the last update. A live part runs its script
	/// only if <c>budget</c> allows, otherwise it keeps its last drawing until a later frame.
	/// </summary>
	public bool Update( double time, SuperuserPrefixBudget budget )
	{
		var tagKey = Next( _tag, _tagKey, time, budget );
		var nameKey = Next( _name, _nameKey, time, budget );
		if ( tagKey == _tagKey && nameKey == _nameKey ) return false;
		_tagKey = tagKey;
		_nameKey = nameKey;
		return true;
	}

	static long Next( SuperuserPrefixKeyframes frames, long current, double time, SuperuserPrefixBudget budget )
	{
		var key = frames.Key( time );
		if ( key == current || frames.Ensure( key, budget ) ) return key;
		return current == long.MaxValue ? SuperuserPrefixKeyframes.PlainKey : current;
	}

	/// <summary>The line as of the last update, as rich-label markup.</summary>
	public string Markup() => Compose( true );

	/// <summary>The line as of the last update, as plain text.</summary>
	public string Plain() => Compose( false );

	/// <summary>The tag's and the name's keyframe keys as of the last update: equal keys draw the same line, so callers can keep each line they composed.</summary>
	public long TagKey => _tagKey;
	public long NameKey => _nameKey;

	/// <summary>How many distinct frames the tag's and the name's loops have (0 until ready or for a live part), so callers know whether keeping each pair stays small.</summary>
	public int TagFrames => _tag is null ? 0 : _tag.FrameCount;
	public int NameFrames => _name is null ? 0 : _name.FrameCount;

	/// <summary>The line as of the last update, as styled runs for custom drawing.</summary>
	public void Fill( SuperuserPrefixRuns runs )
	{
		runs.Clear();
		foreach ( var piece in _pieces )
		{
			var isTag = piece == SuperuserPrefixTemplate.Prefix;
			var isName = piece == SuperuserPrefixTemplate.Name;
			if ( isTag && _hasTag ) _tag.Append( _tagKey, runs );
			else if ( isName && _hasName ) _name.Append( _nameKey, runs );
			else if ( !isTag && !isName ) runs.Add( piece, SuperuserPrefixColor.White, 0, false, false );
		}
	}

	string Compose( bool markup )
	{
		var text = new StringBuilder();
		for ( var index = 0; index < _pieces.Count; index++ )
		{
			var piece = _pieces[index];
			var isTag = piece == SuperuserPrefixTemplate.Prefix;
			var isName = piece == SuperuserPrefixTemplate.Name;
			if ( isTag && _hasTag ) text.Append( markup ? _tag.Markup( _tagKey ) : _tag.Plain( _tagKey ) );
			else if ( isName && _hasName ) text.Append( markup ? _name.Markup( _nameKey ) : _name.Plain( _nameKey ) );
			else if ( !isTag && !isName ) text.Append( markup ? _literalMarkup[index] : piece );
		}

		return text.ToString();
	}
}
