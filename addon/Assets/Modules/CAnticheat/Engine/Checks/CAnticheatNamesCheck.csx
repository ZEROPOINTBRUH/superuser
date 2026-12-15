/// <summary>
/// Names: checked when a player joins and again whenever their name changes. Flags names that break the scoreboard
/// or chat (stacked combining marks, invisible characters, too short or too long) and names that pose as staff:
/// a rank word on its own ("[Admin] Bob") or a staff member's name in look-alike letters. Staff are never flagged
/// for posing as staff.
/// </summary>
public sealed class CAnticheatNamesCheck : CAnticheatCheck
{
	Dictionary<string, string> _checked = new Dictionary<string, string>();
	int _next;

	public override string Id() => "names";
	public override string Title() => "Names";
	public override string Description() => "Names that break the scoreboard or chat (zalgo, invisible or overlong) or pose as staff: rank words, or a staff member's name in look-alike letters.";
	public override string Actions() => "log,kick,ban";

	public override void Define()
	{
		Setting( "shortest", "integer", "Shortest name (characters)", "Fewer visible characters than this is flagged.", 1, 16, "1", "2", "3", false );
		Setting( "longest", "integer", "Longest name (characters)", "More visible characters than this is flagged.", 8, 64, "48", "32", "24", false );
		Setting( "marks", "integer", "Combining marks allowed", "Marks stacked on letters and invisible characters a name may hold.", 0, 32, "8", "4", "2", false );
		Setting( "lookalike", "bool", "Names like online staff", "Flag names that read like an online staff member's.", 0, 0, "false", "true", "true", false );
		Setting( "words", "list", "Staff words", "Words only staff may carry in their names.", 0, 0, "", "owner,admin,administrator,moderator,mod,staff,superuser,console", "", true );
	}

	public override void OnJoin( Connection player )
	{
		Inspect( player );
	}

	// A few players a tick, in turn: only a changed name is looked at again
	public override void OnTick( int budget )
	{
		var players = Connection.All;
		for ( int i = 0; i < budget && i < players.Count; i++ )
		{
			_next = (_next + 1) % players.Count;
			Inspect( players[_next] );
		}
	}

	void Inspect( Connection player )
	{
		if ( player is null ) return;
		var key = player.Id.ToString();
		var name = player.DisplayName ?? "";
		if ( _checked.ContainsKey( key ) && _checked[key] == name ) return;
		// Remembered only once looked at: a player who wasn't watched (CAnticheat off, exempt) is looked at when that ends
		if ( !Watching( player ) ) return;
		_checked[key] = name;
		var staff = IsStaff( player );
		var words = staff ? new List<string>() : Words( Text( "words" ) );
		var names = staff || Number( "lookalike" ) < 0.5 ? new List<string>() : StaffNames( player );
		var problem = CAnticheatNames.Problem( name, (int)Number( "shortest" ), (int)Number( "longest" ), (int)Number( "marks" ), words, names );
		if ( problem != "" ) Flag( player, $"\"{name}\": {problem}" );
	}

	static List<string> Words( string text )
	{
		var words = new List<string>();
		foreach ( var part in text.Split( ',' ) )
			if ( part.Trim() != "" && words.Count < 64 ) words.Add( part.Trim() );
		return words;
	}

	public override void OnLeave( Connection player )
	{
		_checked.Remove( player.Id.ToString() );
	}
}
