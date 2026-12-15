/// <summary>
/// A rank's definition (owners only): its immunity (nobody acts on a higher rank), the ranks it inherits, the longest
/// ban and gag it may give, and deleting it (refused while anyone holds it or another rank inherits it, in the
/// Core's words). Every change goes to the host at once and says so with an Undo; a slider sends once it settles.
/// </summary>
public sealed class SuperuserRanksSettings : Sandbox.UI.Panel
{
	const float SettleSeconds = 0.5f;

	SuperuserPropertyRow _immunity;
	Sandbox.UI.Panel _parents;
	SuperuserDropdown _addParent;
	SuperuserPropertyRow _ban;
	SuperuserPropertyRow _gag;
	SuperuserButton _delete;
	SuperuserRanksContext _context;
	SuperuserMenuRank _rank;
	SuperuserMenuRank _definition;
	float _movedAt = -1f;
	int _immunityShown = -1;
	int _immunityRequest;
	string _parentsShown = "";

	public SuperuserRanksSettings( SuperuserRanksContext context )
	{
		_context = context;
		AddClass( "ranks-settings" );
		AddClass( "superuser-scroll" );
		CanDragScroll = false;
		var rank = AddChild( new SuperuserPropertySection( "Rank", true ) );
		_immunity = rank.Add( new SuperuserPropertyRow( SuperuserLocale.Text( "Immunity" ), "rank-immunity" ) );
		_immunity.SetTip( "0-99. Staff can only act on players whose rank is lower than their own; owners are 100.\n/group immunity <rank> <0-99>" );
		var slider = _immunity.AddSlider();
		slider.Min = 0f;
		slider.Max = 99f;
		slider.Step = 1f;
		slider.Decimals = 0;
		System.Action<float> moved = value => { _movedAt = RealTime.Now; };
		slider.Changed = moved;
		var inherits = rank.Add( new SuperuserPropertyRow( SuperuserLocale.Text( "Inherits" ), "rank-parents" ) );
		inherits.SetTip( "It has every permission these ranks have, unless it denies one itself.\n/group parents <rank> <ranks|none>" );
		_parents = inherits.AddControl( new Sandbox.UI.Panel() );
		_parents.AddClass( "ranks-parents" );
		_addParent = inherits.AddDropdown();
		_addParent.AddClass( "ranks-add-parent" );
		System.Action<string> added = Inherit;
		_addParent.Changed = added;
		var limits = AddChild( new SuperuserPropertySection( "Limits", true ) );
		limits.SetTip( "The longest punishment this rank may give. Owners and holders of admin.limits.bypass have none." );
		_ban = Limit( limits, SuperuserLocale.Text( "Longest ban" ), "ban" );
		_gag = Limit( limits, SuperuserLocale.Text( "Longest gag" ), "gag" );
		var end = AddChild<Sandbox.UI.Panel>( "ranks-delete" );
		System.Action delete = DeleteRank;
		_delete = end.AddChild( new SuperuserButton( SuperuserLocale.Text( "Delete rank" ), "destructive", delete ) );
	}

	SuperuserPropertyRow Limit( SuperuserPropertySection section, string title, string kind )
	{
		var row = section.Add( new SuperuserPropertyRow( title, "rank-limit" ) );
		row.SetTip( "Longer " + kind + "s need a higher rank.\n/group limit <rank> " + kind + " <length|none>" );
		var dropdown = row.AddDropdown();
		SuperuserRanksUi.AddLimits( dropdown );
		System.Action<string> changed = value => { SetLimit( kind, value ); };
		dropdown.Changed = changed;
		return row;
	}

	/// <summary>Shows <paramref name="rank"/> (a summary: immunity, parents); its limits come with <see cref="TakeDefinition"/>.</summary>
	public void TakeIn( SuperuserMenuRank rank, bool fresh )
	{
		_rank = rank;
		if ( fresh )
		{
			_definition = null;
			_immunityRequest = 0;
			_immunityShown = -1;
			_ban.Dropdown.Set( "", false );
			_gag.Dropdown.Set( "", false );
		}
		var hostChanged = rank.Immunity != _immunityShown;
		_immunityShown = rank.Immunity;
		if ( fresh || (hostChanged && _movedAt < 0f && _immunityRequest == 0 && !_immunity.Slider.IsDragging) )
		{
			_movedAt = -1f;
			_immunity.Slider.Default = rank.Immunity;
			_immunity.Slider.Set( rank.Immunity, false );
		}
		ShowParents( rank );
		var refusal = SuperuserRanksRules.DeleteRefusal( _context.Data, _context.Ranks, rank );
		if ( refusal == "" && _definition is null ) refusal = "Still asking the server for this rank.";
		_delete.SetEnabled( refusal == "", refusal );
		if ( refusal == "" ) _delete.Tooltip = "Undo brings it back as it was.\n/group delete " + rank.Id;
	}

	/// <summary>The rank's own definition came (entries, limits): the limits show it, and delete can be undone.</summary>
	public void TakeDefinition( SuperuserMenuRank definition )
	{
		if ( definition is null || _rank is null || definition.Id != _rank.Id ) return;
		_definition = definition;
		ShowLimit( _ban.Dropdown, definition.BanLimit );
		ShowLimit( _gag.Dropdown, definition.GagLimit );
		TakeIn( _rank, false );
	}

