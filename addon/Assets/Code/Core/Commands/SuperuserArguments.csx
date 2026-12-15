/// <summary>
/// A command's parsed argument values by name. Reading a value that wasn't given, or as the wrong kind, throws:
/// check optional ones with <see cref="Has"/>.
/// </summary>
public sealed class SuperuserArguments
{
	Dictionary<string, string> _texts = new Dictionary<string, string>();
	Dictionary<string, long> _integers = new Dictionary<string, long>();
	Dictionary<string, double> _numbers = new Dictionary<string, double>();
	Dictionary<string, bool> _booleans = new Dictionary<string, bool>();
	Dictionary<string, SuperuserDuration> _durations = new Dictionary<string, SuperuserDuration>();
	Dictionary<string, string> _players = new Dictionary<string, string>();

	public bool Has( string name ) => _texts.ContainsKey( name ) || _integers.ContainsKey( name ) || _numbers.ContainsKey( name )
		|| _booleans.ContainsKey( name ) || _durations.ContainsKey( name ) || _players.ContainsKey( name );

	/// <summary>A text or choice argument (a choice as declared, whatever case was typed).</summary>
	public string Text( string name )
	{
		Require( _texts.ContainsKey( name ), name );
		return _texts[name];
	}

	public long Integer( string name )
	{
		Require( _integers.ContainsKey( name ), name );
		return _integers[name];
	}

	public double Number( string name )
	{
		Require( _numbers.ContainsKey( name ), name );
		return _numbers[name];
	}

	public bool Boolean( string name )
	{
		Require( _booleans.ContainsKey( name ), name );
		return _booleans[name];
	}

	public SuperuserDuration Duration( string name )
	{
		Require( _durations.ContainsKey( name ), name );
		return _durations[name];
	}

	/// <summary>The Steam ID a player argument resolved to.</summary>
	public string Player( string name )
	{
		Require( _players.ContainsKey( name ), name );
		return _players[name];
	}

	public void PutText( string name, string value ) => _texts[name] = value;
	public void PutInteger( string name, long value ) => _integers[name] = value;
	public void PutNumber( string name, double value ) => _numbers[name] = value;
	public void PutBoolean( string name, bool value ) => _booleans[name] = value;
	public void PutDuration( string name, SuperuserDuration value ) => _durations[name] = value;
	public void PutPlayer( string name, string steamId ) => _players[name] = steamId;

	static void Require( bool present, string name )
	{
		if ( !present ) throw new Exception( $"Argument '{name}' wasn't given or has another kind." );
	}
}
