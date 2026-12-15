/// <summary>
/// A bounded set of identifiers, least recently seen first: a value seen again moves to the end, and adding past the
/// cap drops the one seen longest ago. Empty values and values longer than
/// <see cref="SuperuserEvasionProfile.MaximumIdentifierLength"/> are ignored; lookups don't allocate.
/// </summary>
public sealed class SuperuserEvasionSeen
{
	int _capacity;
	List<string> _order = new List<string>();
	HashSet<string> _values = new HashSet<string>();

	public SuperuserEvasionSeen( int capacity )
	{
		if ( capacity < 1 ) throw new Exception( "A seen list holds at least one value." );
		_capacity = capacity;
	}

	public int Count => _order.Count;

	/// <summary>
	/// Adds a value, or moves it to the end when it is there already (dropping the oldest past the cap); false when
	/// nothing changed (it was the newest already, or isn't one).
	/// </summary>
	public bool Add( string value )
	{
		if ( string.IsNullOrEmpty( value ) || value.Length > SuperuserEvasionProfile.MaximumIdentifierLength ) return false;
		if ( _values.Contains( value ) )
		{
			if ( _order[_order.Count - 1] == value ) return false;
			_order.Remove( value );
			_order.Add( value );
			return true;
		}

		if ( _order.Count >= _capacity )
		{
			_values.Remove( _order[0] );
			_order.RemoveAt( 0 );
		}

		_order.Add( value );
		_values.Add( value );
		return true;
	}

	public bool Has( string value ) => !string.IsNullOrEmpty( value ) && _values.Contains( value );

	/// <summary>Forgets a value; false when it wasn't there.</summary>
	public bool Remove( string value )
	{
		if ( !Has( value ) ) return false;
		_values.Remove( value );
		_order.Remove( value );
		return true;
	}

	public void Clear()
	{
		_order.Clear();
		_values.Clear();
	}

	/// <summary>Oldest first (a copy, for saving).</summary>
	public List<string> Values() => _order.ToList();
}
