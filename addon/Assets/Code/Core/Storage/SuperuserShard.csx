/// <summary>
/// One file of a <see cref="SuperuserShardList"/>: its items in order, and its copies on disk. Like every document it
/// has A/B copies (superuser/moderation/records-3.a.json, .b.json); the manifest names the copy and generation that
/// count, a save writes the other copy (<see cref="Stage"/>), and only the manifest that names it makes it count
/// (<see cref="Commit"/>), so a save cut short anywhere leaves the counted copy whole.
/// </summary>
public sealed class SuperuserShard
{
	List<SuperuserShardSlot> _slots = new List<SuperuserShardSlot>();
	string _stagedCopy;
	long _stagedGeneration;
	string _stagedText;
	// Loaded from a daily backup: neither copy on disk holds it
	bool _recovered;

	public long Id { get; private set; }

	/// <summary>The items' text length with their separators: what the file holds, its envelope aside.</summary>
	public int Chars { get; private set; }

	public int Count => _slots.Count;

	/// <summary>Changed since its counted copy (or never written): the next save writes it.</summary>
	public bool IsDirty { get; private set; }

	/// <summary>"a" or "b": the copy the manifest names; "" for a shard not saved yet.</summary>
	public string Copy { get; private set; }

	public long Generation { get; private set; }

	/// <summary>The counted copy's text (for the daily backup); null for a shard not saved yet.</summary>
	public string Text { get; private set; }

	/// <summary>Written and read back by this save, waiting for the manifest that names it.</summary>
	public bool IsStaged => _stagedText is not null;

	/// <summary>The next write goes to both copies: a new shard, or one loaded from a backup.</summary>
	public bool NeedsTwin => Copy == "" || _recovered;

	public SuperuserShard( long id, string copy, long generation, bool dirty )
	{
		Id = id;
		Copy = copy;
		Generation = generation;
		IsDirty = dirty;
	}

	public SuperuserShardSlot Slot( int index ) => _slots[index];

	/// <summary>The copy a save writes (never the counted one) and the generation it gets.</summary>
	public string WriteCopy => Copy == SuperuserDocumentCopies.CopyA ? SuperuserDocumentCopies.CopyB : SuperuserDocumentCopies.CopyA;

	public long WriteGeneration => Generation + 1;

	/// <summary>The copy and generation the next manifest names: the staged ones when this save wrote it.</summary>
	public string ManifestCopy => IsStaged ? _stagedCopy : Copy;

	public long ManifestGeneration => IsStaged ? _stagedGeneration : Generation;

	/// <summary>Whether <c>chars</c> more characters and one more item stay within the caps.</summary>
	public bool Fits( int chars, int items ) => _slots.Count + items <= SuperuserShardList.MaximumItems && Chars + chars <= SuperuserShardList.MaximumChars;

	/// <summary>An item read from this shard's file: no change.</summary>
	public void Loaded( SuperuserShardSlot slot )
	{
		_slots.Add( slot );
		slot.Place( this );
		Chars += slot.Text.Length + 1;
	}

	/// <summary>Adds an item at the end.</summary>
	public void Add( SuperuserShardSlot slot )
	{
		Loaded( slot );
		IsDirty = true;
	}

	/// <summary>An item here got new text.</summary>
	public void Changed( int oldLength, int newLength )
	{
		Chars += newLength - oldLength;
		IsDirty = true;
	}

	public void MarkDirty() => IsDirty = true;

	/// <summary>Drops the items no walk saw since <c>walk</c> began; returns them so the list forgets them too.</summary>
	public List<SuperuserShardSlot> RemoveUnseen( int walk )
	{
		var removed = new List<SuperuserShardSlot>();
		for ( var i = 0; i < _slots.Count; i++ )
			if ( _slots[i].Walk != walk ) removed.Add( _slots[i] );
		if ( removed.Count == 0 ) return removed;

		var kept = new List<SuperuserShardSlot>();
		Chars = 0;
		foreach ( var slot in _slots )
		{
			if ( slot.Walk != walk ) continue;
			kept.Add( slot );
			Chars += slot.Text.Length + 1;
		}

		_slots = kept;
		IsDirty = true;
		return removed;
	}

	/// <summary>Moves every item of <c>next</c> (the shard after this one) to the end of this one.</summary>
	public void Take( SuperuserShard next )
	{
		for ( var i = 0; i < next.Count; i++ ) Add( next.Slot( i ) );
		next.Clear();
	}

	/// <summary>Moves the items past the caps into <c>rest</c> (a new shard right after this one).</summary>
	public void Split( SuperuserShard rest )
	{
		var chars = 0;
		var keep = 0;
		while ( keep < _slots.Count && keep < SuperuserShardList.MaximumItems
			&& (keep == 0 || chars + _slots[keep].Text.Length + 1 <= SuperuserShardList.MaximumChars) )
		{
			chars += _slots[keep].Text.Length + 1;
			keep++;
		}

		for ( var i = keep; i < _slots.Count; i++ ) rest.Add( _slots[i] );
		_slots.RemoveRange( keep, _slots.Count - keep );
		Chars = chars;
		IsDirty = true;
	}

	/// <summary>The items' texts in order, for the file.</summary>
	public List<string> Texts()
	{
		var texts = new List<string>();
		foreach ( var slot in _slots ) texts.Add( slot.Text );
		return texts;
	}

	/// <summary>This save wrote and read back <c>text</c> as the other copy; it counts once a manifest names it.</summary>
	public void Stage( string text )
	{
		_stagedCopy = WriteCopy;
		_stagedGeneration = WriteGeneration;
		_stagedText = text;
	}

	/// <summary>The save didn't get to its manifest: the staged copy doesn't count, and the next save writes it again.</summary>
	public void Unstage() => _stagedText = null;

	/// <summary>A manifest naming the staged copy is saved: it is the counted copy now.</summary>
	public void Commit()
	{
		if ( !IsStaged ) return;
		Copy = _stagedCopy;
		Generation = _stagedGeneration;
		Text = _stagedText;
		_stagedText = null;
		_recovered = false;
		IsDirty = false;
	}

	/// <summary>The counted copy's text as read at load.</summary>
	public void Counted( string text ) => Text = text;

	/// <summary>Loaded from a daily backup: its text counts, and the next save writes both copies on disk.</summary>
	public void Recovered( string text )
	{
		Text = text;
		_recovered = true;
		IsDirty = true;
	}

	/// <summary>The manifest's copy didn't read and the other one was loaded instead: that one counts (the next save writes over the damaged one).</summary>
	public void CountedAs( string copy, long generation, string text )
	{
		Copy = copy;
		Generation = generation;
		Text = text;
	}

	void Clear()
	{
		_slots = new List<SuperuserShardSlot>();
		Chars = 0;
		IsDirty = true;
	}
}
