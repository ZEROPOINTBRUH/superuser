/// <summary>Small pieces every menu list and part is written with: times as UTC ticks, rank titles, paging and search.</summary>
public static class SuperuserMenuJson
{
	/// <summary>UTC Unix seconds as UTC ticks (what the client's rows hold); 0 stays 0.</summary>
	public static long Ticks( long seconds ) => seconds <= 0 ? 0 : SuperuserUtc.ToDateTime( seconds ).Ticks;

	/// <summary>A rank's title from its key: "moderator" → "Moderator", "player" → "Player".</summary>
	public static string Title( string rank )
	{
		if ( string.IsNullOrEmpty( rank ) ) return "";
		return char.ToUpperInvariant( rank[0] ) + rank.Substring( 1 ).Replace( '_', ' ' );
	}

	/// <summary>Whether <paramref name="search"/> ("" matches all, any case) is in the name or the Steam ID.</summary>
	public static bool Matches( string search, string name, string steamId )
	{
		if ( search == "" ) return true;
		var lower = search.ToLowerInvariant();
		return (name ?? "").ToLowerInvariant().Contains( lower ) || (steamId ?? "").Contains( lower );
	}

	/// <summary>The index of a page's first item, the page kept inside the list.</summary>
	public static int First( int count, int page )
	{
		var pages = Pages( count );
		return Math.Min( Math.Max( 0, page ), pages - 1 ) * SuperuserMenuHost.PageSize;
	}

	public static int Pages( int count ) => Math.Max( 1, (count + SuperuserMenuHost.PageSize - 1) / SuperuserMenuHost.PageSize );

	/// <summary>An answer with a page of items: {"ok":true,"count","pages","items"}.</summary>
	public static JsonObject Page( JsonArray items, int count )
	{
		var answer = new JsonObject();
		answer["ok"] = JsonValue.Create( true );
		answer["count"] = JsonValue.Create( count );
		answer["pages"] = JsonValue.Create( Pages( count ) );
		answer["items"] = items;
		return answer;
	}

	/// <summary>A one-item answer (a profile, a rank, a module).</summary>
	public static JsonObject One( JsonObject item )
	{
		var items = new JsonArray();
		items.Add( item );
		return Page( items, 1 );
	}

	public static JsonObject Failed( string problem )
	{
		var answer = new JsonObject();
		answer["ok"] = JsonValue.Create( false );
		answer["problem"] = JsonValue.Create( problem ?? "" );
		return answer;
	}

	/// <summary>A moderation record as the profile lists it.</summary>
	public static JsonObject Record( SuperuserHostState state, SuperuserModerationRecord record, long now )
	{
		var json = new JsonObject();
		json["id"] = JsonValue.Create( record.Id );
		json["kind"] = JsonValue.Create( Kind( record.Kind ) );
		json["reason"] = JsonValue.Create( record.Reason );
		json["actorName"] = JsonValue.Create( Name( state, record.Actor ) );
		json["actorSteamId"] = JsonValue.Create( record.Actor == SuperuserRankResolver.Console ? "" : record.Actor );
		json["created"] = JsonValue.Create( Ticks( record.Created ) );
		json["expires"] = JsonValue.Create( Ticks( record.Expires ) );
		json["state"] = JsonValue.Create( SuperuserModerationMenu.RecordState( record, now ) );
		json["points"] = JsonValue.Create( record.Points );
		SuperuserModerationMenu.WritePunishmentMeta( json, record, Edits( state, record ) );
		return json;
	}

	/// <summary>The edits recorded on <paramref name="record"/>, oldest first.</summary>
	public static JsonArray Edits( SuperuserHostState state, SuperuserModerationRecord record )
	{
		var items = new JsonArray();
		var edits = record.Edits();
		for ( var i = 0; i < edits.Count && i < SuperuserModerationRecord.MaximumEdits; i++ )
			items.Add( SuperuserModerationMenu.EditJson( edits[i], Name( state, edits[i].Actor ) ) );
		return items;
	}

	public static string Kind( SuperuserModerationKind kind )
	{
		switch ( kind )
		{
			case SuperuserModerationKind.Ban: return "ban";
			case SuperuserModerationKind.VoiceGag: return "gag";
			case SuperuserModerationKind.Warn: return "warn";
			case SuperuserModerationKind.Note: return "note";
		}

		return "kick";
	}

	/// <summary>A Steam ID's name: online, else last seen, else ""; "Server" for the console.</summary>
	public static string Name( SuperuserHostState state, string steamId )
	{
		if ( steamId == SuperuserRankResolver.Console ) return "Server";
		var online = state.FindPlayer( steamId );
		return online is not null ? online.DisplayName : state.Menu.Seen.Name( steamId );
	}

	public static JsonArray Texts( List<string> values ) => SuperuserJson.TextArray( values );
}
