/// <summary>German (de) translations for the Superuser admin menu, loaded on demand.</summary>
public static class SuperuserLocaleDe
{
	public static void Fill( Dictionary<string, string> d )
	{
		Nav( d );
		Actions( d );
		Home( d );
		Players( d );
		PlayersProfile( d );
		Bans( d );
		Commands( d );
		Settings( d );
		Ranks( d );
		Logs( d );
		Modules( d );
		CAnticheat( d );
		CAnticheatChecks( d );
		PrefixesAndMaps( d );
		Common( d );
		UiStrings1( d );
		UiStrings2( d );
		UiStrings3( d );
		UiStrings4( d );
		UiStrings5( d );
		UiStrings6( d );
	}

	static void Nav( Dictionary<string, string> d )
	{
		d["Home"] = "Übersicht";
		d["Players"] = "Spieler";
		d["Bans"] = "Banns";
		d["Commands"] = "Befehle";
		d["Settings"] = "Einstellungen";
		d["Ranks"] = "Ränge";
		d["Logs"] = "Protokolle";
		d["Modules"] = "Module";
		d["Maps"] = "Karten";
		d["Prefixes"] = "Präfixe";
		d["CAnticheat"] = "CAnticheat";
		d["Search"] = "Suche";
		d["Search sections, players, commands and settings"] = "Bereiche, Spieler, Befehle und Einstellungen durchsuchen";
		d["Go to a section, player, command or setting"] = "Zu Bereich, Spieler, Befehl oder Einstellung springen";
		d["In its own window: click to bring it to the front"] = "Im eigenen Fenster: klicken, um es in den Vordergrund zu holen";
		d["Bring it back here"] = "Hierher zurückholen";
		d["This section is already in its own window."] = "Dieser Bereich ist bereits in einem eigenen Fenster offen.";
		d["This section stopped working"] = "Dieser Bereich funktioniert nicht mehr";
	}

	static void Actions( Dictionary<string, string> d )
	{
		d["Save"] = "Speichern";
		d["Cancel"] = "Abbrechen";
		d["Close"] = "Schließen";
		d["Delete"] = "Löschen";
		d["Remove"] = "Entfernen";
		d["Add"] = "Hinzufügen";
		d["Reset"] = "Zurücksetzen";
		d["Revert"] = "Verwerfen";
		d["Retry"] = "Erneut versuchen";
		d["Undo"] = "Rückgängig";
		d["Redo"] = "Wiederholen";
		d["Open"] = "Öffnen";
		d["Copy"] = "Kopieren";
		d["Clear"] = "Leeren";
		d["Clear filters"] = "Filter zurücksetzen";
		d["Export"] = "Exportieren";
		d["Import"] = "Importieren";
		d["Refresh"] = "Aktualisieren";
		d["Pin"] = "Anheften";
		d["Unpin"] = "Lösen";
		d["Maximise"] = "Maximieren";
		d["Minimise"] = "Minimieren";
		d["Restore"] = "Wiederherstellen";
		d["Show it"] = "Anzeigen";
	}

	static void Home( Dictionary<string, string> d )
	{
		d["Server"] = "Server";
		d["Map"] = "Karte";
		d["Uptime"] = "Laufzeit";
		d["Staff online"] = "Team online";
		d["Needs you"] = "Erfordert Aufmerksamkeit";
		d["Nothing needs you right now"] = "Derzeit gibt es nichts zu tun";
		d["Open reports"] = "Offene Meldungen";
		d["Open reports ({0})"] = "Offene Meldungen ({0})";
		d["Handle"] = "Bearbeiten";
		d["Dismiss"] = "Verwerfen";
		d["Recent activity"] = "Letzte Aktivitäten";
		d["All activity"] = "Alle Aktivitäten";
		d["No staff actions yet"] = "Noch keine Team-Aktionen";
		d["Waiting for the server"] = "Warte auf den Server";
		d["Unnamed server"] = "Unbenannter Server";
		d["Open player profile"] = "Spielerprofil öffnen";
		d["Handled report #{0}"] = "Meldung #{0} bearbeitet";
		d["Dismissed report #{0}"] = "Meldung #{0} verworfen";
		d["Workshop map {0}"] = "Workshop-Karte {0}";
	}

	static void Players( Dictionary<string, string> d )
	{
		d["Online"] = "Online";
		d["Recently left"] = "Kürzlich verlassen";
		d["Name"] = "Name";
		d["Rank"] = "Rang";
		d["Ping"] = "Ping";
		d["State"] = "Status";
		d["Playtime"] = "Spielzeit";
		d["Steam ID"] = "Steam-ID";
		d["Player"] = "Spieler";
		d["Players on the server now"] = "Aktuelle Spieler auf dem Server";
		d["Nobody is online"] = "Niemand ist online";
		d["Nobody left lately"] = "Kürzlich hat niemand verlassen";
		d["Open profile"] = "Profil öffnen";
		d["Back to the players"] = "Zurück zur Spielerliste";
		d["Copy name"] = "Namen kopieren";
		d["Copy Steam ID"] = "Steam-ID kopieren";
		d["Kick"] = "Kicken";
		d["Ban"] = "Bannen";
		d["Gag"] = "Stummschalten";
		d["Warn"] = "Verwarnen";
		d["Ban permanently"] = "Dauerhaft bannen";
		d["Reason"] = "Grund";
		d["Recent reasons"] = "Letzte Gründe";
		d["Add note"] = "Notiz hinzufügen";
		d["Notes"] = "Notizen";
		d["Warnings"] = "Verwarnungen";
		d["History"] = "Verlauf";
		d["Moderation"] = "Moderation";
	}

