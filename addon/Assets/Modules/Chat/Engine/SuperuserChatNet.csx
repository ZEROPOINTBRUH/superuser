/// <summary>Delivers /pm and /asay. Public chat is handled on the host, not here.</summary>
public sealed class SuperuserChatNet : Component
{
	public void Private( Connection from, Connection to, string text )
	{
		text = (text ?? "").Trim();
		if ( from is null || to is null || text == "" )
		{
			Superuser.Refuse( "invalid", "Name an online player and a message." );
			return;
		}

		var host = SuperuserHost.Find( Scene );
		var gagged = host is null ? "" : host.Gagged ?? "";
		if ( ("," + gagged + ",").Contains( "," + from.SteamId + "," ) )
		{
			Superuser.Refuse( "denied", "You are gagged." );
			return;
		}

		Superuser.Notify( to, $"(private) {from.DisplayName}: {text}" );
		Superuser.Notify( from, $"(to {to.DisplayName}) {text}" );
		Superuser.Reply( "Sent." );
	}

	public void Staff( Connection from, string text )
	{
		text = (text ?? "").Trim();
		if ( text == "" )
		{
			Superuser.Refuse( "invalid", "Write the staff message." );
			return;
		}

		var who = from is null ? "Console" : from.DisplayName;
		var host = SuperuserHost.Find( Scene );
		if ( host is null || host.State is null ) return;
		host.State.TellHolders( host, SuperuserChatModule.SeeStaff, $"Staff · {who}: {text}" );
		Superuser.Reply( "Sent to staff." );
	}

	public static SuperuserChatNet Find( Scene scene )
	{
		if ( scene is null ) return null;
		foreach ( var net in scene.GetAllComponents<SuperuserChatNet>() )
			if ( !net.GameObject.IsDestroyed ) return net;
		return null;
	}

	public static SuperuserChatNet Ensure( Scene scene )
	{
		var existing = Find( scene );
		if ( existing is not null ) return existing;
		var holder = scene.CreateObject( true );
		holder.Name = "Superuser staff messages";
		holder.Flags = holder.Flags | GameObjectFlags.NotSaved;
		Superuser.Own( holder );
		return holder.Components.Create<SuperuserChatNet>();
	}
}
