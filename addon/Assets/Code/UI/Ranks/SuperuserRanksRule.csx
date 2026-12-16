/// <summary>A draft for one rule. Only Save or Use server sends a command; the host's next snapshot updates the table.</summary>
public sealed class SuperuserRanksRule : Sandbox.UI.Panel
{
	SuperuserModal _modal;
	SuperuserRanksContext _context;
	SuperuserMenuSetting _setting;
	string _rank;
	SuperuserSegmented _boolean;
	SuperuserDropdown _choice;
	SuperuserTextField _field;
	SuperuserRanksList _list;
	Sandbox.UI.Label _problem;

	public static void Open( Sandbox.UI.Panel owner, SuperuserRanksContext context, SuperuserMenuRank rank, SuperuserMenuSetting setting )
	{
		var title = SuperuserRanksRules.Title( rank ) + " · " + SuperuserLocale.Text( setting.Title );
		var modal = SuperuserModal.Open( owner, "m", title, setting.Key );
		var editor = modal.Body.AddChild( new SuperuserRanksRule() );
		editor.Fill( modal, context, rank.Id, setting );
	}

	void Fill( SuperuserModal modal, SuperuserRanksContext context, string rank, SuperuserMenuSetting setting )
	{
		_modal = modal;
		_context = context;
		_rank = rank;
		_setting = setting;
		StyleSheet.Load( "/Code/UI/Ranks/SuperuserRanks.scss" );
		AddClass( "ranks-rule" );
		var own = setting.Override( rank );
		var rankRow = context.Find( rank );
		var value = rankRow is null ? (own ?? setting.Value) : SuperuserRanksGameplay.Effective( context, rankRow, setting );
		AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( setting.Description ) ) ).AddClass( "modal-text" );
		var source = SuperuserLocale.Text( rankRow is null ? "Server" : SuperuserRanksGameplay.Source( context, rankRow, setting ) );
		AddChild( new Sandbox.UI.Label( source + " · " + SuperuserLocale.Text( "Server" ) + ": " + SuperuserRanksGameplay.Display( setting.Value ) ) ).AddClass( "ranks-note" );
		if ( setting.Kind == "bool" )
		{
			_boolean = AddChild( new SuperuserSegmented() );
			var protection = setting.Key.StartsWith( "gameplay.protect_" );
			_boolean.Add( "true", SuperuserLocale.Text( protection ? "On" : "Allow" ), "", "" );
			_boolean.Add( "false", SuperuserLocale.Text( protection ? "Off" : "Deny" ), "", "" );
			_boolean.Set( value, false );
		}
		else if ( setting.Kind == "list" ) _list = AddChild( new SuperuserRanksList( setting.Key, value ) );
		else if ( setting.Kind == "choice" )
		{
			_choice = AddChild( new SuperuserDropdown() );
			foreach ( var choice in setting.Choices ) _choice.Add( choice, SuperuserLocale.Text( choice ) );
			_choice.Set( value, false );
		}
		else
		{
			if ( setting.Kind == "integer" || setting.Kind == "number" )
			{
				var range = SuperuserArgumentParser.Format( setting.Min ) + " – " + SuperuserArgumentParser.Format( setting.Max );
				AddChild( new Sandbox.UI.Label( range ) ).AddClass( "ranks-field-title" );
			}
			_field = AddChild( new SuperuserTextField() );
			_field.AddClass( "superuser-field" );
			_field.MaxLength = SuperuserSettingDefinition.MaximumTextLength;
			_field.Text = value;
			System.Func<string, bool> keys = button =>
			{
				if ( button != "enter" && button != "pad_enter" ) return false;
				Save();
				return true;
			};
			_field.Keys = keys;
			_field.Focus();
		}
		_problem = AddChild( new Sandbox.UI.Label( "" ) );
		_problem.AddClass( "ranks-problem" );
		System.Action cancel = modal.Close;
		modal.AddAction( SuperuserLocale.Text( "Cancel" ), "ghost", cancel );
		System.Action reset = () => { Send( null ); };
		var inherit = modal.AddAction( SuperuserLocale.Text( "Use server" ), "secondary", reset );
		inherit.SetEnabled( own is not null, SuperuserLocale.Text( "Already inherited." ) );
		if ( own is not null ) inherit.Tooltip = "/reset " + setting.Key + " --rank " + rank;
		System.Action save = Save;
		modal.AddAction( SuperuserLocale.Text( "Save override" ), "primary", save ).Tooltip = "/set " + setting.Key + " <value> --rank " + rank;
	}

	void Save()
	{
		if ( _list is not null && !_list.FinishEntry() ) return;
		var value = _list is not null ? _list.Value : _boolean is not null ? _boolean.Value
			: _choice is not null ? _choice.Value : (_field.Text ?? "").Trim();
		if ( value.Length > SuperuserTokenizer.MaximumTokenLength )
		{
			_problem.Text = SuperuserLocale.Text( "This list is too long for one command. Remove some entries before saving." );
			return;
		}
		Send( value );
	}

	void Send( string value )
	{
		var data = _context.Data;
		var current = SuperuserRanksGameplay.Find( data, _setting.Key );
		if ( current is null || !SuperuserRanksGameplay.MayEdit( data, _context.Find( _rank ) )
			|| current.Value != _setting.Value || current.Override( _rank ) != _setting.Override( _rank ) )
		{
			_problem.Text = SuperuserLocale.Text( "This rule or your access changed. Reopen the rule before editing." );
			return;
		}
		if ( value == current.Override( _rank ) )
		{
			_modal.Close();
			return;
		}
		var line = value is null ? "reset " + current.Key : "set " + current.Key + " " + SuperuserMenuLines.Quote( value );
		if ( SuperuserMenuSections.Change( this, line + " --rank " + _rank, "", "" ) != 0 ) _modal.Close();
	}
}
