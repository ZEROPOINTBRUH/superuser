/// <summary>
/// The Prefixes commands, run on the host:
/// <list type="bullet">
/// <item><c>/prefixes [page]</c>: every prefix, which ranks wear it, how many players have their own (prefixes.assign or
/// prefixes.manage);</item>
/// <item><c>/prefix set &lt;player&gt; &lt;prefix&gt;</c>, <c>/prefix clear &lt;player&gt;</c>: a player's own prefix (prefixes.assign,
/// players of a lower rank only, never yourself, never a prefix a rank at or above yours wears);</item>
/// <item><c>/prefix set --rank &lt;rank&gt; &lt;prefix&gt;</c>, <c>/prefix clear --rank &lt;rank&gt;</c>, <c>/prefix create &lt;id&gt; [tag]</c>,
/// <c>/prefix delete &lt;id&gt;</c>, <c>/prefix restore &lt;revision&gt;</c> (Undo), <c>/prefix save &lt;id&gt; &lt;token&gt;</c> (the
/// Prefixes page's save): prefixes.manage, for ranks below yours and prefixes only they wear (owners: any).</item>
/// </list>
/// Every change is saved (journaled) before it is answered and comes with an Undo; a failed save changes nothing. The
/// words and the Undo of the last one are kept on the host for the page's answer.
/// </summary>
public static class SuperuserPrefixesCommands
{
	public const string RankFlag = "--rank";
	const int ListPageSize = 8;

	public static void Register()
	{
		var actions = new List<string> { "set", "clear", "create", "delete", "save", "restore" };
		Superuser.Command( new SuperuserCommandDescriptor( "prefix", SuperuserPrefixesModule.AssignPermission,
				"Give a player or a rank a prefix, or take it away; admins also create, delete and restore prefixes.", SuperuserExecutionPolicy.ChangesState )
			.Argument( SuperuserArgumentDescriptor.Choice( "action", "set, clear, create, delete, save or restore.", actions ) )
			.Argument( SuperuserArgumentDescriptor.Text( "target", "A player (name or Steam ID), --rank, or a prefix id." ) )
			.Argument( SuperuserArgumentDescriptor.Text( "value", "The prefix id, or the rank after --rank." ).Optional() )
			.Argument( SuperuserArgumentDescriptor.Remainder( "more", "The prefix id after --rank <rank>, or the rest of a tag." ).Optional() )
			.OrNarrow( SuperuserPrefixesModule.ManagePermission ) );
		Superuser.Command( new SuperuserCommandDescriptor( "prefixes", SuperuserPrefixesModule.AssignPermission,
				"List the server's prefixes and who wears them.", SuperuserExecutionPolicy.ReadOnly )
			.Argument( SuperuserArgumentDescriptor.Integer( "page", "Which page of 8." ).Between( 1, 100 ).Optional() )
			.OrNarrow( SuperuserPrefixesModule.ManagePermission ) );
	}

	public static void List( SuperuserPrefixesHost host )
	{
		var catalog = host.Book.Catalog;
		var prefixes = catalog.Prefixes();
		var pages = Math.Max( 1, (prefixes.Count + ListPageSize - 1) / ListPageSize );
		var page = (int)Math.Clamp( Superuser.HasArg( "page" ) ? Superuser.ArgInteger( "page" ) : 1, 1, pages );
		Superuser.Reply( $"Prefixes, page {page} of {pages} ({prefixes.Count} in all, {catalog.Users().Count} players have their own):" );
		var groups = catalog.Groups();
		for ( var i = (page - 1) * ListPageSize; i < prefixes.Count && i < page * ListPageSize; i++ )
		{
			var prefix = prefixes[i];
			var ranks = new List<string>();
			foreach ( var rank in groups.Keys )
				if ( groups[rank] == prefix.Id ) ranks.Add( rank );
			ranks.Sort( ( a, b ) => string.CompareOrdinal( a, b ) );
			var worn = ranks.Count == 0 ? "no rank" : "ranks " + string.Join( ", ", ranks );
			Superuser.Reply( $"{prefix.Id}: {prefix.Format( prefix.Name )} ({worn})" );
		}

		if ( prefixes.Count == 0 ) Superuser.Reply( "There are no prefixes yet." );
	}

	public static void Run( SuperuserPrefixesHost host, Connection caller )
	{
		var refused = host.Refusal();
		if ( refused is not null )
		{
			Superuser.Refuse( "failed", refused );
			return;
		}

		var action = Superuser.ArgText( "action" ).ToLowerInvariant();
		var target = Superuser.ArgText( "target" );
		var rank = target == RankFlag;
		if ( (action == "set" || action == "clear") && !rank )
		{
			SuperuserPrefixesPlayerCommands.Run( host, caller, action == "set" );
			return;
		}

		if ( !Manager( host, caller ) ) return;
		if ( action == "set" || action == "clear" ) RankPrefix( host, caller, action == "set" );
		else if ( action == "create" ) Create( host, caller, target );
		else if ( action == "delete" ) Change( host, caller, target, "delete", null );
		else if ( action == "save" ) Save( host, caller, target );
		else Restore( host, caller, target );
	}