	static void PlayersProfile( Dictionary<string, string> d )
	{
		d["Connection"] = "Verbindung";
		d["First seen"] = "Erstmals gesehen";
		d["Last seen"] = "Zuletzt gesehen";
		d["Sessions"] = "Sitzungen";
		d["Earlier names"] = "Frühere Namen";
		d["Linked accounts"] = "Verknüpfte Konten";
		d["Ban-evasion score"] = "Bannumgehungs-Wert";
		d["Anticheat flags"] = "Anticheat-Meldungen";
		d["In force"] = "Aktiv";
		d["Expired"] = "Abgelaufen";
		d["Lifted"] = "Aufgehoben";
		d["Never seen here"] = "Noch nie hier gewesen";
		d["No actions"] = "Keine Aktionen";
		d["No ban or gag in force."] = "Kein aktiver Bann oder Sprachbann.";
		d["No flags."] = "Keine Meldungen.";
		d["No linked accounts."] = "Keine verknüpften Konten.";
		d["No notes."] = "Keine Notizen.";
		d["Nothing on record."] = "Keine Einträge vorhanden.";
		d["You can't act on this player"] = "Du kannst auf diesen Spieler nicht einwirken";
		d["Loading player"] = "Spieler wird geladen";
		d["Unknown player"] = "Unbekannter Spieler";
	}

	static void Bans( Dictionary<string, string> d )
	{
		d["Bans and gags"] = "Banns und Stummschaltungen";
		d["Gags"] = "Stummschaltungen";
		d["All"] = "Alle";
		d["Kind"] = "Art";
		d["By"] = "Von";
		d["When"] = "Wann";
		d["Length"] = "Dauer";
		d["Time left"] = "Restzeit";
		d["Permanent"] = "Dauerhaft";
		d["Never ends"] = "Endet nie";
		d["Lift"] = "Aufheben";
		d["Lift ban"] = "Entbannen";
		d["Ungag"] = "Stummschaltung aufheben";
		d["Lifting…"] = "Wird aufgehoben…";
		d["Reason (optional)"] = "Grund (optional)";
		d["Open player"] = "Spieler öffnen";
		d["Show in logs"] = "Im Protokoll zeigen";
		d["Search name, Steam ID, reason or issuer"] = "Nach Name, Steam-ID, Grund oder Aussteller suchen";
		d["No bans or gags match."] = "Keine passenden Banns oder Stummschaltungen.";
		d["No one is banned or gagged."] = "Niemand ist gebannt oder stummgeschaltet.";
		d["You can't see bans or gags."] = "Du darfst Banns und Stummschaltungen nicht einsehen.";
	}

	static void Commands( Dictionary<string, string> d )
	{
		d["Type a command"] = "Befehl eingeben";
		d["Type a command; Enter runs it"] = "Befehl eingeben; Enter führt ihn aus";
		d["Tab completes   Enter runs   Esc closes"] = "Tab ergänzt   Enter führt aus   Esc schließt";
		d["Search commands"] = "Befehle suchen";
		d["Pick a command on the left."] = "Wähle links einen Befehl aus.";
		d["No command matches."] = "Kein passender Befehl.";
		d["No commands you can run."] = "Keine ausführbaren Befehle verfügbar.";
		d["No command starts like that."] = "Kein Befehl beginnt so.";
		d["Command bar key"] = "Taste für Befehlsleiste";
		d["Optional"] = "Optional";
		d["For good"] = "Dauerhaft";
		d["Any text"] = "Beliebiger Text";
		d["A number"] = "Eine Zahl";
		d["A whole number"] = "Eine ganze Zahl";
		d["Name or Steam ID"] = "Name oder Steam-ID";
		d["Running…"] = "Wird ausgeführt…";
		d["Done."] = "Erledigt.";
		d["Undone."] = "Rückgängig gemacht.";
		d["It didn't work."] = "Das hat nicht funktioniert.";
	}

