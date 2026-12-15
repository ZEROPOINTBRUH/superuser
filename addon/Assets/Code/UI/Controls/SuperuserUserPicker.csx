/// <summary>
/// A field that finds a player as you type: after 2 characters, 150 ms after the last key, it asks its owner
/// (<see cref="Asked"/>) for matches and shows up to 8 under the field (avatar, name with the typed part marked, Steam
/// id in mono, the rank in mono capitals). Answers for older text are ignored. ↑ ↓ move the highlight, Enter or
/// Tab pick it, Escape closes the list (and only that); the mouse picks too. A pasted Steam id or profile link is
/// handed over at once (<see cref="Resolved"/>); Enter with no list hands over the text (<see cref="Entered"/>).
/// States: "Searching…", "No players found", the owner's refusal. Avatars are the engine's <c>avatar:&lt;steamid&gt;</c>
/// images (cached by the engine per id) over a neutral disc while they load.
/// </summary>
public sealed class SuperuserUserPicker : Sandbox.UI.Panel
{
	const string StyleSheetPath = "/Code/UI/Controls/SuperuserUserPicker.scss";
	const float Delay = 0.15f;
	const int MostShown = 8;

	SuperuserUserPickerField _field;
	SuperuserPopover _popover;
	Sandbox.UI.Panel _list;
	List<SuperuserUserSuggestion> _users = new List<SuperuserUserSuggestion>();
	List<Sandbox.UI.Panel> _rows = new List<Sandbox.UI.Panel>();
	int _highlight = -1;
	string _typed = "";
	float _typedAt = -1f;
	string _pending = "";
	// Whether the owner answered the text pending
	bool _heard;

	/// <summary>Told the text to find players for (trimmed, 2+ characters, not a Steam id); answer with <see cref="Show"/>.</summary>
	public System.Action<string> Asked { get; set; }

	/// <summary>Told the player picked from the list.</summary>
	public System.Action<SuperuserUserSuggestion> Picked { get; set; }

	/// <summary>Told a Steam id typed or pasted (or inside a profile link).</summary>
	public System.Action<string> Resolved { get; set; }

	/// <summary>Told the text when Enter is pressed with no list open.</summary>
	public System.Action<string> Entered { get; set; }

	public SuperuserUserPicker( string placeholder )
	{
		AddClass( "superuser-user-picker" );
		StyleSheet.Load( StyleSheetPath );
		_field = AddChild( new SuperuserUserPickerField() );
		_field.AddClass( "superuser-field" );
		_field.AddClass( "user-picker-field" );
		_field.Placeholder = placeholder ?? "";
		System.Func<string, bool> keys = Key;
		_field.Keys = keys;
	}

	/// <summary>The text typed.</summary>
	public string Text
	{
		get => _field.Text ?? "";
		set
		{
			_field.Text = value ?? "";
			_field.CaretPosition = _field.Text.Length;
			_typed = _field.Text;
			_typedAt = -1f;
		}
	}

	public bool IsOpen => _popover is not null && _popover.IsOpen;

	/// <summary>The highlighted row (probes), -1 for none.</summary>
	public int Highlight => _highlight;

	public void FocusField()
	{
		_field.Focus();
	}

	/// <summary>
	/// The owner's answer for <paramref name="asked"/>: the players (at most 8 shown) or the refusal in words
	/// (<paramref name="error"/>, "" when fine). An answer for text no longer typed is ignored.
	/// </summary>
	public void Show( string asked, List<SuperuserUserSuggestion> users, string error )
	{
		if ( asked != _pending ) return;
		_users.Clear();
		if ( users is not null )
		{
			for ( int i = 0; i < users.Count && i < MostShown; i++ ) _users.Add( users[i] );
		}
		_highlight = _users.Count > 0 ? 0 : -1;
		_heard = true;
		Build( error ?? "" );
	}

	public override void Tick()
	{
		base.Tick();
		// Debounced: strings compared, nothing made until typing stops
		var text = _field.Text ?? "";
		if ( text != _typed )
		{
			_typed = text;
			_typedAt = RealTime.Now;
		}
		if ( _typedAt < 0f || RealTime.Now - _typedAt < Delay ) return;
		_typedAt = -1f;
		Lookup( text );
	}

	void Lookup( string text )
	{
		var id = SuperuserSteamIdText.Find( text );
		if ( id != "" )
		{
			Close();
			_pending = "";
			var resolved = Resolved;
			if ( resolved is not null ) resolved.Invoke( id );
			return;
		}
		var typed = text.Trim();
		if ( typed.Length < 2 )
		{
			_pending = "";
			Close();
			return;
		}
		_pending = typed;
		_heard = false;
		_users.Clear();
		_highlight = -1;
		Build( "" );
		var asked = Asked;
		if ( asked is not null ) asked.Invoke( typed );
	}

