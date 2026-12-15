/// <summary>
/// One module in the Modules table, made once per module and refreshed in place: its switch, its name with what it
/// does after it, author, version, source, state in coloured words, and what it added. A click anywhere but the
/// switch opens its details.
/// </summary>
public sealed class SuperuserModulesRow : Sandbox.UI.Panel
{
	SuperuserModulesSection _section;
	SuperuserToggle _toggle;
	Sandbox.UI.Label _name;
	Sandbox.UI.Label _description;
	Sandbox.UI.Label _author;
	Sandbox.UI.Label _version;
	Sandbox.UI.Label _source;
	Sandbox.UI.Label _state;
	Sandbox.UI.Label _added;
	string _tone = "";

	/// <summary>The module it shows.</summary>
	public string ModuleId { get; private set; } = "";

	public SuperuserModulesRow( SuperuserModulesSection section, string id )
	{
		_section = section;
		ModuleId = id;
		AddClass( "table-row" );
		AddClass( "modules-row" );
		var switchCell = AddChild<Sandbox.UI.Panel>( "table-cell modules-switch" );
		_toggle = switchCell.AddChild( new SuperuserToggle() );
		System.Action<bool> flipped = on => { _section.Switched( ModuleId, on ); };
		_toggle.Changed = flipped;
		var named = AddChild<Sandbox.UI.Panel>( "table-cell grow modules-named" );
		_name = named.AddChild( new Sandbox.UI.Label( "" ) );
		_name.AddClass( "modules-name" );
		_description = named.AddChild( new Sandbox.UI.Label( "" ) );
		_description.AddClass( "modules-description" );
		_author = Cell( "modules-author" );
		_version = Cell( "modules-version" );
		_source = Cell( "modules-source" );
		_state = Cell( "modules-state" );
		_added = Cell( "modules-added" );
	}

	Sandbox.UI.Label Cell( string kind )
	{
		var cell = SuperuserText.Clip( AddChild( new Sandbox.UI.Label( "" ) ) );
		cell.AddClass( "table-cell" );
		cell.AddClass( kind );
		return cell;
	}

	/// <summary>Shows <paramref name="module"/> as it is now (texts set only when they differ).</summary>
	public void Show( SuperuserMenuModule module, bool alternate, bool mayManage )
	{
		SetClass( "alt", alternate );
		_toggle.Set( module.Enabled, false );
		_toggle.SetClass( "hidden", !mayManage );
		Text( _name, module.Title != "" ? module.Title : module.Id );
		Text( _description, module.Description );
		Text( _author, module.Author );
		Text( _version, module.Version );
		Text( _source, SuperuserModulesRules.SourceWords( module ) );
		Text( _state, SuperuserModulesRules.StateWords( module ) );
		Text( _added, SuperuserModulesRules.Added( module ) );
		var tone = SuperuserModulesRules.Tone( module );
		if ( tone == _tone ) return;
		if ( _tone != "" ) _state.RemoveClass( _tone );
		_state.AddClass( tone );
		_tone = tone;
	}

	static void Text( Sandbox.UI.Label label, string text )
	{
		text = text ?? "";
		if ( label.Text != text ) label.Text = text;
	}

	protected override void OnClick( Sandbox.UI.MousePanelEvent e )
	{
		base.OnClick( e );
		_section.Open( ModuleId );
	}
}