	static void Settings( Dictionary<string, string> d )
	{
		d["Menu"] = "Menü";
		d["Yours alone: kept on this machine."] = "Nur für dich: lokal auf diesem Gerät gespeichert.";
		d["Menu key"] = "Menütaste";
		d["Tap it to open or close the menu. Function keys belong to the game."] = "Zum Öffnen oder Schließen antippen. Funktionstasten gehören dem Spiel.";
		d["Hold the key to peek"] = "Gedrückt halten zum Reinschauen";
		d["Holding the menu key opens the menu until you let go."] = "Gedrückthalten öffnet das Menü bis zum Loslassen.";
		d["Freeze movement while open"] = "Bewegung bei geöffnetem Menü sperren";
		d["Off: you can still walk with the menu open."] = "Aus: Du kannst dich mit offenem Menü weiter bewegen.";
		d["Reduce motion"] = "Bewegungen reduzieren";
		d["Fades instead of movement; no glows or counting."] = "Einblenden statt Bewegungen; kein Leuchten oder Hochzählen.";
		d["Search settings"] = "Einstellungen suchen";
		d["Expand all"] = "Alle ausklappen";
		d["Collapse all"] = "Alle einklappen";
		d["Reset all changed settings in this category, including those hidden by search?"] = "Alle geänderten Einstellungen dieser Kategorie zurücksetzen, auch die durch die Suche ausgeblendeten?";
		d["Language"] = "Sprache";
		d["Default language"] = "Standardsprache";
		d["Menu language for admins who have not picked their own."] = "Menüsprache für Admins ohne eigene Sprachwahl.";
		d["Audit"] = "Prüfprotokoll";
		d["Days of audit log kept"] = "Aufbewahrung des Prüfprotokolls (Tage)";
		d["Ban evasion"] = "Bannumgehung";
		d["Days identities are kept"] = "Aufbewahrung von Identitäten (Tage)";
		d["Alert staff from score"] = "Team warnen ab Punktzahl";
		d["Kick from score"] = "Kicken ab Punktzahl";
		d["Join alerts"] = "Beitrittshinweise";
		d["Alert staff about returning offenders"] = "Team bei wiederkehrenden Regelbrechern warnen";
		d["Look back days"] = "Rückblick-Zeitraum (Tage)";
		d["How to appeal a ban"] = "Hinweis zum Entbannungsantrag";
	}

	static void Ranks( Dictionary<string, string> d )
	{
		d["New rank"] = "Neuer Rang";
		d["Create rank"] = "Rang erstellen";
		d["Delete rank"] = "Rang löschen";
		d["Give rank"] = "Rang vergeben";
		d["Change rank"] = "Rang ändern";
		d["Remove from rank"] = "Rang entziehen";
		d["Immunity"] = "Immunität";
		d["Inherits"] = "Erbt von";
		d["Inherit a rank"] = "Rang erben";
		d["Members"] = "Mitglieder";
		d["Permissions"] = "Berechtigungen";
		d["Limits"] = "Grenzen";
		d["Direct"] = "Direkt";
		d["Check access"] = "Zugriff prüfen";
		d["Allow"] = "Erlauben";
		d["Allowed"] = "Erlaubt";
		d["Deny"] = "Verweigern";
		d["Denied"] = "Verweigert";
		d["Granted"] = "Gewährt";
		d["Not granted"] = "Nicht gewährt";
		d["No limit"] = "Kein Limit";
		d["Longest ban"] = "Maximale Banndauer";
		d["Longest gag"] = "Maximale Stummschaltdauer";
		d["Search members"] = "Mitglieder suchen";
		d["Search permissions"] = "Berechtigungen suchen";
	}

	static void Logs( Dictionary<string, string> d )
	{
		d["Audit log"] = "Prüfprotokoll";
		d["Connections"] = "Verbindungen";
		d["Kills"] = "Kills";
		d["Spawns"] = "Spawns";
		d["Tools"] = "Werkzeuge";
		d["Actor"] = "Akteur";
		d["Target"] = "Ziel";
		d["Command"] = "Befehl";
		d["Outcome"] = "Ergebnis";
		d["Details"] = "Details";
		d["Range"] = "Zeitraum";
		d["Time (UTC)"] = "Zeit (UTC)";
		d["Any command"] = "Jeder Befehl";
		d["Any outcome"] = "Jedes Ergebnis";
		d["Last 24 hours"] = "Letzte 24 Stunden";
		d["Last 7 days"] = "Letzte 7 Tage";
		d["Last 30 days"] = "Letzte 30 Tage";
		d["Everything kept"] = "Gesamter Verlauf";
		d["Success"] = "Erfolgreich";
		d["Failed"] = "Fehlgeschlagen";
		d["Refused"] = "Abgelehnt";
		d["No change"] = "Keine Änderung";
		d["Retention and export"] = "Aufbewahrung und Export";
	}

	static void Modules( Dictionary<string, string> d )
	{
		d["Module"] = "Modul";
		d["Source"] = "Quelle";
		d["Version"] = "Version";
		d["Author"] = "Autor";
		d["Added"] = "Bietet";
		d["Bundled"] = "Integriert";
		d["Workshop"] = "Workshop";
		d["Running"] = "Aktiv";
		d["On"] = "An";
		d["Off"] = "Aus";
		d["Not installed"] = "Nicht installiert";
		d["Needs"] = "Benötigt";
		d["Needed by"] = "Benötigt von";
		d["Documentation"] = "Dokumentation";
		d["Read its guide"] = "Anleitung lesen";
		d["Back to all modules"] = "Zurück zu allen Modulen";
		d["Search modules"] = "Module suchen";
		d["No modules are installed"] = "Keine Module installiert";
	}

	static void CAnticheat( Dictionary<string, string> d )
	{
		d["Check"] = "Prüfung";
		d["Flags 24h"] = "Treffer 24h";
		d["Last flag"] = "Letzter Treffer";
		d["Recent flags"] = "Aktuelle Treffer";
		d["No flags yet"] = "Noch keine Treffer";
		d["Evidence"] = "Beweise";
		d["Options"] = "Optionen";
		d["CAnticheat options"] = "CAnticheat-Optionen";
		d["Sensitivity"] = "Empfindlichkeit";
		d["Lenient"] = "Tolerant";
		d["Standard"] = "Standard";
		d["Strict"] = "Streng";
		d["Custom"] = "Benutzerdefiniert";
		d["Action"] = "Maßnahme";
		d["Strikes"] = "Verstöße";
		d["Dry run"] = "Testlauf";
		d["Silent"] = "Lautlos";
		d["Alerts"] = "Hinweise";
		d["Advanced"] = "Erweitert";
		d["Screenshots"] = "Screenshots";
		d["Open screenshot"] = "Screenshot öffnen";
		d["Export and import"] = "Exportieren und importieren";
		d["Last 30 seconds"] = "Letzte 30 Sekunden";
		d["Every check rests (CAnticheat off)."] = "Alle Prüfungen ruhen (CAnticheat aus).";
	}

