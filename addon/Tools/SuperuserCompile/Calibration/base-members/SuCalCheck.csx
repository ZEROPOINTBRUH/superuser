/// <summary>#85 (6b510a7): a base class other classes derive from writes its own non-public fields and calls its own
/// non-public helpers with objects; on a derived instance Breen fails ("SetMember '_module' is unavailable on
/// CAnticheatFloodsCheck", "Call 'Held' is unavailable on CAnticheatFakeLagCheck").</summary>
public class SuCalCheck
{
	object _module;
	Dictionary<string, double> _numbers = new Dictionary<string, double>(); // expect SU_BASE_FIELD_WRITE
	string _name;
	int _count;
	public object Module { get; private set; }

	public virtual void Bind( object module )
	{
		_module = module; // expect SU_BASE_FIELD_WRITE
		Module = module;
		_name = "check";
		_count = 3;
		_module = null;
	}

	public object Current() => _module;
}

public class SuCalMotionCheck : SuCalCheck
{
	List<string> _players;

	public void Tick( Scene scene )
	{
		Ready();
		Held( scene ); // expect SU_BASE_CALL
		Note( "a", 1 );
		Held( null );
		Shared( scene );
	}

	void Ready()
	{
		if ( _players is null ) _players = new List<string>(); // expect SU_BASE_FIELD_WRITE
	}

	void Held( Scene scene ) { }
	void Note( string id, double until ) { }
	public void Shared( Scene scene ) { }
}

public sealed class SuCalFloodsCheck : SuCalMotionCheck
{
	object _own;

	public void Mine( object value )
	{
		_own = value;
	}
}
