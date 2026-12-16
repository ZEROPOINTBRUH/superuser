/// <summary>One query, shared with other windows through the menu. Leave lost requests to the feed's retry timer.</summary>
public sealed class SuperuserPerformanceFeed
{
	SuperuserMenuQuery _query = new SuperuserMenuQuery();
	int _stamp;
	int _version = -1;
	float _check;
	float _interval;
	public SuperuserMenuPage Page { get; private set; }
	public JsonObject First => Page is not null && Page.Items.Count > 0 ? Page.Items[0] as JsonObject : null;
	public string Problem { get; private set; } = "";

	public SuperuserPerformanceFeed( string list, float interval )
	{
		_query.List = list;
		_interval = interval;
	}

	public void Reset( string key )
	{
		_query.Key = key;
		Page = null;
		_stamp = -1;
		_version = -1;
		_check = 0f;
		Problem = "";
	}

	public bool Update( SuperuserMenuData data )
	{
		var now = RealTime.Now;
		if ( _version == data.Version() && now < _check ) return false;
		_version = data.Version();
		_check = now + 0.25f;
		var page = data.Page( _query );
		var age = now - page.AnsweredAt;
		var problem = page.State == "failed" ? page.Problem : "";
		if ( page.Stamp == 0 ) problem = "Waiting for host";
		else if ( age > _interval + 4f ) problem = "Host not responding";
		if ( page.State != "pending" && age >= _interval )
		{
			page.State = "pending";
			page.Sent = false;
		}
		if ( page.Stamp == _stamp && problem == Problem ) return false;
		_stamp = page.Stamp;
		Problem = problem;
		Page = problem == "" ? page : null;
		return true;
	}

	public JsonArray Rows()
	{
		var result = new JsonArray();
		if ( Page is not null ) foreach ( var item in Page.Items ) result.Add( JsonNode.Parse( ((JsonObject)item).ToJsonString() ) );
		return result;
	}

	public static bool Running( SuperuserMenuData data, string id )
	{
		foreach ( var module in data.Modules() ) if ( module.Id == id ) return module.Running;
		return false;
	}
}