	static void CAnticheatChecks( Dictionary<string, string> d )
	{
		d["Aimbot"] = "Aimbot";
		d["pSilent"] = "pSilent";
		d["Silent aim"] = "Silent Aim";
		d["Triggerbot"] = "Triggerbot";
		d["ESP / wallhack"] = "ESP / Wallhack";
		d["Ammo"] = "Munition";
		d["Impossible angles"] = "Unmögliche Blickwinkel";
		d["Bait player"] = "Köder-Spieler";
		d["Floods"] = "Anfragen-Flood";
		d["Heartbeat"] = "Heartbeat";
		d["Honeypots"] = "Fallen";
		d["Join floods"] = "Beitritts-Flood";
		d["Lag blame"] = "Lag-Verursacher";
		d["Names"] = "Namen";
		d["Shot validation"] = "Schussprüfung";
		d["No spread"] = "Kein Streukreis";
		d["Visual tampering"] = "Grafikmanipulation";
		d["Air jump"] = "Luftsprung";
		d["Cameras"] = "Kameras";
		d["Prop driving"] = "Prop-Steuerung";
		d["Fake lag"] = "Fake-Lag";
		d["Fly and noclip"] = "Fliegen und Noclip";
		d["Physgun and carry"] = "Physgun und Tragen";
		d["Ownership"] = "Eigentumsschutz";
		d["Prop kills"] = "Prop-Kills";
		d["Spawn and dupe guard"] = "Spawn- und Dupe-Schutz";
		d["Speed"] = "Geschwindigkeit";
		d["Prop surf"] = "Prop-Surf";
		d["Teleport"] = "Teleport";
		d["Throw speed"] = "Wurfgeschwindigkeit";
		d["Out of world"] = "Außerhalb der Karte";
	}

	static void PrefixesAndMaps( Dictionary<string, string> d )
	{
		d["New prefix"] = "Neues Präfix";
		d["No prefix"] = "Kein Präfix";
		d["Tag"] = "Tag";
		d["Tag effect"] = "Tag-Effekt";
		d["Name effect"] = "Namenseffekt";
		d["Effects"] = "Effekte";
		d["Presets"] = "Vorlagen";
		d["Preview as"] = "Vorschau als";
		d["Custom code"] = "Eigener Code";
		d["Edit the code"] = "Code bearbeiten";
		d["Body tag"] = "Körper-Tag";
		d["Display"] = "Anzeige";
		d["Playing now"] = "Aktiv";
		d["Change map"] = "Karte wechseln";
		d["Change the map?"] = "Karte wechseln?";
		d["Restart"] = "Neu starten";
		d["Restart the map?"] = "Karte neu starten?";
		d["Browse"] = "Durchsuchen";
		d["Favourites"] = "Favoriten";
		d["Recent"] = "Zuletzt";
		d["Popular"] = "Beliebt";
		d["Trending"] = "Im Trend";
		d["Newest"] = "Neueste";
		d["Search sbox.game's maps"] = "Karten auf sbox.game suchen";
	}

	static void Common( Dictionary<string, string> d )
	{
		d["Loading"] = "Wird geladen";
		d["Loading…"] = "Wird geladen…";
		d["Saving"] = "Wird gespeichert";
		d["Saved"] = "Gespeichert";
		d["Working…"] = "Wird bearbeitet…";
		d["Asking the server"] = "Server wird abgefragt";
		d["None"] = "Keine";
		d["Nothing"] = "Nichts";
		d["Nothing matches"] = "Keine Treffer";
		d["Nothing here yet"] = "Hier ist noch nichts";
		d["No results"] = "Keine Ergebnisse";
		d["No players found"] = "Keine Spieler gefunden";
		d["Previous page"] = "Vorherige Seite";
		d["Next page"] = "Nächste Seite";
		d["Type to filter"] = "Zum Filtern tippen";
		d["Warning"] = "Warnung";
		d["VANISHED"] = "UNSICHTBAR";
		d["Press a key"] = "Taste drücken";
		d["Language set to {0}."] = "Sprache auf {0} gestellt.";
		d["Language reset to server default ({0})."] = "Sprache auf Serverstandard ({0}) zurückgesetzt.";
		d["Current language: {0} ({1}). Supported: {2}."] = "Aktuelle Sprache: {0} ({1}). Unterstützt: {2}.";
		d["{0} of {1}"] = "{0} von {1}";
	}

