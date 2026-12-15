/// <summary>
/// Follows the audit retention dropdown's changes (<see cref="SuperuserLogsStore"/>): each pick asks the host, and only
/// an applied change becomes the value its next Undo goes back to; a refused one puts the dropdown back. Takes no
/// room; ticks only while its modal is open, reading one request's state.
/// </summary>
public sealed class SuperuserLogsRetention : Sandbox.UI.Panel
{
	SuperuserDropdown _days;
	string _applied;
	string _asked = "";
	int _request;

	public SuperuserLogsRetention( SuperuserDropdown days, string applied )
	{
		AddClass( "logs-retention-watch" );
		_days = days;
		_applied = applied;
		System.Action<string> changed = Pick;
		days.Changed = changed;
	}

	void Pick( string value )
	{
		if ( value == _applied || _request != 0 )
		{
			if ( _request != 0 ) _days.Set( _asked, false );
			return;
		}
		// The host's own answer: an Undo when raising, the "can't be brought back" warning and no Undo when lowering
		var request = SuperuserMenuSections.Change( this, "set " + SuperuserLogsStore.RetentionKey + " " + value, "", "" );
		if ( request == 0 )
		{
			_days.Set( _applied, false );
			return;
		}
		_request = request;
		_asked = value;
	}

	public override void Tick()
	{
		base.Tick();
		if ( _request == 0 ) return;
		var result = SuperuserMenuSections.Data( this ).Result( _request );
		if ( result is not null && result.State == "pending" ) return;
		_request = 0;
		if ( result is not null && result.State == "ok" ) _applied = _asked;
		else _days.Set( _applied, false );
	}
}
