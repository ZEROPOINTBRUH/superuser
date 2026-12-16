/// <summary>
/// A fixed player, chosen by the profile rather than a name search. Load choices only while the dialog is open;
/// the ordinary /rank and /prefix commands check the caller, target and choice again and report the outcome.
/// </summary>
public sealed class SuperuserPlayerAssignment : Sandbox.UI.Panel
{
	SuperuserModal _modal;
	SuperuserMenuData _data;
	SuperuserMenuProfile _player;
	bool _rank;
	int _version = -1;
	int _page;
	bool _loaded;
	string _own = "";
	string _originalLength = "";
	Sandbox.UI.Label _note;
	SuperuserDropdown _choice;
	SuperuserTextField _length;
	Sandbox.UI.Label _problem;
	SuperuserButton _save;

	public static bool Allowed( SuperuserMenuData data, SuperuserMenuProfile player, bool rank )
	{
		if ( player is null || player.SteamId == data.SteamId() || player.Rank == SuperuserRanksRules.Owner || player.Refused != "" ) return false;
		if ( rank ) return data.Has( SuperuserPermissions.RanksManage );
		if ( !data.Has( "prefixes.assign" ) ) return false;
		foreach ( var module in data.Modules() )
			if ( module.Id == "prefixes" ) return module.Running;
		return false;
	}

	public static void Open( Sandbox.UI.Panel from, SuperuserMenuData data, SuperuserMenuProfile player, bool rank )
	{
		if ( !Allowed( data, player, rank ) ) return;
		var who = player.Name == "" ? player.SteamId : player.Name + " · " + player.SteamId;
		var modal = SuperuserModal.Open( from, "m", SuperuserLocale.Text( rank ? "Change rank" : "Change prefix" ), who );
		modal.StyleSheet.Load( "/Code/UI/Players/SuperuserPlayers.scss" );
		var form = modal.Body.AddChild( new SuperuserPlayerAssignment() );
		form.Build( modal, data, player, rank );
	}