	static void UiStrings1( Dictionary<string, string> d )
	{
		d["1 day"] = "1 Tag";
		d["2 hours"] = "2 Stunden";
		d["3 days"] = "3 Tage";
		d["30 days"] = "30 Tage";
		d["30 min"] = "30 Min.";
		d["7 days"] = "7 Tage";
		d["A map change is under way"] = "Ein Kartenwechsel läuft bereits";
		d["A player name to try the prefix with."] = "Spielername zum Testen des Präfixes.";
		d["Activity"] = "Aktivität";
		d["Actor: name or Steam ID"] = "Akteur: Name oder Steam-ID";
		d["Add an item, then Enter"] = "Eintrag eingeben, dann Enter";
		d["Add player"] = "Spieler hinzufügen";
		d["Already allowed to this player."] = "Für diesen Spieler bereits erlaubt.";
		d["Already being lifted"] = "Wird bereits aufgehoben";
		d["Already denied to this player."] = "Für diesen Spieler bereits verweigert.";
		d["Amend"] = "Ändern";
		d["An effect script, written in the code editor."] = "Ein Effektskript aus dem Code-Editor.";
		d["Asking for their rank"] = "Rang wird abgefragt";
		d["Backspace: understood"] = "Rücktaste: verstanden";
		d["Balanced defaults for most servers."] = "Ausgewogene Standardwerte für die meisten Server.";
		d["Banned"] = "Gebannt";
		d["Block"] = "Blockieren";
		d["Can't join the server"] = "Kann dem Server nicht beitreten";
		d["Can't use voice chat"] = "Kann den Sprachchat nicht nutzen";
		d["Cancelled"] = "Abgebrochen";
		d["Change it at once"] = "Sofort wechseln";
		d["Change length"] = "Dauer ändern";
		d["Change the length from when it was issued"] = "Dauer ab dem Ausstellungszeitpunkt ändern";
		d["Change the reason"] = "Grund ändern";
		d["Checking..."] = "Wird geprüft...";
		d["Click, then press a key. Escape cancels."] = "Klicken, dann Taste drücken. Escape bricht ab.";
		d["Command failed."] = "Befehl fehlgeschlagen.";
		d["Conflict"] = "Konflikt";
		d["Copies stay on the server; they never travel with the addon."] = "Kopien bleiben auf dem Server und werden nicht mit dem Addon verteilt.";
		d["Couldn't reach sbox.game. Check the connection, then try again."] = "sbox.game konnte nicht erreicht werden. Verbindung prüfen und erneut versuchen.";
		d["Couldn't send request."] = "Anfrage konnte nicht gesendet werden.";
		d["Countdown"] = "Countdown";
		d["Days older than this are deleted at the next daily cleanup."] = "Ältere Tage werden bei der nächsten täglichen Bereinigung gelöscht.";
		d["Default"] = "Standard";
		d["Default ({0})"] = "Standard ({0})";
		d["Default action: what a flag does when its check has none of its own."] = "Standardaktion, wenn eine Prüfung keine eigene festgelegt hat.";
		d["Denied by {0}"] = "Verweigert durch {0}";
		d["Disable all checks when off."] = "Deaktiviert alle Prüfungen, wenn ausgeschaltet.";
		d["Disable all checks."] = "Alle Prüfungen deaktivieren.";
		d["Display language for this admin menu."] = "Anzeigesprache für dieses Admin-Menü.";
		d["Distance"] = "Distanz";
	}

	static void UiStrings2( Dictionary<string, string> d )
	{
		d["Double-click to reset"] = "Doppelklick zum Zurücksetzen";
		d["Each rank's immunity, members and permissions."] = "Immunität, Mitglieder und Berechtigungen jedes Rangs.";
		d["Earlier"] = "Früher";
		d["Effect"] = "Wirkung";
		d["Ending"] = "Läuft ab";
		d["Ends on its own after 30 days."] = "Läuft nach 30 Tagen automatisch ab.";
		d["Ends on its own after a day."] = "Läuft nach einem Tag automatisch ab.";
		d["Ends on its own after a week."] = "Läuft nach einer Woche automatisch ab.";
		d["Ends on its own after an hour."] = "Läuft nach einer Stunde automatisch ab.";
		d["Every permission the server knows."] = "Alle dem Server bekannten Berechtigungen.";
		d["Everyone"] = "Alle";
		d["Everyone on the server reloads into this map."] = "Alle Spieler auf dem Server laden diese Karte neu.";
		d["Everyone on the server reloads, and the map starts over."] = "Alle Spieler laden neu und die Karte beginnt von vorn.";
		d["Everyone without a rank is a player: give a rank from that rank's members."] = "Alle ohne Rang sind Spieler: Weise einen Rang über dessen Mitgliederliste zu.";
		d["Exemptions"] = "Ausnahmen";
		d["Favourite"] = "Favorisieren";
		d["Find a permission to give or deny"] = "Berechtigung zum Erlauben oder Verweigern suchen";
		d["Flags are recorded and staff alerted; nothing is done to anyone."] = "Treffer werden protokolliert und das Team benachrichtigt; es erfolgt keine Maßnahme.";
		d["From {0}"] = "Von {0}";
		d["Game lent by"] = "Spiel geteilt von";
		d["Give it permissions and members once it exists."] = "Nach dem Erstellen kannst du Berechtigungen und Mitglieder vergeben.";
		d["High limits: only blatant abuse is flagged."] = "Hohe Grenzwerte: nur offensichtlicher Missbrauch wird gemeldet.";
		d["Hit"] = "Treffer";
		d["Hits claimed"] = "Gemeldete Treffer";
		d["Hold key to peek"] = "Taste halten zum Spähen";
		d["Hold the menu key to keep the menu open until released."] = "Menütaste gedrückt halten, bis sie losgelassen wird.";
		d["ID"] = "ID";
		d["IP"] = "IP";
		d["IP ban"] = "IP-Bann";
		d["IP ban permanently"] = "IP dauerhaft bannen";
		d["IP ban: also keeps out players joining from their network address."] = "IP-Bann: sperrt auch Spieler von derselben Netzwerkadresse aus.";
		d["Immunity, inheritance and length limits."] = "Immunität, Vererbung und Dauerlimits.";
		d["Intent only"] = "Nur Absicht";
		d["Invalid"] = "Ungültig";
		d["Keep for"] = "Aufbewahren für";
		d["Kept on the server"] = "Auf dem Server gespeichert";
		d["Keys this rank allows or denies, itself or through the ranks it inherits."] = "Rechte, die dieser Rang direkt oder geerbt erlaubt oder verweigert.";
		d["Last known"] = "Zuletzt bekannt";
		d["Leave out"] = "Weglassen";
		d["Left"] = "Verlassen";
		d["Loading checks..."] = "Prüfungen werden geladen...";
		d["Loading evidence..."] = "Beweise werden geladen...";
		d["Loading maps"] = "Karten werden geladen";
		d["Loading rank..."] = "Rang wird geladen...";
		d["Loading..."] = "Wird geladen...";
		d["Local preferences for this menu."] = "Lokale Einstellungen für dieses Menü.";
	}