	// The list under the field: loading while the answer is out, then the rows or the empty/refused line
	void Build( string error )
	{
		if ( !IsOpen )
		{
			_popover = SuperuserPopover.Below( _field );
			_popover.AddClass( "user-picker-popover" );
			_popover.StyleSheet.Load( StyleSheetPath );
			_list = _popover.AddChild<Sandbox.UI.Panel>( "user-picker-list" );
		}
		_list.DeleteChildren( true );
		_rows.Clear();
		var waiting = _pending != "" && !_heard;
		if ( error != "" )
		{
			_list.AddChild( new Sandbox.UI.Label( error ) ).AddClass( "user-picker-state error" );
			return;
		}
		if ( _users.Count == 0 )
		{
			_list.AddChild( new Sandbox.UI.Label( waiting ? SuperuserLocale.Text( "Searching…" ) : SuperuserLocale.Text( "No players found" ) ) ).AddClass( "user-picker-state" );
			return;
		}
		for ( int i = 0; i < _users.Count; i++ ) _rows.Add( AddRow( i, _users[i] ) );
		MarkHighlight();
	}

	Sandbox.UI.Panel AddRow( int index, SuperuserUserSuggestion user )
	{
		var row = _list.AddChild<Sandbox.UI.Panel>( "user-picker-row" );
		row.AddChild( new SuperuserAvatar() ).Show( user.SteamId );
		var words = row.AddChild<Sandbox.UI.Panel>( "user-picker-words" );
		var name = words.AddChild<Sandbox.UI.Panel>( "user-picker-name" );
		var text = string.IsNullOrEmpty( user.Name ) ? user.SteamId : user.Name;
		var at = SuperuserSteamIdText.MatchAt( text, _pending );
		var length = _pending.Trim().Length;
		if ( at < 0 ) name.AddChild( new Sandbox.UI.Label( text ) );
		else
		{
			if ( at > 0 ) name.AddChild( new Sandbox.UI.Label( text.Substring( 0, at ) ) );
			name.AddChild( new Sandbox.UI.Label( text.Substring( at, length ) ) ).AddClass( "matched" );
			if ( at + length < text.Length ) name.AddChild( new Sandbox.UI.Label( text.Substring( at + length ) ) );
		}
		words.AddChild( new Sandbox.UI.Label( user.SteamId ) ).AddClass( "user-picker-id" );
		if ( !string.IsNullOrEmpty( user.Role ) ) row.AddChild( new Sandbox.UI.Label( user.Role ) ).AddClass( "user-picker-role" );
		System.Action pick = () => Pick( index );
		row.AddEventListener( "onclick", pick );
		return row;
	}

	void MarkHighlight()
	{
		for ( int i = 0; i < _rows.Count; i++ ) _rows[i].SetClass( "highlight", i == _highlight );
	}

	bool Key( string button )
	{
		var open = IsOpen;
		if ( button == "escape" )
		{
			if ( !open ) return false;
			Close();
			return true;
		}
		if ( button == "down" || button == "up" )
		{
			if ( !open || _users.Count == 0 ) return open;
			var step = button == "down" ? 1 : -1;
			_highlight = Math.Clamp( _highlight + step, 0, _users.Count - 1 );
			MarkHighlight();
			return true;
		}
		if ( button == "enter" || button == "tab" )
		{
			if ( open && _highlight >= 0 && _highlight < _users.Count )
			{
				Pick( _highlight );
				return true;
			}
			if ( button == "tab" ) return open;
			// Enter with no list: the text as it is (a lookup now, skipping the wait)
			_typedAt = -1f;
			var id = SuperuserSteamIdText.Find( _field.Text );
			Close();
			if ( id != "" )
			{
				var resolved = Resolved;
				if ( resolved is not null ) resolved.Invoke( id );
				return true;
			}
			var entered = Entered;
			if ( entered is not null ) entered.Invoke( (_field.Text ?? "").Trim() );
			return true;
		}
		return false;
	}

	void Pick( int index )
	{
		if ( index < 0 || index >= _users.Count ) return;
		var user = _users[index];
		Close();
		_pending = "";
		_field.Text = string.IsNullOrEmpty( user.Name ) ? user.SteamId : user.Name;
		_typed = _field.Text;
		_typedAt = -1f;
		var picked = Picked;
		if ( picked is not null ) picked.Invoke( user );
	}

	/// <summary>Closes the list.</summary>
	public void Close()
	{
		if ( IsOpen ) _popover.Close();
		_popover = null;
		_rows.Clear();
		_highlight = -1;
	}

	/// <summary>Moves the highlight as ↑/↓ would and picks as Enter would (probes): "down", "up", "enter", "tab", "escape".</summary>
	public bool Press( string button ) => Key( button );
}