	void Build( SuperuserModal modal, SuperuserMenuData data, SuperuserMenuProfile player, bool rank )
	{
		_modal = modal;
		_data = data;
		_player = player;
		_rank = rank;
		AddClass( "player-modal-form" );
		_note = AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( "Loading..." ) ) );
		_note.AddClass( "player-modal-note" );
		_choice = AddChild( new SuperuserDropdown() );
		_choice.AddClass( "hidden" );
		System.Action<string> changed = Picked;
		_choice.Changed = changed;
		if ( rank )
		{
			_length = AddChild( new SuperuserTextField() );
			_length.AddClass( "superuser-field hidden" );
			_length.Placeholder = SuperuserLocale.Text( "Length: 12h, 3d, 2w or leave blank for permanent" );
			_length.MaxLength = 16;
		}
		_problem = AddChild( new Sandbox.UI.Label( "" ) );
		_problem.AddClass( "player-modal-error" );
		System.Action cancel = modal.Close;
		modal.AddAction( SuperuserLocale.Text( "Cancel" ), "secondary", cancel );
		System.Action send = Send;
		_save = modal.AddAction( SuperuserLocale.Text( "Save" ), "primary", send );
		_save.SetEnabled( false, _note.Text );
	}

	public override void Tick()
	{
		base.Tick();
		if ( _data is null || _modal.Layer.IsClosing || _version == _data.Version() ) return;
		_version = _data.Version();
		if ( !Allowed( _data, _player, _rank ) ) { _choice.Close(); _modal.Close(); return; }
		if ( _loaded ) return;
		if ( _rank ) LoadRanks();
		else LoadPrefixes();
	}

	bool Ready( SuperuserMenuPage page )
	{
		if ( page.State == "failed" ) _note.Text = page.Problem;
		return page.State == "ok" && page.Sent;
	}

	// The owner plus up to 64 groups can span four pages. Don't offer a partial set while the rest load.
	void LoadRanks()
	{
		while ( _page * SuperuserMenuPage.PageSize <= SuperuserRanks.MaximumGroups )
		{
			var page = _data.Page( SuperuserRanksRules.Query( "ranks", "", "", _page ) );
			if ( !Ready( page ) ) return;
			foreach ( var item in page.Items )
			{
				var rank = item as SuperuserMenuRank;
				if ( rank is null || rank.Id == SuperuserRanksRules.Player ) continue;
				var why = SuperuserRanksRules.AssignRefusal( _data, rank );
				if ( why != "" )
				{
					if ( rank.Id == _player.Rank ) { _note.Text = why; _loaded = true; return; }
					continue;
				}
				_choice.Add( rank.Id, SuperuserRanksRules.Title( rank ) );
			}
			_page++;
			if ( _page >= page.Pages ) break;
		}
		_choice.Add( SuperuserRanksRules.Player, SuperuserLocale.Text( "No rank" ) );
		_note.Text = SuperuserLocale.Text( "Current rank" ) + ": " + SuperuserPlayersText.Rank( "", _player.RankTitle, _player.RankEndsTicks, System.DateTime.UtcNow.Ticks );
		_originalLength = SuperuserRanksRules.Remaining( _player.RankEndsTicks );
		_length.Text = _originalLength;
		ShowChoice( _player.Rank );
	}

	void LoadPrefixes()
	{
		var page = _data.Page( SuperuserRanksRules.Query( "prefixes.player", _player.SteamId, "", 0 ) );
		if ( !Ready( page ) ) return;
		var item = page.Items.Count > 0 ? page.Items[0] as JsonObject : null;
		var problem = SuperuserMenuHostRows.Text( item, "problem" );
		if ( problem != "" ) { _note.Text = problem; return; }
		if ( item is null || item["choices"] is not JsonArray choices ) { _note.Text = SuperuserLocale.Text( "Prefixes are unavailable." ); return; }
		_own = SuperuserMenuHostRows.Text( item, "own" );
		var inherited = SuperuserLocale.Text( "Rank's prefix" );
		_note.Text = SuperuserLocale.Text( "Current prefix" ) + ": " + (_own == "" ? inherited : SuperuserMenuHostRows.Text( item, "shown" ));
		_choice.Add( "", inherited );
		for ( int i = 0; i < choices.Count && i < SuperuserPrefixCatalog.MaximumPrefixes; i++ )
		{
			var choice = choices[i] as JsonObject;
			var id = SuperuserMenuHostRows.Text( choice, "id" );
			_choice.AddWithHint( id, SuperuserMenuHostRows.Text( choice, "label" ), id );
		}
		if ( choices.Count == 0 && _own == "" ) _problem.Text = SuperuserLocale.Text( "No prefixes are available to assign." );
		ShowChoice( _own );
	}

	void ShowChoice( string current )
	{
		_loaded = true;
		_choice.RemoveClass( "hidden" );
		_choice.Set( current, true );
	}

	void Picked( string value )
	{
		if ( !_rank )
		{
			_save.SetEnabled( value != _own, SuperuserLocale.Text( "Choose a different prefix." ) );
			return;
		}
		_length.SetClass( "hidden", value == SuperuserRanksRules.Player || value == SuperuserRanksRules.Owner );
		_problem.Text = value == SuperuserRanksRules.Owner ? SuperuserLocale.Text( "Owners have all permissions. This grant is permanent." ) : "";
		_save.SetEnabled( true, "" );
	}

	void Send()
	{
		if ( !_loaded || _modal.Layer.IsClosing || !Allowed( _data, _player, _rank ) ) return;
		var id = _player.SteamId;
		var value = _choice.Value;
		string line;
		if ( !_rank ) line = value == "" ? "prefix clear " + id : "prefix set " + id + " " + value;
		else
		{
			line = "rank " + id + " " + value;
			var typed = (_length.Text ?? "").Trim().ToLowerInvariant();
			// Reapplying an unchanged rank would reset its expiry and replace any other groups.
			if ( value == _player.Rank && typed == _originalLength )
			{
				_problem.Text = SuperuserLocale.Text( "Choose a different rank or change its length." );
				return;
			}
			if ( value != SuperuserRanksRules.Player && value != SuperuserRanksRules.Owner && typed != "" )
			{
				var duration = SuperuserDuration.Parse( typed );
				if ( duration is null ) { _problem.Text = SuperuserLocale.Text( "Enter a valid duration like 45m, 2h, 3d, 2w or perm." ); return; }
				if ( !duration.IsPermanent ) line += " " + duration.Text();
			}
		}
		if ( SuperuserMenuSections.Change( this, line, "", "" ) != 0 ) _modal.Close();
	}
}