	static void UiStrings3( Dictionary<string, string> d )
	{
		d["Lock player movement while the menu is open."] = "Spielerbewegung sperren, solange das Menü geöffnet ist.";
		d["Log only"] = "Nur protokollieren";
		d["Low limits and lasting strikes: more flags, more false alarms."] = "Niedrige Grenzwerte und dauerhafte Verwarnungen: mehr Treffer, mehr Fehlalarme.";
		d["Lowercase letters, digits, - or _; it can't change later."] = "Kleinbuchstaben, Ziffern, - oder _; später nicht änderbar.";
		d["Lowercase, e.g. trusted or senior-mod"] = "Kleinschreibung, z. B. trusted oder senior-mod";
		d["Make and edit prefixes"] = "Präfixe erstellen und bearbeiten";
		d["Maps isn't running on the server."] = "Das Kartenmodul läuft auf dem Server nicht.";
		d["Name, e.g. weekend"] = "Name, z. B. weekend";
		d["Needs attention"] = "Erfordert Aufmerksamkeit";
		d["New length (30m, 2h, 7d, perm)"] = "Neue Dauer (30m, 2h, 7d, perm)";
		d["New reason"] = "Neuer Grund";
		d["No active issues"] = "Keine aktiven Probleme";
		d["No address known."] = "Keine Adresse bekannt.";
		d["No answer from the server yet."] = "Noch keine Antwort vom Server.";
		d["No favourite maps yet."] = "Noch keine Lieblingskarten.";
		d["No maps loaded yet."] = "Noch keine Karten geladen.";
		d["No maps match."] = "Keine passenden Karten.";
		d["No matches for \"{0}\""] = "Keine Treffer für „{0}“";
		d["No modules match \"{0}\""] = "Keine Module für „{0}“ gefunden";
		d["No movement was recorded"] = "Keine Bewegung aufgezeichnet";
		d["No name known"] = "Kein Name bekannt";
		d["No one is banned."] = "Niemand ist gebannt.";
		d["No one is gagged."] = "Niemand ist stummgeschaltet.";
		d["No permissions match"] = "Keine passenden Berechtigungen";
		d["No rank"] = "Kein Rang";
		d["No ranks"] = "Keine Ränge";
		d["Nobody has a rank or permissions of their own yet"] = "Niemand hat bisher einen Rang oder eigene Berechtigungen";
		d["Nobody has this rank yet"] = "Niemand hat diesen Rang bisher";
		d["Nobody matches \"{0}\""] = "Niemand passt zu „{0}“";
		d["None yet"] = "Noch keine";
		d["Not found"] = "Nicht gefunden";
		d["Not saved"] = "Nicht gespeichert";
		d["Not set"] = "Nicht festgelegt";
		d["Note"] = "Notiz";
		d["Nothing given to this player directly: their rank decides. Find a permission above to give or deny it."] = "Diesem Spieler wurden keine direkten Rechte zugewiesen: Sein Rang entscheidet. Suche oben nach einer Berechtigung.";
		d["Nothing is set for this player."] = "Für diesen Spieler ist nichts festgelegt.";
		d["Nothing is set on this rank for it."] = "Für diesen Rang ist hierzu nichts festgelegt.";
		d["Nothing logged yet."] = "Noch nichts protokolliert.";
		d["Nothing matches these filters."] = "Nichts entspricht diesen Filtern.";
		d["Nothing to list."] = "Nichts zum Auflisten.";
		d["Nothing yet. You see only your own actions."] = "Noch nichts. Du siehst nur deine eigenen Aktionen.";
		d["Now"] = "Jetzt";
		d["Only staff with admin.players.ip see this."] = "Nur für Teammitglieder mit admin.players.ip sichtbar.";
		d["Open a player online, or paste a Steam ID"] = "Online-Spieler öffnen oder Steam-ID einfügen";
		d["Open {0}"] = "{0} öffnen";
		d["Palette"] = "Palette";
	}