	static bool Manager( SuperuserPrefixesHost host, Connection caller )
	{
		if ( caller is null || Superuser.Has( caller, SuperuserPrefixesModule.ManagePermission ) ) return true;
		Superuser.Refuse( "denied", "You can't do that: making prefixes and giving them to ranks needs prefixes.manage." );
		return false;
	}

	/// <summary>Answers a change done, with the line that undoes it.</summary>
	public static void Done( string text, string undo )
	{
		Superuser.Reply( text );
		Superuser.Undo( undo );
	}

	/// <summary>Who may decide for a rank: "Only owners" for owners, else "Only ranks above &lt;rank&gt; (or an owner)".</summary>
	public static string Only( string rank ) => rank == "owner" ? "Only owners" : $"Only ranks above {rank} (or an owner)";

	static string Value( string name ) => Superuser.HasArg( name ) ? Superuser.ArgText( name ).Trim() : "";

	// /prefix set --rank <rank> <prefix>, /prefix clear --rank <rank>: ranks below the caller's only
	static void RankPrefix( SuperuserPrefixesHost host, Connection caller, bool set )
	{
		var rank = Value( "value" ).ToLowerInvariant();
		var id = Value( "more" ).ToLowerInvariant();
		if ( rank == "" || (set && id == "") || (!set && id != "") )
		{
			Superuser.Refuse( "invalid", set ? "Usage: /prefix set --rank <rank> <prefix>" : "Usage: /prefix clear --rank <rank>" );
			return;
		}

		if ( !Superuser.IsRank( rank ) )
		{
			Superuser.Refuse( "notfound", $"There is no rank called '{SuperuserPrefixesHost.Bounded( rank )}'." );
			return;
		}

		if ( !Superuser.RankBelow( caller, rank ) )
		{
			Superuser.Refuse( "denied", $"{SuperuserPrefixesCommands.Only( rank )} can give the {rank} rank a prefix." );
			return;
		}

		var catalog = host.Book.Catalog;
		var before = catalog.GroupPrefix( rank );
		if ( set && catalog.Find( id ) is null )
		{
			Superuser.Refuse( "notfound", $"There is no prefix called '{SuperuserPrefixesHost.Bounded( id )}'. /prefixes lists them." );
			return;
		}

		var higher = set ? host.HigherWearer( caller, id, null ) : null;
		if ( higher is not null )
		{
			Superuser.Refuse( "denied", $"{id} is the {higher} rank's prefix: {SuperuserPrefixesCommands.Only( higher ).ToLowerInvariant()} can hand it out." );
			return;
		}

		if ( before == (set ? id : null) )
		{
			Superuser.Refuse( "nochange", set ? $"The {rank} rank already wears {id}." : $"The {rank} rank has no prefix." );
			return;
		}

		var catalogBefore = SuperuserPrefixesFormat.WriteCatalog( catalog );
		var historyBefore = host.Book.WriteHistory();
		catalog.AssignGroup( rank, set ? id : null );
		if ( !Saved( host, false, catalogBefore, historyBefore ) ) return;
		Done( set ? $"The {rank} rank now wears {Shown( catalog, id )}." : $"The {rank} rank wears no prefix now.",
			before is null ? $"prefix clear {RankFlag} {rank}" : $"prefix set {RankFlag} {rank} {before}" );
	}

	// /prefix create <id> [tag]: a plain prefix, the tag [ID] unless given
	static void Create( SuperuserPrefixesHost host, Connection caller, string target )
	{
		var id = target.Trim().ToLowerInvariant();
		if ( host.Book.Catalog.Find( id ) is not null )
		{
			Superuser.Refuse( "conflict", $"There is already a prefix called '{SuperuserPrefixesHost.Bounded( id )}'." );
			return;
		}

		var tag = (Value( "value" ) + " " + Value( "more" )).Trim();
		SuperuserPrefix prefix;
		try
		{
			prefix = new SuperuserPrefix( id, id.ToUpperInvariant(), tag == "" ? "[" + id.ToUpperInvariant() + "]" : tag, null, null, null, null );
		}
		catch ( Exception e )
		{
			Superuser.Refuse( "invalid", e.Message );
			return;
		}

		Change( host, caller, id, "create", prefix );
	}

	// /prefix save <id> <token>: what the Prefixes page checked and staged for this caller
	static void Save( SuperuserPrefixesHost host, Connection caller, string target )
	{
		var token = Value( "value" );
		var callerId = caller is null ? "" : caller.SteamId.ToString();
		var prefix = host.TakeStaged( token, callerId );
		if ( prefix is null || prefix.Id != target.Trim() )
		{
			Superuser.Refuse( "invalid", "A prefix is saved from the Prefixes page, which checks it first." );
			return;
		}

		Change( host, caller, prefix.Id, "save", prefix );
	}

