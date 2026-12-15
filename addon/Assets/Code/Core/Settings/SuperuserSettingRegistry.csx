/// <summary>
/// The settings the running modules declared, their presets, and the values in effect: the saved value when it
/// still fits the declaration, else the default; per rank, a rank's override when it fits. <see cref="Refresh"/>
/// works the effective values out again after a change or a load; reads (<see cref="Value"/>, <see cref="ValueFor"/>
/// and the number forms) are dictionary lookups that don't allocate, for event paths.
/// </summary>
public sealed class SuperuserSettingRegistry
{
	public const int MaximumSettings = 2048;
	public const int MaximumPerModule = 512;
	public const int MaximumDeclaredPresets = 16;

	/// <summary>The preset Superuser saves before loading another, so the load can be undone.</summary>
	public const string PreviousPreset = "previous";

	Dictionary<string, SuperuserSettingDefinition> _definitions = new Dictionary<string, SuperuserSettingDefinition>();
	List<string> _order = new List<string>();
	Dictionary<string, string> _current = new Dictionary<string, string>();
	Dictionary<string, double> _numbers = new Dictionary<string, double>();
	Dictionary<string, Dictionary<string, string>> _overrides = new Dictionary<string, Dictionary<string, string>>();
	Dictionary<string, Dictionary<string, double>> _overrideNumbers = new Dictionary<string, Dictionary<string, double>>();
	Dictionary<string, Dictionary<string, Dictionary<string, string>>> _presets = new Dictionary<string, Dictionary<string, Dictionary<string, string>>>();
	Dictionary<string, List<string>> _presetOrder = new Dictionary<string, List<string>>();
	Dictionary<string, int> _perModule = new Dictionary<string, int>();

	public int Count => _order.Count;

	/// <summary>Adds a module's setting; throws when the key is taken or past the caps.</summary>
	public void Declare( SuperuserSettingDefinition definition, SuperuserSettingsFiles files )
	{
		if ( _definitions.ContainsKey( definition.Key ) ) throw new Exception( $"Setting '{definition.Key}' is declared twice." );
		if ( _order.Count >= MaximumSettings ) throw new Exception( $"At most {MaximumSettings} settings." );
		var count = _perModule.ContainsKey( definition.Module ) ? _perModule[definition.Module] : 0;
		if ( count >= MaximumPerModule ) throw new Exception( $"A module declares at most {MaximumPerModule} settings." );
		_definitions[definition.Key] = definition;
		_order.Add( definition.Key );
		_perModule[definition.Module] = count + 1;
		Refresh( files, definition.Key );
	}

	/// <summary>A value of one of the module's declared settings in a preset it declares (lenient, standard, strict...).</summary>
	public void DeclarePreset( string module, string preset, string key, string value )
	{
		if ( !SuperuserKey.IsValid( preset ) || preset.Contains( "." ) || preset == PreviousPreset )
			throw new Exception( $"Preset '{preset}' must be one lowercase word other than '{PreviousPreset}'." );
		var definition = Definition( key );
		if ( definition is null || definition.Module != module ) throw new Exception( $"Preset '{preset}': declare setting '{key}' first (one of {module}'s)." );
		var refused = definition.Refusal( value );
		if ( refused is not null ) throw new Exception( $"Preset '{preset}': {refused}" );
		if ( !_presets.ContainsKey( module ) )
		{
			_presets[module] = new Dictionary<string, Dictionary<string, string>>();
			_presetOrder[module] = new List<string>();
		}

		if ( !_presets[module].ContainsKey( preset ) )
		{
			if ( _presetOrder[module].Count >= MaximumDeclaredPresets ) throw new Exception( $"A module declares at most {MaximumDeclaredPresets} presets." );
			_presets[module][preset] = new Dictionary<string, string>();
			_presetOrder[module].Add( preset );
		}

		_presets[module][preset][key] = definition.Canonical( value );
	}