	static void UiStrings4( Dictionary<string, string> d )
	{
		d["Permission"] = "Berechtigung";
		d["Permissions given to one player directly."] = "Berechtigungen, die einem einzelnen Spieler direkt gegeben wurden.";
		d["Pick a map to see it here."] = "Wähle eine Karte aus, um sie hier zu sehen.";
		d["Pick a member first."] = "Wähle zuerst ein Mitglied aus.";
		d["Pick a permission first."] = "Wähle zuerst eine Berechtigung aus.";
		d["Pick a player first."] = "Wähle zuerst einen Spieler aus.";
		d["Pin: keep it on screen while the menu is closed"] = "Anheften: Bei geschlossenem Menü sichtbar lassen";
		d["Pitch"] = "Neigung";
		d["Player: name or Steam ID"] = "Spieler: Name oder Steam-ID";
		d["Players aren't told why they were stopped, kicked or banned."] = "Spieler erfahren nicht, warum sie blockiert, gekickt oder gebannt wurden.";
		d["Players who left lately: ban, warn or note them by Steam ID"] = "Kürzlich verlassene Spieler: per Steam-ID bannen, verwarnen oder notieren";
		d["Players' own prefixes"] = "Eigene Präfixe der Spieler";
		d["Pop out: this section in its own window"] = "Abdocken: diesen Bereich in eigenem Fenster öffnen";
		d["Prefix"] = "Präfix";
		d["Preparing"] = "Wird vorbereitet";
		d["Press Ctrl+C to copy"] = "Zum Kopieren Strg+C drücken";
		d["Problems"] = "Probleme";
		d["Puts back every CAnticheat setting saved under this name (Undo restores the current ones)."] = "Stellt alle unter diesem Namen gespeicherten CAnticheat-Einstellungen wieder her (Rückgängig stellt aktuelle wieder her).";
		d["Rank ends"] = "Rang endet";
		d["Rank's prefix"] = "Präfix des Rangs";
		d["Reason: they see it, and it stays in their history"] = "Grund: Der Spieler sieht ihn und er bleibt im Verlauf";
		d["Reasons you use are kept here (the last 8)."] = "Die letzten 8 verwendeten Gründe werden hier gespeichert.";
		d["Reset {0}"] = "{0} zurücksetzen";
		d["Retention"] = "Aufbewahrung";
		d["Revoked"] = "Widerrufen";
		d["Rising now"] = "Gerade im Trend";
		d["Saves every CAnticheat setting under this name in the server's data folder."] = "Speichert alle CAnticheat-Einstellungen unter diesem Namen im Server-Datenordner.";
		d["Saving..."] = "Wird gespeichert...";
		d["Screenshot"] = "Screenshot";
		d["Screenshot captured"] = "Screenshot aufgenommen";
		d["Screenshot: capture failed"] = "Screenshot: Aufnahme fehlgeschlagen";
		d["Screenshot: no answer"] = "Screenshot: keine Antwort";
		d["Screenshot: no longer kept"] = "Screenshot: nicht mehr gespeichert";
		d["Screenshot: player left first"] = "Screenshot: Spieler vorher gegangen";
		d["Screenshot: waiting for player's game…"] = "Screenshot: Warte auf Spiel des Spielers…";
		d["Search by name or Steam ID (Ctrl+F). A full Steam ID opens that player, online or not."] = "Nach Name oder Steam-ID suchen (Strg+F). Eine vollständige Steam-ID öffnet den Spieler, ob online oder offline.";
		d["Search name, Steam ID, ID, reason or issuer"] = "Name, Steam-ID, ID, Grund oder Aussteller suchen";
		d["Search these players"] = "Diese Spieler durchsuchen";
		d["Searching…"] = "Suche…";
		d["Section"] = "Bereich";
		d["Sections"] = "Bereiche";
		d["Server default ({0})"] = "Serverstandard ({0})";
		d["Settings differ from every preset; pick one to put them all back."] = "Einstellungen weichen von allen Voreinstellungen ab; wähle eine zum Zurücksetzen.";
		d["Shown on the body tag's type line and in lists."] = "Wird auf dem Namensschild und in Listen angezeigt.";
		d["Shows whether a player has a permission, and which rank or entry decides it."] = "Zeigt, ob ein Spieler eine Berechtigung hat und welcher Rang oder Eintrag entscheidet.";
		d["Start with / to run a command: /kick, /ban …"] = "Mit / beginnen, um einen Befehl auszuführen: /kick, /ban …";
	}