	static void Restore( SuperuserPrefixesHost host, Connection caller, string target )
	{
		if ( !SuperuserArgumentParser.IsInteger( target ) )
		{
			Superuser.Refuse( "invalid", "Usage: /prefix restore <revision>" );
			return;
		}

		Change( host, caller, "", "restore " + target, null );
	}

	// Saves, deletes or restores through the book, saves the files, answers with an Undo; the revision (0: refused)
	static long Change( SuperuserPrefixesHost host, Connection caller, string id, string what, SuperuserPrefix prefix )
	{
		var book = host.Book;
		var refusal = ChangeRefusal( host, caller, id, what );
		if ( refusal is not null )
		{
			Superuser.Refuse( "denied", refusal );
			return 0;
		}

		var catalogBefore = SuperuserPrefixesFormat.WriteCatalog( book.Catalog );
		var historyBefore = book.WriteHistory();
		long revision;
		try
		{
			revision = what == "delete" ? book.Delete( id.Trim().ToLowerInvariant() )
				: what.StartsWith( "restore" ) ? book.Restore( SuperuserArgumentParser.ReadInteger( what.Substring( 8 ) ), Allowed( book, caller, what ) )
				: book.Save( prefix );
		}
		catch ( Exception e )
		{
			host.Revert( catalogBefore, historyBefore );
			Superuser.Refuse( "invalid", e.Message );
			return 0;
		}

		if ( !Fits( host, catalogBefore, historyBefore ) || !Saved( host, true, catalogBefore, historyBefore ) ) return 0;
		Done( Words( host.Book, what, id, revision ), "prefix restore " + revision );
		return revision;
	}

	// The players an undone delete may give the prefix back to: those the caller may act on (null for the console: all)
	static HashSet<string> Allowed( SuperuserPrefixesBook book, Connection caller, string what )
	{
		if ( caller is null ) return null;
		var allowed = new HashSet<string>();
		var target = book.Revision( SuperuserArgumentParser.ReadInteger( what.Substring( 8 ) ) );
		if ( target is null ) return allowed;
		for ( var i = 0; i < target.Players.Count && i < SuperuserPrefixCatalog.MaximumUserAssignments; i++ )
			if ( Superuser.MayAct( caller, SuperuserPrefixesModule.AssignPermission, target.Players[i] ) ) allowed.Add( target.Players[i] );
		return allowed;
	}

	// Who may change, delete or restore a prefix: whoever ranks above every rank that wears it (and, for a restore, every
	// rank it would give it back to); null when the caller may
	static string ChangeRefusal( SuperuserPrefixesHost host, Connection caller, string id, string what )
	{
		List<string> more = null;
		if ( what.StartsWith( "restore" ) )
		{
			var target = host.Book.Revision( SuperuserArgumentParser.ReadInteger( what.Substring( 8 ) ) );
			if ( target is null ) return null;
			id = target.Id;
			more = target.Ranks;
		}

		var higher = host.HigherWearer( caller, id.Trim().ToLowerInvariant(), more );
		return higher is null ? null : $"The {higher} rank wears {id}: {Only( higher ).ToLowerInvariant()} can change it.";
	}

	// The catalog still fits its module file; else everything goes back, refused in plain words
	static bool Fits( SuperuserPrefixesHost host, string catalogBefore, string historyBefore )
	{
		var length = SuperuserPrefixesFormat.WriteCatalog( host.Book.Catalog ).Length;
		if ( length <= SuperuserPrefixesHost.MostCatalogLength ) return true;
		host.Revert( catalogBefore, historyBefore );
		Superuser.Refuse( "invalid", $"Prefixes would take {length / 1024} KB, the most is {SuperuserPrefixesHost.MostCatalogLength / 1024} KB: shorten effects or delete prefixes." );
		return false;
	}

	static string Words( SuperuserPrefixesBook book, string what, string id, long revision )
	{
		var changed = book.Revision( revision );
		var name = changed is null ? id : changed.Id;
		var prefix = book.Catalog.Find( name );
		if ( what == "delete" ) return $"Deleted the prefix {name}; its wearers went back to their rank's prefix.";
		if ( what == "create" ) return $"Created the prefix {name}: {Shown( book.Catalog, name )}.";
		if ( what == "save" ) return $"Saved the prefix {name}: {Shown( book.Catalog, name )}.";
		return prefix is null ? $"Removed the prefix {name} again." : $"Put the prefix {name} back: {Shown( book.Catalog, name )}.";
	}

	/// <summary>Saves the files; false (and refused, nothing changed) when they couldn't be written.</summary>
	public static bool Saved( SuperuserPrefixesHost host, bool history, string catalogBefore, string historyBefore )
	{
		var problem = host.Persist( history, catalogBefore, historyBefore );
		if ( problem is null ) return true;
		Superuser.Refuse( "failed", "Not saved: " + problem );
		return false;
	}

	/// <summary>A prefix as it reads in a reply: its tag, or its id when it has no tag.</summary>
	public static string Shown( SuperuserPrefixCatalog catalog, string id )
	{
		var prefix = catalog.Find( id );
		return prefix is null || prefix.Tag == "" ? id : prefix.Tag;
	}
}
