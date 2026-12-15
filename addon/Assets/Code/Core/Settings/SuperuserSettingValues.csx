/// <summary>
/// One module's saved settings (superuser/modules/&lt;id&gt;/settings): the server value of each changed setting, rank
/// overrides (a rank's own value of a setting), and named presets (a value for each setting at the time it was saved).
/// Values are canonical text (see <see cref="SuperuserSettingDefinition"/>); a key left out uses the declared
/// default. Keys of settings no longer declared are kept, so a module switched off loses nothing. Reads don't
/// allocate: numbers are parsed once, when a value is set.
/// </summary>
public sealed class SuperuserSettingValues
{
	public const int MaximumKeys = 512;
	public const int MaximumOverrides = 2048;
	public const int MaximumPresets = 32;

	Dictionary<string, string> _values = new Dictionary<string, string>();
	Dictionary<string, double> _numbers = new Dictionary<string, double>();
	Dictionary<string, Dictionary<string, string>> _overrides = new Dictionary<string, Dictionary<string, string>>();
	Dictionary<string, Dictionary<string, double>> _overrideNumbers = new Dictionary<string, Dictionary<string, double>>();
	Dictionary<string, Dictionary<string, string>> _presets = new Dictionary<string, Dictionary<string, string>>();
	int _overrideCount;

	/// <summary>The saved server value, or null when it is the default.</summary>
	public string Value( string key ) => _values.ContainsKey( key ) ? _values[key] : null;

	/// <summary>The saved server value as a number (see <see cref="SuperuserSettingDefinition.NumberOf"/>); NaN when there is none.</summary>
	public double Number( string key ) => _numbers.ContainsKey( key ) ? _numbers[key] : double.NaN;

	/// <summary>The rank's own value, or null when it has none.</summary>
	public string Override( string key, string rank )
	{
		if ( !_overrides.ContainsKey( key ) ) return null;
		var ranks = _overrides[key];
		return ranks.ContainsKey( rank ) ? ranks[rank] : null;
	}

	public double OverrideNumber( string key, string rank )
	{
		if ( !_overrideNumbers.ContainsKey( key ) ) return double.NaN;
		var ranks = _overrideNumbers[key];
		return ranks.ContainsKey( rank ) ? ranks[rank] : double.NaN;
	}

	/// <summary>Whether any rank overrides this setting (checked before walking a player's ranks).</summary>
	public bool HasOverrides( string key ) => _overrides.ContainsKey( key );

	/// <summary>The keys with a saved server value (a copy, sorted).</summary>
	public List<string> Keys() => Sorted( _values.Keys );

	/// <summary>The keys any rank overrides (a copy, sorted).</summary>
	public List<string> OverriddenKeys() => Sorted( _overrides.Keys );

	/// <summary>The ranks overriding a setting (a copy, sorted).</summary>
	public List<string> OverrideRanks( string key ) => _overrides.ContainsKey( key ) ? Sorted( _overrides[key].Keys ) : new List<string>();

	/// <summary>
	/// Sets the server value (<c>rank</c> "") or a rank's override; <c>value</c> null removes it. Throws past the caps
	/// or on a malformed key, rank or value; nothing changes then.
	/// </summary>
	public void Set( string key, string rank, string value )
	{
		if ( !SuperuserKey.IsValid( key ) ) throw new Exception( $"Setting '{key}' must be a lowercase key." );
		if ( value is not null && value.Length > SuperuserSettingDefinition.MaximumValueLength ) throw new Exception( $"The value of {key} is too long." );
		if ( rank == "" )
		{
			SetValue( key, value );
			return;
		}

		if ( !SuperuserKey.IsValid( rank ) ) throw new Exception( $"Rank '{rank}' must be a lowercase key." );
		SetOverride( key, rank, value );
	}

	void SetValue( string key, string value )
	{
		if ( value is null )
		{
			_values.Remove( key );
			_numbers.Remove( key );
			return;
		}

		if ( !_values.ContainsKey( key ) && _values.Count >= MaximumKeys ) throw new Exception( $"A module keeps at most {MaximumKeys} setting values." );
		_values[key] = value;
		_numbers[key] = SuperuserSettingDefinition.NumberOf( value );
	}

