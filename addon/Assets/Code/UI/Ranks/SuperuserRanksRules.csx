/// <summary>
/// What the Ranks section lets this admin do, and how it words things. The UI only hides and explains: the host
/// decides every change again (<c>SuperuserRankResolver.MayEditRanks</c>, <c>MayChangeRank</c>), and these refusals use
/// its words. Rank lookups walk the ranks the section has (the "ranks" list's page); call them per build or click.
/// </summary>
public static class SuperuserRanksRules
{
	public const string Owner = "owner";
	public const string Player = "player";
	public const int MostRanks = 64;
	const long TicksPerMinute = 600000000L;

	/// <summary>The Core's words for a refused delete.</summary>
	public const string InUse = "Cannot delete player or a referenced group; remove explicit references first.";

	/// <summary>Whether this admin may change rank definitions (owners only).</summary>
	public static bool MayEdit( SuperuserMenuData data ) => data.IsOwner();

	/// <summary>Why this admin can't give or take <paramref name="rank"/>; "" when they can.</summary>
	public static string AssignRefusal( SuperuserMenuData data, SuperuserMenuRank rank )
	{
		if ( rank is null ) return "There is no such rank.";
		if ( !data.Has( SuperuserPermissions.RanksManage ) ) return "Giving ranks needs '" + SuperuserPermissions.RanksManage + "'.";
		if ( rank.Id == Owner ) return data.IsOwner() ? "" : "Only owners can make or unmake owners.";
		if ( data.IsOwner() || rank.Immunity < data.Immunity() ) return "";
		return $"You can only give or take ranks below your own ('{rank.Id}' has immunity {rank.Immunity}, yours {data.Immunity()}).";
	}

	/// <summary>Why <paramref name="rank"/> can't be deleted; "" when it can.</summary>
	public static string DeleteRefusal( SuperuserMenuData data, List<SuperuserMenuRank> ranks, SuperuserMenuRank rank )
	{
		if ( !MayEdit( data ) ) return "Only owners can create, delete or change ranks.";
		if ( rank.Id == Owner || rank.Id == Player || rank.Members > 0 ) return InUse;
		for ( int i = 0; i < ranks.Count && i < MostRanks; i++ )
			if ( ranks[i].Parents.Contains( rank.Id ) ) return InUse;
		return "";
	}

	public static SuperuserMenuRank Find( List<SuperuserMenuRank> ranks, string id )
	{
		for ( int i = 0; i < ranks.Count && i < MostRanks; i++ )
			if ( ranks[i].Id == id ) return ranks[i];
		return null;
	}

	/// <summary>A rank's name as shown ("Moderator"); its id when unknown.</summary>
	public static string TitleOf( List<SuperuserMenuRank> ranks, string id )
	{
		var rank = Find( ranks, id );
		return rank is null || rank.Title == "" ? id : rank.Title;
	}

	public static string Title( SuperuserMenuRank rank ) => rank.Title != "" ? rank.Title : rank.Id;

	/// <summary>A player's name as shown: their name, else their Steam id.</summary>
	public static string Name( SuperuserMenuRankMember member ) => member.Name != "" ? member.Name : member.SteamId;

	/// <summary>How long a rank has left: "Permanent", "2 d 3 h left", "Ending".</summary>
	public static string Until( long expiresTicks )
	{
		if ( expiresTicks <= 0 ) return SuperuserLocale.Text( "Permanent" );
		var minutes = (expiresTicks - System.DateTime.UtcNow.Ticks) / TicksPerMinute;
		if ( minutes < 1 ) return SuperuserLocale.Text( "Ending" );
		if ( minutes < 60 ) return minutes + " min left";
		if ( minutes < 1440 ) return (minutes / 60) + " h " + (minutes % 60) + " min left";
		return (minutes / 1440) + " d " + (minutes % 1440 / 60) + " h left";
	}

	/// <summary>The time a rank has left as a command length ("95m"), "" for a permanent one: what Undo gives back.</summary>
	public static string Remaining( long expiresTicks )
	{
		if ( expiresTicks <= 0 ) return "";
		var minutes = (expiresTicks - System.DateTime.UtcNow.Ticks + TicksPerMinute - 1) / TicksPerMinute;
		return Math.Max( 1L, minutes ) + "m";
	}

	/// <summary>Whether <paramref name="ancestor"/> is <paramref name="id"/> or among the ranks it inherits (bounded stack, no recursion).</summary>
	public static bool Inherits( List<SuperuserMenuRank> ranks, string id, string ancestor )
	{
		var stack = new List<string> { id };
		var seen = new HashSet<string>();
		for ( int step = 0; stack.Count > 0 && step < MostRanks; step++ )
		{
			var at = stack[stack.Count - 1];
			stack.RemoveAt( stack.Count - 1 );
			if ( at == ancestor ) return true;
			if ( !seen.Add( at ) ) continue;
			var rank = Find( ranks, at );
			if ( rank is null ) continue;
			for ( int p = 0; p < rank.Parents.Count && p < 16; p++ ) stack.Add( rank.Parents[p] );
		}
		return false;
	}

	/// <summary>The parents as a command argument: "a,b" or "none".</summary>
	public static string ParentsArgument( List<string> parents ) => parents.Count == 0 ? "none" : string.Join( ",", parents );

	/// <summary>A number as text padded with zeros to <paramref name="width"/> digits, so it sorts as text.</summary>
	public static string Pad( int value, int width )
	{
		var text = Math.Max( 0, value ).ToString();
		for ( int i = text.Length; i < width && i < 16; i++ ) text = "0" + text;
		return text;
	}

	/// <summary>A query for one page of <paramref name="list"/>.</summary>
	public static SuperuserMenuQuery Query( string list, string key, string search, int page )
	{
		var query = new SuperuserMenuQuery();
		query.List = list;
		query.Key = key;
		query.Search = (search ?? "").Trim();
		query.Page = page;
		return query;
	}
}