	/// <summary>Forgets everything a module declared (it stopped).</summary>
	public void Unregister( string module )
	{
		for ( var i = _order.Count - 1; i >= 0; i-- )
		{
			var key = _order[i];
			if ( _definitions[key].Module != module ) continue;
			_order.RemoveAt( i );
			_definitions.Remove( key );
			_current.Remove( key );
			_numbers.Remove( key );
			_overrides.Remove( key );
			_overrideNumbers.Remove( key );
		}

		_presets.Remove( module );
		_presetOrder.Remove( module );
		_perModule.Remove( module );
	}

	public SuperuserSettingDefinition Definition( string key ) => key is not null && _definitions.ContainsKey( key ) ? _definitions[key] : null;

	/// <summary>The declared settings in the order declared, of one module or of all ("" or null).</summary>
	public List<SuperuserSettingDefinition> Definitions( string module )
	{
		var list = new List<SuperuserSettingDefinition>();
		foreach ( var key in _order )
			if ( string.IsNullOrEmpty( module ) || _definitions[key].Module == module ) list.Add( _definitions[key] );
		return list;
	}

	/// <summary>Works out the values in effect for one setting, or every setting of a module when <c>key</c> is its id.</summary>
	public void Refresh( SuperuserSettingsFiles files, string keyOrModule )
	{
		if ( _definitions.ContainsKey( keyOrModule ) )
		{
			RefreshOne( files, _definitions[keyOrModule] );
			return;
		}

		foreach ( var key in _order )
			if ( _definitions[key].Module == keyOrModule ) RefreshOne( files, _definitions[key] );
	}

	void RefreshOne( SuperuserSettingsFiles files, SuperuserSettingDefinition definition )
	{
		var key = definition.Key;
		var saved = files.Find( definition.Module );
		var value = saved is null ? null : saved.Value( key );
		_current[key] = value is not null && definition.Refusal( value ) is null ? definition.Canonical( value ) : definition.Default;
		_numbers[key] = SuperuserSettingDefinition.NumberOf( _current[key] );
		RefreshOverrides( definition, saved );
	}

	void RefreshOverrides( SuperuserSettingDefinition definition, SuperuserSettingValues saved )
	{
		var key = definition.Key;
		_overrides.Remove( key );
		_overrideNumbers.Remove( key );
		if ( saved is null || !saved.HasOverrides( key ) ) return;
		var ranks = new Dictionary<string, string>();
		var numbers = new Dictionary<string, double>();
		foreach ( var rank in saved.OverrideRanks( key ) )
		{
			var value = saved.Override( key, rank );
			if ( definition.Refusal( value ) is not null ) continue;
			ranks[rank] = definition.Canonical( value );
			numbers[rank] = SuperuserSettingDefinition.NumberOf( ranks[rank] );
		}

		if ( ranks.Count == 0 ) return;
		_overrides[key] = ranks;
		_overrideNumbers[key] = numbers;
	}

	// ---- Reads (no allocation)

	/// <summary>The server value in effect (canonical text). Throws when nothing declares the key.</summary>
	public string Value( string key )
	{
		if ( !_current.ContainsKey( key ) ) throw new Exception( $"No running module declares the setting '{key}'." );
		return _current[key];
	}

	/// <summary>The server value as a number: bool 1 or 0, NaN for text, choices and lists.</summary>
	public double Number( string key )
	{
		if ( !_numbers.ContainsKey( key ) ) throw new Exception( $"No running module declares the setting '{key}'." );
		return _numbers[key];
	}

	/// <summary>
	/// The value for a player whose ranks are <c>ranks</c>, highest immunity first (see
	/// <see cref="SuperuserRankResolver.SettingRanks"/>): the first rank with an override, else the server value.
	/// </summary>
	public string ValueFor( string key, List<string> ranks )
	{
		if ( !_overrides.ContainsKey( key ) || ranks is null ) return Value( key );
		var overrides = _overrides[key];
		foreach ( var rank in ranks )
			if ( overrides.ContainsKey( rank ) ) return overrides[rank];
		return Value( key );
	}