	void SetOverride( string key, string rank, string value )
	{
		var had = Override( key, rank ) is not null;
		if ( value is null )
		{
			if ( !had ) return;
			_overrides[key].Remove( rank );
			_overrideNumbers[key].Remove( rank );
			_overrideCount--;
			if ( _overrides[key].Count > 0 ) return;
			_overrides.Remove( key );
			_overrideNumbers.Remove( key );
			return;
		}

		if ( !had && _overrideCount >= MaximumOverrides ) throw new Exception( $"A module keeps at most {MaximumOverrides} rank overrides." );
		if ( !_overrides.ContainsKey( key ) )
		{
			_overrides[key] = new Dictionary<string, string>();
			_overrideNumbers[key] = new Dictionary<string, double>();
		}

		_overrides[key][rank] = value;
		_overrideNumbers[key][rank] = SuperuserSettingDefinition.NumberOf( value );
		if ( !had ) _overrideCount++;
	}

	// ---- Presets

	/// <summary>The saved presets' names (a copy, sorted).</summary>
	public List<string> PresetNames() => Sorted( _presets.Keys );

	public bool HasPreset( string name ) => _presets.ContainsKey( name );

	/// <summary>A saved preset's values by key (a copy); null when there is none.</summary>
	public Dictionary<string, string> Preset( string name ) => _presets.ContainsKey( name ) ? new Dictionary<string, string>( _presets[name] ) : null;

	/// <summary>Saves (or replaces) a preset; <c>values</c> null deletes it. Throws past the caps.</summary>
	public void SetPreset( string name, Dictionary<string, string> values )
	{
		if ( !SuperuserKey.IsValid( name ) ) throw new Exception( $"Preset '{name}' must be a lowercase word." );
		if ( values is null )
		{
			_presets.Remove( name );
			return;
		}

		// The preset kept to undo a load doesn't count
		var saved = _presets.Count - (_presets.ContainsKey( SuperuserSettingRegistry.PreviousPreset ) ? 1 : 0);
		if ( !_presets.ContainsKey( name ) && name != SuperuserSettingRegistry.PreviousPreset && saved >= MaximumPresets )
			throw new Exception( $"A module keeps at most {MaximumPresets} presets." );
		if ( values.Count > MaximumKeys ) throw new Exception( $"A preset holds at most {MaximumKeys} values." );
		foreach ( var key in values.Keys )
		{
			if ( !SuperuserKey.IsValid( key ) ) throw new Exception( $"Setting '{key}' must be a lowercase key." );
			if ( values[key] is null || values[key].Length > SuperuserSettingDefinition.MaximumValueLength ) throw new Exception( $"The value of {key} is missing or too long." );
		}

		_presets[name] = new Dictionary<string, string>( values );
	}

	/// <summary>An independent in-memory copy of every saved value, rank override and preset.</summary>
	public SuperuserSettingValues Clone()
	{
		var copy = new SuperuserSettingValues();
		foreach ( var key in _values.Keys )
		{
			copy._values[key] = _values[key];
			if ( _numbers.ContainsKey( key ) ) copy._numbers[key] = _numbers[key];
		}

		foreach ( var key in _overrides.Keys )
		{
			copy._overrides[key] = new Dictionary<string, string>( _overrides[key] );
			if ( _overrideNumbers.ContainsKey( key ) ) copy._overrideNumbers[key] = new Dictionary<string, double>( _overrideNumbers[key] );
		}

		foreach ( var name in _presets.Keys ) copy._presets[name] = new Dictionary<string, string>( _presets[name] );
		copy._overrideCount = _overrideCount;
		return copy;
	}

	static List<string> Sorted( IEnumerable<string> keys )
	{
		var list = keys.ToList();
		list.Sort( ( a, b ) => string.CompareOrdinal( a, b ) );
		return list;
	}
}
