/// <summary>The punishment rules a new server starts with; owners change them in settings.</summary>
public static class SuperuserDefaultPunishment
{
	public static SuperuserPunishmentSettings Create()
	{
		var limits = new SuperuserRankLimits();
		limits.Set( "moderator", SuperuserModerationKind.VoiceGag, SuperuserDuration.Parse( "1d" ) );
		limits.Set( "moderator", SuperuserModerationKind.Ban, SuperuserDuration.Parse( "1d" ) );

		var warnings = new SuperuserWarningPolicy( SuperuserPunishmentSettings.DefaultWarningExpireDays )
			.At( new SuperuserEscalationStep( 3, SuperuserPunishmentStep.Kick() ) )
			.At( new SuperuserEscalationStep( 5, Restrict( SuperuserModerationKind.Ban, "1d" ) ) );

		var settings = new SuperuserPunishmentSettings( limits, warnings );
		settings.AddTemplate( new SuperuserPunishmentTemplate( "cheating", "Cheating", 0 )
			.Then( Restrict( SuperuserModerationKind.Ban, "7d" ) ).Then( Restrict( SuperuserModerationKind.Ban, "perm" ) ) );
		settings.AddTemplate( new SuperuserPunishmentTemplate( "harassment", "Harassing other players", 90 )
			.Then( SuperuserPunishmentStep.Warn( 1 ) ).Then( SuperuserPunishmentStep.Kick() )
			.Then( Restrict( SuperuserModerationKind.Ban, "1d" ) ).Then( Restrict( SuperuserModerationKind.Ban, "7d" ) ) );
		settings.AddTemplate( new SuperuserPunishmentTemplate( "mic-spam", "Spamming voice chat", 30 )
			.Then( Restrict( SuperuserModerationKind.VoiceGag, "10m" ) ).Then( Restrict( SuperuserModerationKind.VoiceGag, "1h" ) )
			.Then( Restrict( SuperuserModerationKind.VoiceGag, "1d" ) ) );
		settings.AddTemplate( new SuperuserPunishmentTemplate( "griefing", "Griefing other players' builds", 90 )
			.Then( SuperuserPunishmentStep.Kick() ).Then( Restrict( SuperuserModerationKind.Ban, "1d" ) ).Then( Restrict( SuperuserModerationKind.Ban, "30d" ) ) );
		return settings;
	}

	static SuperuserPunishmentStep Restrict( SuperuserModerationKind kind, string length )
		=> SuperuserPunishmentStep.Restrict( kind, SuperuserDuration.Parse( length ) );
}
