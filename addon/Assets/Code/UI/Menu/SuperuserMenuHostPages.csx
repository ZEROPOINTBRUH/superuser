/// <summary>Fills a page from the host's answer: its items as the list's row class (a module's own list keeps JsonObjects).</summary>
public static class SuperuserMenuHostPages
{
	public static void Fill( SuperuserMenuPage page, JsonObject answer )
	{
		page.Version = SuperuserMenuHostRows.Int( answer, "version" );
		if ( !SuperuserMenuHostRows.Bool( answer, "ok" ) )
		{
			page.State = "failed";
			page.Problem = SuperuserMenuHostRows.Text( answer, "problem" );
			return;
		}

		page.Items.Clear();
		string list = page.Query.List;
		if ( answer["items"] is JsonArray items )
			for ( int i = 0; i < items.Count && i < SuperuserMenuPage.PageSize; i++ )
			{
				var item = Item( list, items[i] );
				if ( item is not null ) page.Items.Add( item );
			}

		page.Count = SuperuserMenuHostRows.Int( answer, "count" );
		page.Pages = Math.Max( 1, SuperuserMenuHostRows.Int( answer, "pages" ) );
		page.State = "ok";
		page.Problem = "";
	}

	static object Item( string list, JsonNode node )
	{
		if ( list == "addresses" ) return node is JsonValue value ? SuperuserMenuHostRows.Value( value ) : null;
		var json = node as JsonObject;
		if ( json is null ) return null;
		switch ( list )
		{
			case "players":
			case "recent":
			case "seen": return SuperuserMenuHostRows.Player( json );
			case "restrictions": return SuperuserMenuHostRows.Restriction( json );
			case "profile": return SuperuserMenuHostRows.Profile( json );
			case "history":
			case "notes": return SuperuserMenuHostRows.Record( json );
			case "linked": return SuperuserMenuHostRows.Linked( json );
			case "evidence": return SuperuserMenuHostRows.Evidence( json );
			case "reports": return SuperuserMenuHostRows.Report( json );
			case "ranks":
			case "rank": return SuperuserMenuHostRows.Rank( json );
			case "members":
			case "user": return SuperuserMenuHostRows.Member( json );
			case "permissions":
			case "granted": return SuperuserMenuHostRows.Permission( json );
			case "modules":
			case "module": return SuperuserMenuHostRows.Module( json );
		}

		// A module's own list: its items as they came (a copy, so they belong to no answer)
		return JsonNode.Parse( json.ToJsonString() );
	}
}
