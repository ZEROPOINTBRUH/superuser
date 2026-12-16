/// <summary>
/// One setting as a property row, the same everywhere (Settings, a module's page): a toggle for "bool", a slider for
/// "number" (sent once it settles), a stepper for "integer", a dropdown for "choice", a list editor for "list" (each
/// add or remove sends), a field for "text" (Enter sends). A change runs
/// <c>set &lt;key&gt; &lt;value&gt;</c> on the host with the menu's feedback; a refused change puts the control back.
/// <see cref="Show"/> takes a new value from the host without sending anything.
/// </summary>
public sealed class SuperuserMenuSettingRow : Sandbox.UI.Panel
{
	const float SettleSeconds = 0.5f;

	SuperuserMenuSetting _setting;
	SuperuserPropertyRow _row;
	SuperuserTextField _field;
	SuperuserStepper _stepper;
	SuperuserListEditor _list;
	string _hostValue = "";
	string _sent = "";
	string _waiting = "";
	float _changedAt = -1f;
	int _request;
	bool _hostUpdated;

	/// <summary>Adds <paramref name="setting"/>'s row to <paramref name="section"/> and returns it.</summary>
	public static SuperuserPropertyRow Make( SuperuserMenuSetting setting, SuperuserPropertySection section )
	{
		var title = setting.Title != "" ? SuperuserLocale.Text( setting.Title ) : setting.Key;
		var description = setting.Description != "" ? SuperuserLocale.Text( setting.Description ) : "";
		var row = section.Add( new SuperuserPropertyRow( title, "setting-" + setting.Kind ) );
		row.SetTip( description + (description != "" ? "\n" : "") + "/set " + setting.Key + " <value>" );
		var keeper = new SuperuserMenuSettingRow( setting, row );
		row.AddControl( keeper );
		return row;
	}

	SuperuserMenuSettingRow( SuperuserMenuSetting setting, SuperuserPropertyRow row )
	{
		_setting = setting;
		_row = row;
		_hostValue = setting.Value ?? "";
		_sent = _hostValue;
		_waiting = _hostValue;
		AddClass( "setting-keeper" );
		var kind = setting.Kind ?? "text";
		if ( kind == "bool" ) MakeToggle();
		else if ( kind == "number" ) MakeSlider();
		else if ( kind == "integer" ) MakeStepper();
		else if ( kind == "choice" ) MakeDropdown();
		else if ( kind == "list" ) MakeList();
		else MakeField();
		System.Action reset = ResetSetting;
		_row.ResetWith = reset;
	}

	void MakeToggle()
	{
		var toggle = _row.AddToggle();
		toggle.Default = IsTrue( _setting.Default );
		toggle.Set( IsTrue( _setting.Value ), false );
		System.Action<bool> changed = on => { Want( on ? "true" : "false", true ); };
		toggle.Changed = changed;
	}

	void MakeSlider()
	{
		var slider = _row.AddSlider();
		slider.Min = _setting.Min;
		slider.Max = _setting.Max;
		slider.Step = _setting.Step;
		slider.Decimals = _setting.Step > 0f && _setting.Step < 0.01f ? 3 : 2;
		slider.Default = Number( _setting.Default );
		slider.Set( Number( _setting.Value ), false );
		System.Action<float> changed = value =>
		{
			var places = slider.Decimals == 3 ? 1000.0 : 100.0;
			var rounded = Math.Round( value * places ) / places;
			Want( SuperuserArgumentParser.Format( Math.Clamp( rounded, (double)slider.Min, (double)slider.Max ) ), false );
		};
		slider.Changed = changed;
	}

	void MakeDropdown()
	{
		var dropdown = _row.AddDropdown();
		var choices = _setting.Choices;
		for ( int i = 0; choices is not null && i < choices.Count && i < 256; i++ ) dropdown.Add( choices[i], choices[i] );
		dropdown.Default = _setting.Default ?? "";
		dropdown.Set( _setting.Value ?? "", false );
		System.Action<string> changed = value => { Want( value, true ); };
		dropdown.Changed = changed;
	}

	void MakeStepper()
	{
		_stepper = AddChild( new SuperuserStepper() );
		_stepper.Min = Whole( _setting.Min );
		_stepper.Max = Whole( _setting.Max );
		_stepper.Default = Whole( Number( _setting.Default ) );
		_stepper.Set( Whole( Number( _setting.Value ) ), false );
		System.Action<long> changed = value => { Want( value.ToString(), true ); };
		_stepper.Changed = changed;
		System.Func<bool> off = () => _stepper.Value != _stepper.Default;
		_row.ChangedWhen = off;
	}

