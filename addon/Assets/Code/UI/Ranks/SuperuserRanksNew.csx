/// <summary>
/// Creates a rank (owners only): its key (lowercase, as commands type it), its immunity and the rank it inherits
/// (player by default, so it starts with what everyone has). Undo deletes it again.
/// </summary>
public sealed class SuperuserRanksNew : Sandbox.UI.Panel
{
	SuperuserRanksContext _context;
	SuperuserModal _modal;
	SuperuserTextField _id;
	SuperuserSlider _immunity;
	SuperuserDropdown _parent;
	Sandbox.UI.Label _problem;

	public static void Open( Sandbox.UI.Panel anyPanel, SuperuserRanksContext context )
	{
		if ( !SuperuserRanksRules.MayEdit( context.Data ) ) return;
		var modal = SuperuserModal.Open( anyPanel, "m", SuperuserLocale.Text( "New rank" ), SuperuserLocale.Text( "Give it permissions and members once it exists." ) );
		var maker = modal.Body.AddChild( new SuperuserRanksNew() );
		maker.Fill( modal, context );
	}

	public SuperuserRanksNew()
	{
		AddClass( "ranks-grant" );
		StyleSheet.Load( "/Code/UI/Ranks/SuperuserRanks.scss" );
	}

	void Fill( SuperuserModal modal, SuperuserRanksContext context )
	{
		_modal = modal;
		_context = context;
		AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( "Name" ) ) ).AddClass( "ranks-field-title" );
		_id = AddChild( new SuperuserTextField() );
		_id.AddClass( "superuser-field" );
		_id.Placeholder = SuperuserLocale.Text( "Lowercase, e.g. trusted or senior-mod" );
		_id.MaxLength = 32;
		AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( "Immunity" ) ) ).AddClass( "ranks-field-title" );
		_immunity = AddChild( new SuperuserSlider() );
		_immunity.Min = 0f;
		_immunity.Max = 99f;
		_immunity.Step = 1f;
		_immunity.Decimals = 0;
		_immunity.Set( 5f, false );
		AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( "Inherits" ) ) ).AddClass( "ranks-field-title" );
		_parent = AddChild( new SuperuserDropdown() );
		_parent.Add( "", SuperuserLocale.Text( "Nothing" ) );
		var ranks = context.Ranks;
		for ( int i = 0; i < ranks.Count; i++ )
			if ( ranks[i].Id != SuperuserRanksRules.Owner ) _parent.Add( ranks[i].Id, SuperuserRanksRules.Title( ranks[i] ) );
		_parent.Set( SuperuserRanksRules.Player, false );
		_problem = AddChild( new Sandbox.UI.Label( "" ) );
		_problem.AddClass( "ranks-problem" );
		System.Action cancel = modal.Close;
		modal.AddAction( SuperuserLocale.Text( "Cancel" ), "secondary", cancel );
		System.Action create = Create;
		modal.AddAction( SuperuserLocale.Text( "Create rank" ), "primary", create ).Tooltip = "/group create <rank> <immunity> [inherits]";
		_id.Focus();
	}

	void Create()
	{
		var id = (_id.Text ?? "").Trim().ToLowerInvariant();
		if ( !SuperuserKey.IsValid( id ) || id.Contains( "." ) )
		{
			_problem.Text = "Use lowercase letters, digits, - or _, starting with a letter.";
			return;
		}
		if ( id == SuperuserRanksRules.Owner || _context.Find( id ) is not null )
		{
			_problem.Text = "There is already a rank called " + id + ".";
			return;
		}
		var immunity = (int)MathF.Round( _immunity.Value );
		var parent = _parent.Value == "" ? "none" : _parent.Value;
		var line = "group create " + id + " " + immunity + " " + parent;
		if ( SuperuserMenuSections.Change( this, line, "Created " + id, "group delete " + id ) != 0 ) _modal.Close();
	}
}