	static void ShowLimit( SuperuserDropdown dropdown, string limit )
	{
		var value = Normal( limit );
		dropdown.Default = value;
		dropdown.Set( value, false );
	}

	// "1w" and "7d" are one length: the dropdown's form
	static string Normal( string length )
	{
		var duration = SuperuserDuration.Parse( length ?? "" );
		return duration is null || duration.IsPermanent ? "" : duration.Text();
	}

	// A chip per inherited rank (its x stops inheriting it), then the ranks it could inherit without a loop
	void ShowParents( SuperuserMenuRank rank )
	{
		var ranks = _context.Ranks;
		var shown = rank.Id + "|" + string.Join( ",", rank.Parents ) + "|" + ranks.Count;
		if ( shown == _parentsShown ) return;
		_parentsShown = shown;
		_parents.DeleteChildren( true );
		for ( int i = 0; i < rank.Parents.Count && i < 16; i++ )
		{
			var parent = rank.Parents[i];
			var chip = _parents.AddChild<Sandbox.UI.Panel>( "ranks-parent" );
			chip.AddChild( new Sandbox.UI.Label( _context.Title( parent ) ) ).AddClass( "ranks-parent-name" );
			System.Action drop = () => { Uninherit( parent ); };
			chip.AddChild( new SuperuserIconButton( "close", "Stop inheriting " + _context.Title( parent ), "", drop ) );
		}
		_addParent.ClearChoices();
		_addParent.Add( "", SuperuserLocale.Text( rank.Parents.Count == 0 ? "Inherit a rank" : "Add" ) );
		for ( int i = 0; i < ranks.Count && i < SuperuserRanksRules.MostRanks; i++ )
		{
			var other = ranks[i];
			if ( other.Id == SuperuserRanksRules.Owner || rank.Parents.Contains( other.Id ) ) continue;
			if ( SuperuserRanksRules.Inherits( ranks, other.Id, rank.Id ) ) continue;
			_addParent.Add( other.Id, SuperuserRanksRules.Title( other ) );
		}
		_addParent.Set( "", false );
	}

	void Inherit( string parent )
	{
		if ( parent == "" || _rank is null ) return;
		var next = new List<string>( _rank.Parents );
		next.Add( parent );
		Parents( next, _rank.Title + " now inherits " + _context.Title( parent ) );
		_addParent.Set( "", false );
	}

	void Uninherit( string parent )
	{
		if ( _rank is null ) return;
		var next = new List<string>( _rank.Parents );
		next.Remove( parent );
		Parents( next, _rank.Title + " no longer inherits " + _context.Title( parent ) );
	}

	void Parents( List<string> next, string done )
	{
		var line = "group parents " + _rank.Id + " " + SuperuserRanksRules.ParentsArgument( next );
		var undo = "group parents " + _rank.Id + " " + SuperuserRanksRules.ParentsArgument( _rank.Parents );
		SuperuserMenuSections.Change( this, line, done, undo );
	}

	void SetLimit( string kind, string value )
	{
		if ( _rank is null || _definition is null ) return;
		var old = Normal( kind == "ban" ? _definition.BanLimit : _definition.GagLimit );
		if ( value == old ) return;
		var done = value == "" ? _rank.Title + " may " + kind + " for any length" : _rank.Title + " may " + kind + SuperuserRanksUi.ForWords( value ) + " at most";
		var line = "group limit " + _rank.Id + " " + kind + " " + (value == "" ? "none" : value);
		var undo = "group limit " + _rank.Id + " " + kind + " " + (old == "" ? "none" : old);
		SuperuserMenuSections.Change( this, line, done, undo );
	}

	/// <summary>Once a frame while shown: a moved immunity slider is sent once it settles.</summary>
	public void Pulse()
	{
		if ( _immunityRequest != 0 )
		{
			var result = _context.Data.Result( _immunityRequest );
			if ( result is null || result.State != "pending" )
			{
				_immunityRequest = 0;
				if ( _rank is not null && (result is null || result.State != "ok") )
					_immunity.Slider.Set( _rank.Immunity, false );
			}
		}
		if ( _movedAt < 0f || _immunity.Slider.IsDragging || RealTime.Now - _movedAt < SettleSeconds || _rank is null ) return;
		_movedAt = -1f;
		var value = (int)MathF.Round( _immunity.Slider.Value );
		if ( value == _rank.Immunity ) return;
		_immunityRequest = SuperuserMenuSections.Change( this, "group immunity " + _rank.Id + " " + value, _rank.Title + "'s immunity is now " + value,
			"group immunity " + _rank.Id + " " + _rank.Immunity );
	}

	// Deleting asks nothing: Undo makes it again with everything it had
	void DeleteRank()
	{
		var rank = _definition;
		if ( rank is null || SuperuserRanksRules.DeleteRefusal( _context.Data, _context.Ranks, _rank ) != "" ) return;
		// The host's Undo: one command that makes it again with everything it had
		SuperuserMenuSections.Change( this, "group delete " + rank.Id, "Deleted " + SuperuserRanksRules.Title( rank ), "" );
	}
}