	void MakeList()
	{
		AddClass( "with-list" );
		var picker = SuperuserListPicker.Find( _setting.Key );
		if ( picker is not null )
		{
			System.Action open = () => { picker.Open( this, _setting.Key ); };
			var button = AddChild( new SuperuserButton( SuperuserLocale.Text( "Open" ), "secondary", open ) );
			button.Tooltip = SuperuserLocale.Text( _setting.Title );
			SuperuserIcons.Add( button, "pop-out" ).Style.MarginLeft = 6;
			System.Func<bool> changedFromDefault = () => _waiting != _setting.Default;
			_row.ChangedWhen = changedFromDefault;
			return;
		}

		_list = AddChild( new SuperuserListEditor( SuperuserLocale.Text( "Add an item, then Enter" ) ) );
		_list.Default = _setting.Default ?? "";
		_list.Set( _setting.Value ?? "", false );
		System.Action<string> changed = value => { Want( value, true ); };
		_list.Changed = changed;
		System.Func<bool> off = () => _list.Value != _list.Default;
		_row.ChangedWhen = off;
	}

	void MakeField()
	{
		_field = AddChild( new SuperuserTextField() );
		_field.AddClass( "superuser-field" );
		_field.AddClass( "setting-field" );
		_field.Text = _setting.Value ?? "";
		_field.MaxLength = 256;
		System.Func<string, bool> keys = button =>
		{
			if ( button != "enter" ) return false;
			Want( (_field.Text ?? "").Trim(), true );
			return true;
		};
		_field.Keys = keys;
		System.Func<bool> off = () => _setting.HasDefault && _waiting != _setting.Default;
		_row.ChangedWhen = off;
	}

	void ResetSetting()
	{
		if ( !_setting.HasDefault || !_row.IsChanged ) return;
		if ( _request == 0 && _hostValue == _setting.Default )
		{
			Apply( _hostValue );
			return;
		}
		var id = SuperuserMenuSections.Change( this, "reset " + SuperuserMenuLines.Clean( _setting.Key ), "", "" );
		FollowReset( id );
	}

	public void FollowReset( int id )
	{
		if ( id == 0 || !_setting.HasDefault ) return;
		_request = id;
		_hostUpdated = false;
		Apply( _setting.Default );
	}

	// A new value from the admin: sent now, or once a slider settles
	void Want( string value, bool now )
	{
		_waiting = value;
		_changedAt = now ? 0f : RealTime.Now;
		if ( now ) Send();
	}

	public override void Tick()
	{
		base.Tick();
		if ( _changedAt > 0f && !Dragging() && RealTime.Now - _changedAt >= SettleSeconds ) Send();
		if ( _request != 0 ) Follow();
	}

	bool Dragging() => _row.Slider is not null && _row.Slider.IsDragging;

	bool Busy() => _changedAt > 0f || _request != 0 || Dragging();

	void Send()
	{
		_changedAt = -1f;
		var value = _waiting;
		if ( value == _sent ) return;
		var old = _sent;
		_hostUpdated = false;
		var key = SuperuserMenuLines.Clean( _setting.Key );
		_request = SuperuserMenuSections.Change( this, "set " + key + " " + SuperuserMenuLines.Quote( value ), "", "" );
		if ( _request != 0 ) _sent = value;
		else Apply( old );
	}

	// The host's answer: refused, the control goes back to the value the host has
	void Follow()
	{
		var result = SuperuserMenuSections.Data( this ).Result( _request );
		if ( result is not null && result.State == "pending" ) return;
		_request = 0;
		if ( result is null || result.State != "ok" )
		{
			_hostUpdated = false;
			Apply( _hostValue );
			return;
		}
		if ( _hostUpdated && !Busy() )
		{
			_hostUpdated = false;
			Apply( _hostValue );
		}
	}

	/// <summary>Shows <paramref name="value"/> (from the host) without sending it.</summary>
	public void Show( string value )
	{
		value = value ?? "";
		if ( value == _hostValue ) return;
		_hostValue = value;
		if ( Busy() )
		{
			_hostUpdated = true;
			return;
		}
		Apply( value );
	}

	void Apply( string value )
	{
		_sent = value;
		_waiting = value;
		_changedAt = -1f;
		if ( _row.Toggle is not null ) _row.Toggle.Set( IsTrue( value ), false );
		else if ( _row.Slider is not null ) _row.Slider.Set( Number( value ), false );
		else if ( _row.Dropdown is not null ) _row.Dropdown.Set( value, false );
		else if ( _stepper is not null ) _stepper.Set( Whole( Number( value ) ), false );
		else if ( _list is not null ) _list.Set( value, false );
		else if ( _field is not null && !_field.HasFocus ) _field.Text = value;
	}

	static bool IsTrue( string value ) => value == "true" || value == "1" || value == "True";

	static long Whole( float value ) => (long)MathF.Round( value );

	// Numbers travel as text written with a point; parsed by hand (CultureInfo is out of reach)
	static float Number( string text )
	{
		text = (text ?? "").Trim();
		var negative = text.StartsWith( "-" );
		if ( negative ) text = text.Substring( 1 );
		var whole = 0.0;
		var fraction = 0.0;
		var scale = 1.0;
		var point = false;
		for ( int i = 0; i < text.Length && i < 32; i++ )
		{
			var c = text[i];
			if ( c == '.' && !point ) { point = true; continue; }
			if ( c < '0' || c > '9' ) break;
			if ( point )
			{
				scale *= 10.0;
				fraction += (c - '0') / scale;
			}
			else whole = whole * 10.0 + (c - '0');
		}
		var value = (float)(whole + fraction);
		return negative ? -value : value;
	}
}
