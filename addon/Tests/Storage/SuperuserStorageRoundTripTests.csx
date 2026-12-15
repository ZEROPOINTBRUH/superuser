/// <summary>What admins rely on after a restart: expiries, lifted restrictions, denies and the audit day are read back unchanged.</summary>
public static class SuperuserStorageRoundTripTests
{
	const string Admin = "76561199000000001";
	const string Bob = "76561199000000002";
	const long Now = 1796515199;

	public static List<string> Run()
	{
		var failures = new List<string>();
		var ledger = new SuperuserModerationLedger();
		ledger.Restrict( "a1", SuperuserModerationKind.Ban, Bob, Admin, "Cheating \"wallhack\"", "", SuperuserDuration.Parse( "2h" ), Now );
		ledger.Restrict( "a2", SuperuserModerationKind.VoiceGag, Bob, Admin, "Spam", "", SuperuserDuration.Permanent(), Now );
		ledger.Lift( Bob, SuperuserModerationKind.VoiceGag, SuperuserRankResolver.Console, "Appeal", Now + 5 );
		var moderationReader = new SuperuserModerationReader( Reload( SuperuserModerationFormat.WriteSingle( ledger ), "moderation" ) );
		Drain( moderationReader );
		var loaded = moderationReader.Ledger;
		var ban = loaded.Active( Bob, SuperuserModerationKind.Ban, Now + 7199 );
		Check( failures, "ban expiry and reason survive", ban is not null && ban.Reason == "Cheating \"wallhack\"" && loaded.Active( Bob, SuperuserModerationKind.Ban, Now + 7200 ) is null );
		Check( failures, "lifted gag stays lifted, with who and why", loaded.Active( Bob, SuperuserModerationKind.VoiceGag, Now + 10 ) is null
			&& loaded.History( Bob, 0 ).Records[0].RevokedBy == SuperuserRankResolver.Console && loaded.History( Bob, 0 ).Records[0].RevokeReason == "Appeal" );

		var tallied = new SuperuserModerationLedger();
		tallied.RestoreTally( new SuperuserModerationTally( "000000c1", Bob, "cheating", 0, Now - 100 ) );
		var tallyReader = new SuperuserModerationReader( Reload( SuperuserModerationFormat.WriteSingle( tallied ), "moderation" ) );
		Drain( tallyReader );
		Check( failures, "a pruned offence's tally survives", tallyReader.Ledger.Offences( Bob, "cheating", 0 ) == 1 );

		var archived = loaded.All();
		archived.Add( archived[0] );
		var archive = SuperuserModerationFormat.WriteRecords( archived );
		(archive["records"] as JsonArray)[1]["target"] = JsonValue.Create( "nobody" );
		var archiveReader = new SuperuserModerationArchiveReader( Reload( archive, "moderation" ), new HashSet<string>() );
		Drain( archiveReader );
		Check( failures, "an archive skips a repeated record and a bad one, keeping the rest", archiveReader.Records.Count == 1
			&& archiveReader.Duplicates == 1 && archiveReader.Skipped == 1 );
		Check( failures, "one archive file per pruning save", SuperuserStoragePaths.ModerationArchive( Now, 42, 0 ) == "superuser/moderation-archive/2026-12-05.g42.json" );

		var evasion = new SuperuserEvasionSettings();
		evasion.SetWeight( SuperuserEvasionSignal.Subnet, 0 );
		evasion.SetTiers( 30, 120, SuperuserEvasionAction.Kick );
		evasion.SetWindows( 365, 10, 5, 48 );
		evasion.Allow( Bob );
		var evasionBack = SuperuserEvasionFormat.Read( Reload( SuperuserEvasionFormat.Write( evasion ), "evasion" ) );
		Check( failures, "evasion settings and the allow-list survive", evasionBack.Weight( SuperuserEvasionSignal.Subnet ) == 0
			&& evasionBack.Weight( SuperuserEvasionSignal.LowLevel ) == 10 && evasionBack.ActionThreshold == 120 && evasionBack.Action == SuperuserEvasionAction.Kick
			&& evasionBack.IgnoreBansOlderThanDays == 365 && evasionBack.SoonAfterBanHours == 48 && evasionBack.IsAllowed( Bob ) );

		var identities = new SuperuserEvasionIdentities( SuperuserNetworkHash.NewRandom() );
		var seen = identities.Seen( Bob, Now );
		seen.AddName( "Bobby" );
		seen.AddIp( SuperuserNetworkHash.Hash( identities.Salt, "1.2.3.4" ) );
		seen.AddFamilyOwner( Admin );
		seen.Pin( true );
		var identitiesReader = new SuperuserEvasionIdentitiesReader( Reload( SuperuserEvasionIdentitiesFormat.WriteSingle( identities ), "evasion-identities" ) );
		Drain( identitiesReader );
		var back = identitiesReader.Identities.Find( Bob );
		Check( failures, "identities keep the salt and their hashes", identitiesReader.Identities.Salt == identities.Salt && back is not null && back.Pinned
			&& back.HasIp( SuperuserNetworkHash.Hash( identities.Salt, "1.2.3.4" ) ) && back.HasFamilyOwner( Admin ) && back.LastSeen == Now );

		var ranks = SuperuserDefaultRanks.Create();
		ranks.AddUser( new SuperuserRankUser( Bob ).Join( "admin" ) );
		ranks.User( Bob ).Permissions.Set( "admin.players.ban", SuperuserPermissionEffect.Deny );
		var ranksReader = new SuperuserRanksReader( Reload( SuperuserRanksFormat.WriteSingle( ranks ), "ranks" ) );
		Drain( ranksReader );
		var reloaded = ranksReader.Ranks;
		var resolver = new SuperuserRankResolver( reloaded, new SuperuserOwners(), new List<string> { "admin.players.ban", "admin.players.kick" }, false );
		Check( failures, "a player's deny survives", !resolver.Explain( Bob, "admin.players.ban" ).IsAllowed && resolver.Explain( Bob, "admin.players.kick" ).IsAllowed
			&& resolver.Immunity( Bob ) == 50 );

		Check( failures, "audit day files split on the UTC day", SuperuserStoragePaths.AuditDay( Now, 0 ) == "superuser/audit/2026-12-05.json"
			&& SuperuserStoragePaths.AuditDay( Now + 1, 0 ) == "superuser/audit/2026-12-06.json" );
		return failures;
	}

	// Through text and back, as a save and a restart would
	static JsonObject Reload( JsonObject data, string kind )
	{
		var text = SuperuserDocumentFormat.Write( new SuperuserDocument( kind, 1, 1, data ) );
		return SuperuserDocumentFormat.Read( text, kind, 1 ).Document.Data;
	}

	static void Drain( SuperuserStepReader reader )
	{
		for ( var frame = 0; frame < 100 && !reader.Step(); frame++ ) { }
		if ( reader.Error is not null ) throw new Exception( reader.Error );
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "StorageRoundTrip: " + what );
	}
}
