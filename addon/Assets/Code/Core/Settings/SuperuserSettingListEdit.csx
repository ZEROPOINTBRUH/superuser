/// <summary>
/// One server-list edit against the value in effect now. Commit Value only when Problem is null;
/// undo with the opposite edit of Item, never a snapshot of the list.
/// </summary>
public sealed class SuperuserSettingListEdit
{
	public string Problem { get; private set; }
	public bool NoChange { get; private set; }
	public string Value { get; private set; }
	public string Item { get; private set; }

	public SuperuserSettingListEdit( SuperuserSettingRegistry registry, SuperuserSettingDefinition definition, string text, bool add )
	{
		var key = definition.Key;
		if ( definition.Kind != SuperuserSettingDefinition.List )
		{
			Problem = $"{key} isn't a list.";
			return;
		}

		Item = (text ?? "").Trim();
		if ( Item == "" || text.Contains( ',' ) || text.Contains( ';' ) || text.Contains( '\r' ) || text.Contains( '\n' )
			|| text.Contains( '\u2028' ) || text.Contains( '\u2029' ) )
		{
			Problem = $"Give one non-empty item of {key}, without separators.";
			return;
		}

		// The command parser rejects controls. Also check the setting's own item limit before assembling a new value.
		Problem = definition.Refusal( text );
		if ( Problem is not null ) return;
		var current = registry.Value( key );
		var blocklist = SuperuserSettingDefinition.IsBlocklist( key );
		// Older block-lists can pack several entries into one comma-delimited field.
		if ( blocklist ) current = current.Replace( ';', ',' );
		var entries = current.Split( ',' );
		var index = Find( entries, Item, blocklist );
		if ( add == (index >= 0) )
		{
			NoChange = true;
			Problem = add ? $"{Item} is already in {key}." : $"{Item} is no longer in {key}.";
			return;
		}

		var next = current;
		if ( add ) next = current == "" ? Item : current + "," + Item;
		else
		{
			string stored = entries[index];
			Item = stored.Trim();
			entries[index] = "";
			next = string.Join( ",", entries );
		}

		Problem = definition.Refusal( next );
		if ( Problem is null ) Value = definition.Canonical( next );
	}

	// Prefer the exact spelling if an older list contains two differently cased entries.
	static int Find( string[] entries, string item, bool ignoreCase )
	{
		var lower = ignoreCase ? item.ToLowerInvariant() : "";
		var match = -1;
		for ( int i = 0; i < entries.Length; i++ )
		{
			string entry = entries[i];
			var name = entry.Trim();
			if ( name == item ) return i;
			if ( ignoreCase && match < 0 && name.ToLowerInvariant() == lower ) match = i;
		}
		return match;
	}
}