	public double NumberFor( string key, List<string> ranks )
	{
		if ( !_overrideNumbers.ContainsKey( key ) || ranks is null ) return Number( key );
		var overrides = _overrideNumbers[key];
		foreach ( var rank in ranks )
			if ( overrides.ContainsKey( rank ) ) return overrides[rank];
		return Number( key );
	}

	/// <summary>The ranks overriding a setting now, with their values (a copy).</summary>
	public Dictionary<string, string> Overrides( string key )
		=> _overrides.ContainsKey( key ) ? new Dictionary<string, string>( _overrides[key] ) : new Dictionary<string, string>();

	// ---- Presets

	/// <summary>
	/// Why the actor can't use a module's presets, or null: a preset sets every setting of its module, so where one of
	/// them is for owners only (Superuser's audit settings), only owners use its presets.
	/// </summary>
	public string PresetRefusal( string module, bool owner )
	{
		if ( owner ) return null;
		foreach ( var key in _order )
			if ( _definitions[key].Module == module && _definitions[key].OwnersOnly ) return $"Only owners can use the presets of {module}: {key} is for owners only.";
		return null;
	}

	/// <summary>A module's preset names: declared first (in order), then saved ones (sorted).</summary>
	public List<string> PresetNames( string module, SuperuserSettingsFiles files )
	{
		var names = _presetOrder.ContainsKey( module ) ? _presetOrder[module].ToList() : new List<string>();
		var saved = files.Find( module );
		if ( saved is null ) return names;
		foreach ( var name in saved.PresetNames() )
			if ( !names.Contains( name ) ) names.Add( name );
		return names;
	}

	public bool IsDeclaredPreset( string module, string name ) => _presets.ContainsKey( module ) && _presets[module].ContainsKey( name );

	/// <summary>A preset's values by key (declared, else saved; a copy), or null when the module has none by that name.</summary>
	public Dictionary<string, string> Preset( string module, string name, SuperuserSettingsFiles files )
	{
		if ( IsDeclaredPreset( module, name ) ) return new Dictionary<string, string>( _presets[module][name] );
		var saved = files.Find( module );
		return saved is null ? null : saved.Preset( name );
	}

	/// <summary>
	/// The first preset (declared, then saved) that matches the module's current server values in <c>group</c>
	/// ("" for every setting): it sets at least one declared setting there and each one it sets holds its value now.
	/// Settings a preset leaves out don't count. "" when none matches (custom).
	/// </summary>
	public string PresetOf( string module, string group, SuperuserSettingsFiles files )
	{
		foreach ( var name in PresetNames( module, files ) )
		{
			if ( name == PreviousPreset ) continue;
			if ( Matches( Preset( module, name, files ), module, group ?? "" ) ) return name;
		}

		return "";
	}

	/// <summary>Whether <paramref name="definition"/> belongs to <paramref name="group"/> (exact group title, or a dotted key prefix like "canticheat.speed").</summary>
	public static bool InGroup( SuperuserSettingDefinition definition, string module, string group )
	{
		if ( string.IsNullOrEmpty( group ) ) return true;
		if ( definition.Group == group ) return true;
		return group.StartsWith( module + "." ) && definition.Key.StartsWith( group + "." );
	}

	bool Matches( Dictionary<string, string> preset, string module, string group )
	{
		var compared = 0;
		foreach ( var key in preset.Keys )
		{
			var definition = Definition( key );
			if ( definition is null || definition.Module != module || !InGroup( definition, module, group ) ) continue;
			var value = preset[key];
			if ( definition.Refusal( value ) is not null || definition.Canonical( value ) != _current[key] ) return false;
			compared++;
		}

		return compared > 0;
	}
}
