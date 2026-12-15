/// <summary>
/// The question before a map change or restart (it can't be undone: everyone reloads): the map's thumbnail, title and
/// ident, what happens, and an optional countdown (none, 10, 30 or 60 s) during which everyone is told in chat. The
/// red button's tooltip is the command that runs.
/// </summary>
public static class SuperuserMapsConfirm
{
	/// <summary>Opens it over the menu; <paramref name="confirmed"/> hears the countdown picked ("0", "10", "30", "60").</summary>
	public static SuperuserModal Open( Sandbox.UI.Panel anyPanel, SuperuserMapsInfo map, bool restart, string seconds, bool countdowns, System.Action<string> confirmed )
	{
		var modal = SuperuserModal.Open( anyPanel, "m", SuperuserLocale.Text( restart ? "Restart the map?" : "Change the map?" ), "" );
		modal.AddClass( "maps-confirm" );
		modal.StyleSheet.Load( SuperuserMapsSection.StyleSheetPath );
		var head = modal.Body.AddChild<Sandbox.UI.Panel>( "maps-confirm-map" );
		var thumb = head.AddChild<Sandbox.UI.Panel>( "maps-confirm-thumb" );
		if ( map.Thumb != "" ) thumb.Style.SetBackgroundImage( map.Thumb );
		else SuperuserIcons.Add( thumb, "flag" ).AddClass( "maps-thumb-glyph" );
		var words = head.AddChild<Sandbox.UI.Panel>( "maps-confirm-words" );
		SuperuserText.Clip( words.AddChild( new Sandbox.UI.Label( map.Title ) ) ).AddClass( "maps-confirm-title" );
		SuperuserText.Clip( words.AddChild( new Sandbox.UI.Label( map.Ident ) ) ).AddClass( "maps-confirm-ident" );
		var text = SuperuserLocale.Text( restart ? "Everyone on the server reloads, and the map starts over." : "Everyone on the server reloads into this map." );
		modal.Body.AddChild( new Sandbox.UI.Label( text ) ).AddClass( "modal-text" );

		var row = modal.Body.AddChild<Sandbox.UI.Panel>( "maps-confirm-countdown" );
		row.AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( "Countdown" ) ) ).AddClass( "maps-confirm-label" );
		var countdown = row.AddChild( new SuperuserSegmented() );
		countdown.Add( "0", SuperuserLocale.Text( "None" ), "", SuperuserLocale.Text( "Change it at once" ) );
		if ( !countdowns ) seconds = "0";
		else countdown.Add( "10", "10 s", "", "Tell everyone in chat, then change it in 10 seconds" );
		if ( countdowns ) countdown.Add( "30", "30 s", "", "Tell everyone in chat, then change it in 30 seconds" );
		if ( countdowns ) countdown.Add( "60", "60 s", "", "Tell everyone in chat, then change it in a minute" );
		countdown.Set( seconds, false );

		System.Action cancel = modal.Close;
		modal.AddAction( SuperuserLocale.Text( "Cancel" ), "secondary", cancel );
		System.Action yes = () =>
		{
			var picked = countdown.Value;
			modal.Close();
			confirmed( picked );
		};
		var go = modal.AddAction( SuperuserLocale.Text( restart ? "Restart" : "Change map" ), "destructive danger", yes );
		go.Tooltip = restart ? "/restart" : "/map " + map.Ident;
		return modal;
	}
}