	static void UiStrings5( Dictionary<string, string> d )
	{
		d["Storage warning"] = "Speicherwarnung";
		d["Strikes, alerts, exemptions, export and import."] = "Verwarnungen, Alarme, Ausnahmen, Export und Import.";
		d["Tap to open or close the menu. Function keys are reserved by the game."] = "Tippen zum Öffnen oder Schließen. Funktionstasten sind vom Spiel belegt.";
		d["Target: name or Steam ID"] = "Ziel: Name oder Steam-ID";
		d["Template"] = "Vorlage";
		d["That command is empty or too long."] = "Dieser Befehl ist leer oder zu lang.";
		d["The last maps the server loaded"] = "Die zuletzt vom Server geladenen Karten";
		d["The latest published first"] = "Neueste zuerst";
		d["The most played first"] = "Meistgespielte zuerst";
		d["The server couldn't send this list."] = "Der Server konnte diese Liste nicht senden.";
		d["The server refused it."] = "Der Server hat es abgelehnt.";
		d["The server's favourite maps"] = "Die Lieblingskarten des Servers";
		d["The text before the name, such as [VIP]."] = "Text vor dem Namen, z. B. [VIP].";
		d["This is the first page"] = "Dies ist die erste Seite";
		d["This is the last page"] = "Dies ist die letzte Seite";
		d["This rank already allows it."] = "Dieser Rang erlaubt dies bereits.";
		d["This rank already denies it."] = "Dieser Rang verweigert dies bereits.";
		d["This rank grants nothing yet: show All to allow one"] = "Dieser Rang gewährt noch nichts: Wähle „Alle“, um etwas zu erlauben";
		d["Unban"] = "Entbannen";
		d["Unfavourite"] = "Aus Favoriten entfernen";
		d["Unknown"] = "Unbekannt";
		d["Unsupported"] = "Nicht unterstützt";
		d["Until someone takes it away."] = "Bis es jemand entfernt.";
		d["Up to 16 colours like #ff3333, separated by commas; effects read them as palette[0], palette[1]…"] = "Bis zu 16 Farben wie #ff3333, durch Kommas getrennt; Effekte lesen sie als palette[0], palette[1]…";
		d["Use simple fades instead of slide animations."] = "Einfaches Einblenden statt Gleitanimationen verwenden.";
		d["Version {0}, by {1} ({2})"] = "Version {0}, von {1} ({2})";
		d["What happened"] = "Was geschah";
		d["What this rank may do."] = "Was dieser Rang darf.";
		d["Where the tag and the name go: %prefix% %name%."] = "Position von Tag und Name: %prefix% %name%.";
		d["Whether a player has a permission, and why."] = "Ob ein Spieler eine Berechtigung hat und warum.";
		d["Which rank wears which prefix"] = "Welcher Rang welches Präfix trägt";
		d["Who holds this rank, and until when."] = "Wer diesen Rang hat und bis wann.";
		d["Writes the entries as JSON to the server's data folder (superuser/exports)."] = "Schreibt die Einträge als JSON in den Server-Datenordner (superuser/exports).";
		d["Yaw"] = "Gieren";
		d["Your own"] = "Eigene";
		d["and {0} more"] = "und {0} weitere";
		d["just now"] = "gerade eben";
		d["never"] = "nie";
		d["reported by"] = "gemeldet von";
		d["sbox.game's maps"] = "Karten von sbox.game";
		d["temporary"] = "temporär";
		d["{0} (current)"] = "{0} (aktuell)";
		d["{0} and {1} more"] = "{0} und {1} weitere";
		d["{0} is in its own window."] = "{0} ist in einem eigenen Fenster geöffnet.";
		d["↑ ↓ to choose, Enter to pick, Esc to close"] = "↑ ↓ zum Wählen, Enter zum Auswählen, Esc zum Schließen";
	}

	static void UiStrings6( Dictionary<string, string> d )
	{
		d["1 flag in 24 h"] = "1 Meldung in 24 Std.";
		d["{0} flags in 24 h"] = "{0} Meldungen in 24 Std.";
		d["Loading a preset needs admin.settings.presets."] = "Zum Laden einer Vorlage wird admin.settings.presets benötigt.";
		d["{0} min ago"] = "vor {0} Min.";
		d["{0} h ago"] = "vor {0} Std.";
		d["{0} d ago"] = "vor {0} T.";
		d["Catches cheating and abuse with checks you tune, and keeps the evidence."] = "Erkennt Cheats und Missbrauch mit anpassbaren Prüfungen und speichert Beweise.";
		d["Speeds, health, damage, weapons, tools, spawning and game speed per rank; protects higher ranks."] = "Geschwindigkeit, Gesundheit, Schaden, Waffen, Werkzeuge, Spawnen und Spieltempo pro Rang; schützt höhere Ränge.";
		d["Translates the admin menu into 8 languages (English, Russian, Brazilian Portuguese, Simplified Chinese, German, French, Japanese, and Korean)."] = "Übersetzt das Admin-Menü in 8 Sprachen (Englisch, Russisch, Brasilianisches Portugiesisch, Chinesisch vereinfacht, Deutsch, Französisch, Japanisch und Koreanisch).";
		d["Browse sbox.game's maps, keep favourites, see recent maps, and change the map with a countdown."] = "Karten auf sbox.game durchsuchen, Favoriten speichern, letzte Karten anzeigen und per Countdown wechseln.";
		d["Slay, freeze, jail, teleport, spectate, god, health, cleanup, map change, server lock, announcements and scheduled actions."] = "Töten, Einfrieren, Gefängnis, Teleportieren, Zuschauen, Gottmodus, Gesundheit, Aufräumen, Kartenwechsel, Serversperre, Ankündigungen und geplante Aktionen.";
		d["Staff-set prefixes before names on the scoreboard, nameplates and a body tag, with animated effects."] = "Vom Team gesetzte Präfixe vor Namen in der Punktetafel, auf Namensschildern und am Körper mit animierten Effekten.";
		d["Only owners, their buddies and higher ranks may move, tool, damage or remove a prop."] = "Nur Besitzer, ihre Freunde und höhere Ränge dürfen Props bewegen, bearbeiten, beschädigen oder entfernen.";
	}
}
