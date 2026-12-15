/// <summary>French (fr) translations for the Superuser admin menu, loaded on demand.</summary>
public static class SuperuserLocaleFr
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
		d["Home"] = "Accueil";
		d["Players"] = "Joueurs";
		d["Bans"] = "Bannissements";
		d["Commands"] = "Commandes";
		d["Settings"] = "Paramètres";
		d["Ranks"] = "Grades";
		d["Logs"] = "Journaux";
		d["Modules"] = "Modules";
		d["Maps"] = "Cartes";
		d["Prefixes"] = "Préfixes";
		d["CAnticheat"] = "CAnticheat";
		d["Search"] = "Rechercher";
		d["Search sections, players, commands and settings"] = "Rechercher sections, joueurs, commandes et paramètres";
		d["Go to a section, player, command or setting"] = "Aller vers une section, un joueur, une commande ou un paramètre";
		d["In its own window: click to bring it to the front"] = "Dans sa propre fenêtre : cliquez pour la mettre au premier plan";
		d["Bring it back here"] = "Ramener ici";
		d["This section is already in its own window."] = "Cette section est déjà ouverte dans sa propre fenêtre.";
		d["This section stopped working"] = "Cette section ne répond plus";
	}

	static void Actions( Dictionary<string, string> d )
	{
		d["Save"] = "Enregistrer";
		d["Cancel"] = "Annuler";
		d["Close"] = "Fermer";
		d["Delete"] = "Supprimer";
		d["Remove"] = "Retirer";
		d["Add"] = "Ajouter";
		d["Reset"] = "Réinitialiser";
		d["Revert"] = "Rétablir";
		d["Retry"] = "Réessayer";
		d["Undo"] = "Annuler l'action";
		d["Redo"] = "Répéter";
		d["Open"] = "Ouvrir";
		d["Copy"] = "Copier";
		d["Clear"] = "Effacer";
		d["Clear filters"] = "Effacer les filtres";
		d["Export"] = "Exporter";
		d["Import"] = "Importer";
		d["Refresh"] = "Actualiser";
		d["Pin"] = "Épingler";
		d["Unpin"] = "Détacher";
		d["Maximise"] = "Agrandir";
		d["Minimise"] = "Réduire";
		d["Restore"] = "Restaurer";
		d["Show it"] = "Afficher";
	}

	static void Home( Dictionary<string, string> d )
	{
		d["Server"] = "Serveur";
		d["Map"] = "Carte";
		d["Uptime"] = "Disponibilité";
		d["Staff online"] = "Staff en ligne";
		d["Needs you"] = "À traiter";
		d["Nothing needs you right now"] = "Rien ne demande votre attention";
		d["Open reports"] = "Signalements ouverts";
		d["Open reports ({0})"] = "Signalements ouverts ({0})";
		d["Handle"] = "Traiter";
		d["Dismiss"] = "Ignorer";
		d["Recent activity"] = "Activité récente";
		d["All activity"] = "Toute l'activité";
		d["No staff actions yet"] = "Aucune action du staff pour le moment";
		d["Waiting for the server"] = "En attente du serveur";
		d["Unnamed server"] = "Serveur sans nom";
		d["Open player profile"] = "Ouvrir le profil du joueur";
		d["Handled report #{0}"] = "Signalement #{0} traité";
		d["Dismissed report #{0}"] = "Signalement #{0} ignoré";
		d["Workshop map {0}"] = "Carte Workshop {0}";
	}

	static void Players( Dictionary<string, string> d )
	{
		d["Online"] = "En ligne";
		d["Recently left"] = "Partis récemment";
		d["Name"] = "Nom";
		d["Rank"] = "Grade";
		d["Ping"] = "Ping";
		d["State"] = "État";
		d["Playtime"] = "Temps de jeu";
		d["Steam ID"] = "Steam ID";
		d["Player"] = "Joueur";
		d["Players on the server now"] = "Joueurs actuellement sur le serveur";
		d["Nobody is online"] = "Personne n'est en ligne";
		d["Nobody left lately"] = "Personne n'est parti récemment";
		d["Open profile"] = "Ouvrir le profil";
		d["Back to the players"] = "Retour aux joueurs";
		d["Copy name"] = "Copier le nom";
		d["Copy Steam ID"] = "Copier le Steam ID";
		d["Kick"] = "Expulser";
		d["Ban"] = "Bannir";
		d["Gag"] = "Rendre muet";
		d["Warn"] = "Avertir";
		d["Ban permanently"] = "Bannir définitivement";
		d["Reason"] = "Raison";
		d["Recent reasons"] = "Raisons récentes";
		d["Add note"] = "Ajouter une note";
		d["Notes"] = "Notes";
		d["Warnings"] = "Avertissements";
		d["History"] = "Historique";
		d["Moderation"] = "Modération";
	}

	static void PlayersProfile( Dictionary<string, string> d )
	{
		d["Connection"] = "Connexion";
		d["First seen"] = "Première visite";
		d["Last seen"] = "Dernière visite";
		d["Sessions"] = "Sessions";
		d["Earlier names"] = "Anciens noms";
		d["Linked accounts"] = "Comptes liés";
		d["Ban-evasion score"] = "Score de contournement";
		d["Anticheat flags"] = "Alertes anticheat";
		d["In force"] = "Actif";
		d["Expired"] = "Expiré";
		d["Lifted"] = "Levé";
		d["Never seen here"] = "Jamais vu ici";
		d["No actions"] = "Aucune action";
		d["No ban or gag in force."] = "Aucun bannissement ni muet actif.";
		d["No flags."] = "Aucune alerte.";
		d["No linked accounts."] = "Aucun compte lié.";
		d["No notes."] = "Aucune note.";
		d["Nothing on record."] = "Aucun antécédent.";
		d["You can't act on this player"] = "Vous ne pouvez pas agir sur ce joueur";
		d["Loading player"] = "Chargement du joueur";
		d["Unknown player"] = "Joueur inconnu";
	}

	static void Bans( Dictionary<string, string> d )
	{
		d["Bans and gags"] = "Bannissements et muets";
		d["Gags"] = "Muets";
		d["All"] = "Tous";
		d["Kind"] = "Type";
		d["By"] = "Par";
		d["When"] = "Quand";
		d["Length"] = "Durée";
		d["Time left"] = "Temps restant";
		d["Permanent"] = "Permanent";
		d["Never ends"] = "Sans fin";
		d["Lift"] = "Lever";
		d["Lift ban"] = "Débannir";
		d["Ungag"] = "Rendre la voix";
		d["Lifting…"] = "Levée en cours…";
		d["Reason (optional)"] = "Raison (facultative)";
		d["Open player"] = "Ouvrir le joueur";
		d["Show in logs"] = "Voir dans les journaux";
		d["Search name, Steam ID, reason or issuer"] = "Rechercher par nom, Steam ID, raison ou auteur";
		d["No bans or gags match."] = "Aucun bannissement ou muet correspondant.";
		d["No one is banned or gagged."] = "Personne n'est banni ni rendu muet.";
		d["You can't see bans or gags."] = "Vous ne pouvez pas consulter les bannissements ni les muets.";
	}

	static void Commands( Dictionary<string, string> d )
	{
		d["Type a command"] = "Saisir une commande";
		d["Type a command; Enter runs it"] = "Saisissez une commande ; Entrée pour exécuter";
		d["Tab completes   Enter runs   Esc closes"] = "Tab complète   Entrée exécute   Échap ferme";
		d["Search commands"] = "Rechercher des commandes";
		d["Pick a command on the left."] = "Choisissez une commande à gauche.";
		d["No command matches."] = "Aucune commande ne correspond.";
		d["No commands you can run."] = "Aucune commande disponible.";
		d["No command starts like that."] = "Aucune commande ne commence ainsi.";
		d["Command bar key"] = "Touche de la barre de commandes";
		d["Optional"] = "Facultatif";
		d["For good"] = "Définitif";
		d["Any text"] = "Texte libre";
		d["A number"] = "Un nombre";
		d["A whole number"] = "Un entier";
		d["Name or Steam ID"] = "Nom ou Steam ID";
		d["Running…"] = "Exécution…";
		d["Done."] = "Terminé.";
		d["Undone."] = "Annulé.";
		d["It didn't work."] = "L'action a échoué.";
	}

	static void Settings( Dictionary<string, string> d )
	{
		d["Menu"] = "Menu";
		d["Yours alone: kept on this machine."] = "Personnels : enregistrés sur cette machine.";
		d["Menu key"] = "Touche du menu";
		d["Tap it to open or close the menu. Function keys belong to the game."] = "Appuyez pour ouvrir ou fermer le menu. Les touches F1–F12 sont réservées au jeu.";
		d["Hold the key to peek"] = "Maintenir pour consulter";
		d["Holding the menu key opens the menu until you let go."] = "Maintenir la touche ouvre le menu jusqu'au relâchement.";
		d["Freeze movement while open"] = "Bloquer le mouvement quand ouvert";
		d["Off: you can still walk with the menu open."] = "Désactivé : vous pouvez marcher avec le menu ouvert.";
		d["Reduce motion"] = "Réduire les animations";
		d["Fades instead of movement; no glows or counting."] = "Fondus à la place des déplacements ; sans lueurs ni compteurs animés.";
		d["Search settings"] = "Rechercher des paramètres";
		d["Expand all"] = "Tout déplier";
		d["Collapse all"] = "Tout replier";
		d["Reset all changed settings in this category, including those hidden by search?"] = "Réinitialiser tous les paramètres modifiés de cette catégorie, même ceux masqués par la recherche ?";
		d["Language"] = "Langue";
		d["Default language"] = "Langue par défaut";
		d["Menu language for admins who have not picked their own."] = "Langue du menu pour les admins n'ayant pas choisi la leur.";
		d["Audit"] = "Audit";
		d["Days of audit log kept"] = "Conservation du journal d'audit (jours)";
		d["Ban evasion"] = "Contournement de bannissement";
		d["Days identities are kept"] = "Conservation des identités (jours)";
		d["Alert staff from score"] = "Alerter le staff à partir du score";
		d["Kick from score"] = "Expulser à partir du score";
		d["Join alerts"] = "Alertes de connexion";
		d["Alert staff about returning offenders"] = "Prévenir le staff des récidivistes";
		d["Look back days"] = "Fenêtre d'historique (jours)";
		d["How to appeal a ban"] = "Procédure de contestation de bannissement";
	}

	static void Ranks( Dictionary<string, string> d )
	{
		d["New rank"] = "Nouveau grade";
		d["Create rank"] = "Créer un grade";
		d["Delete rank"] = "Supprimer le grade";
		d["Give rank"] = "Attribuer un grade";
		d["Change rank"] = "Changer de grade";
		d["Remove from rank"] = "Retirer du grade";
		d["Immunity"] = "Immunité";
		d["Inherits"] = "Hérite de";
		d["Inherit a rank"] = "Hériter d'un grade";
		d["Members"] = "Membres";
		d["Permissions"] = "Permissions";
		d["Limits"] = "Limites";
		d["Direct"] = "Directes";
		d["Check access"] = "Vérifier l'accès";
		d["Allow"] = "Autoriser";
		d["Allowed"] = "Autorisé";
		d["Deny"] = "Refuser";
		d["Denied"] = "Refusé";
		d["Granted"] = "Accordée";
		d["Not granted"] = "Non accordée";
		d["No limit"] = "Aucune limite";
		d["Longest ban"] = "Bannissement maximal";
		d["Longest gag"] = "Muet maximal";
		d["Search members"] = "Rechercher des membres";
		d["Search permissions"] = "Rechercher des permissions";
	}

	static void Logs( Dictionary<string, string> d )
	{
		d["Audit log"] = "Journal d'audit";
		d["Connections"] = "Connexions";
		d["Kills"] = "Éliminations";
		d["Spawns"] = "Apparitions";
		d["Tools"] = "Outils";
		d["Actor"] = "Auteur";
		d["Target"] = "Cible";
		d["Command"] = "Commande";
		d["Outcome"] = "Issue";
		d["Details"] = "Détails";
		d["Range"] = "Période";
		d["Time (UTC)"] = "Heure (UTC)";
		d["Any command"] = "Toute commande";
		d["Any outcome"] = "Toute issue";
		d["Last 24 hours"] = "Dernières 24 heures";
		d["Last 7 days"] = "7 derniers jours";
		d["Last 30 days"] = "30 derniers jours";
		d["Everything kept"] = "Tout l'historique";
		d["Success"] = "Réussi";
		d["Failed"] = "Échoué";
		d["Refused"] = "Refusé";
		d["No change"] = "Aucun changement";
		d["Retention and export"] = "Rétention et exportation";
	}

	static void Modules( Dictionary<string, string> d )
	{
		d["Module"] = "Module";
		d["Source"] = "Source";
		d["Version"] = "Version";
		d["Author"] = "Auteur";
		d["Added"] = "Ajoute";
		d["Bundled"] = "Intégré";
		d["Workshop"] = "Workshop";
		d["Running"] = "Actif";
		d["On"] = "Activé";
		d["Off"] = "Désactivé";
		d["Not installed"] = "Non installé";
		d["Needs"] = "Requiert";
		d["Needed by"] = "Requis par";
		d["Documentation"] = "Documentation";
		d["Read its guide"] = "Lire le guide";
		d["Back to all modules"] = "Retour à tous les modules";
		d["Search modules"] = "Rechercher des modules";
		d["No modules are installed"] = "Aucun module installé";
	}

	static void CAnticheat( Dictionary<string, string> d )
	{
		d["Check"] = "Contrôle";
		d["Flags 24h"] = "Alertes 24h";
		d["Last flag"] = "Dernière alerte";
		d["Recent flags"] = "Alertes récentes";
		d["No flags yet"] = "Aucune alerte pour le moment";
		d["Evidence"] = "Preuves";
		d["Options"] = "Options";
		d["CAnticheat options"] = "Options de CAnticheat";
		d["Sensitivity"] = "Sensibilité";
		d["Lenient"] = "Souple";
		d["Standard"] = "Standard";
		d["Strict"] = "Stricte";
		d["Custom"] = "Personnalisée";
		d["Action"] = "Sanction";
		d["Strikes"] = "Infractions";
		d["Dry run"] = "Mode simulation";
		d["Silent"] = "Silencieux";
		d["Alerts"] = "Alertes";
		d["Advanced"] = "Avancé";
		d["Screenshots"] = "Captures d'écran";
		d["Open screenshot"] = "Ouvrir la capture";
		d["Export and import"] = "Exporter et importer";
		d["Last 30 seconds"] = "30 dernières secondes";
		d["Every check rests (CAnticheat off)."] = "Tous les contrôles sont en veille (CAnticheat désactivé).";
	}

	static void CAnticheatChecks( Dictionary<string, string> d )
	{
		d["Aimbot"] = "Aimbot";
		d["pSilent"] = "pSilent";
		d["Silent aim"] = "Silent aim";
		d["Triggerbot"] = "Triggerbot";
		d["ESP / wallhack"] = "ESP / wallhack";
		d["Ammo"] = "Munitions";
		d["Impossible angles"] = "Angles impossibles";
		d["Bait player"] = "Joueur leurre";
		d["Floods"] = "Surcharge de requêtes";
		d["Heartbeat"] = "Signal client";
		d["Honeypots"] = "Pots de miel";
		d["Join floods"] = "Connexions en rafale";
		d["Lag blame"] = "Source de lag";
		d["Names"] = "Noms";
		d["Shot validation"] = "Validation des tirs";
		d["No spread"] = "Sans dispersion";
		d["Visual tampering"] = "Altération visuelle";
		d["Air jump"] = "Saut en l'air";
		d["Cameras"] = "Caméras";
		d["Prop driving"] = "Conduite de props";
		d["Fake lag"] = "Faux lag";
		d["Fly and noclip"] = "Vol et noclip";
		d["Physgun and carry"] = "Physgun et portage";
		d["Ownership"] = "Propriété des objets";
		d["Prop kills"] = "Prop kill";
		d["Spawn and dupe guard"] = "Protection spawn et dupes";
		d["Speed"] = "Vitesse";
		d["Prop surf"] = "Prop surf";
		d["Teleport"] = "Téléportation";
		d["Throw speed"] = "Vitesse de lancer";
		d["Out of world"] = "Hors limites";
	}

	static void PrefixesAndMaps( Dictionary<string, string> d )
	{
		d["New prefix"] = "Nouveau préfixe";
		d["No prefix"] = "Aucun préfixe";
		d["Tag"] = "Étiquette";
		d["Tag effect"] = "Effet de l'étiquette";
		d["Name effect"] = "Effet du nom";
		d["Effects"] = "Effets";
		d["Presets"] = "Préréglages";
		d["Preview as"] = "Aperçu pour";
		d["Custom code"] = "Code personnalisé";
		d["Edit the code"] = "Modifier le code";
		d["Body tag"] = "Badge sur le torse";
		d["Display"] = "Affichage";
		d["Playing now"] = "En cours";
		d["Change map"] = "Changer de carte";
		d["Change the map?"] = "Changer la carte ?";
		d["Restart"] = "Redémarrer";
		d["Restart the map?"] = "Redémarrer la carte ?";
		d["Browse"] = "Parcourir";
		d["Favourites"] = "Favoris";
		d["Recent"] = "Récentes";
		d["Popular"] = "Populaires";
		d["Trending"] = "Tendances";
		d["Newest"] = "Nouveautés";
		d["Search sbox.game's maps"] = "Rechercher des cartes sur sbox.game";
	}

	static void Common( Dictionary<string, string> d )
	{
		d["Loading"] = "Chargement";
		d["Loading…"] = "Chargement…";
		d["Saving"] = "Enregistrement";
		d["Saved"] = "Enregistré";
		d["Working…"] = "En cours…";
		d["Asking the server"] = "Interrogation du serveur";
		d["None"] = "Aucun";
		d["Nothing"] = "Rien";
		d["Nothing matches"] = "Aucun résultat";
		d["Nothing here yet"] = "Rien ici pour le moment";
		d["No results"] = "Aucun résultat";
		d["No players found"] = "Aucun joueur trouvé";
		d["Previous page"] = "Page précédente";
		d["Next page"] = "Page suivante";
		d["Type to filter"] = "Tapez pour filtrer";
		d["Warning"] = "Avertissement";
		d["VANISHED"] = "INVISIBLE";
		d["Press a key"] = "Appuyez sur une touche";
		d["Language set to {0}."] = "Langue définie sur {0}.";
		d["Language reset to server default ({0})."] = "Langue rétablie sur la valeur du serveur ({0}).";
		d["Current language: {0} ({1}). Supported: {2}."] = "Langue actuelle : {0} ({1}). Disponibles : {2}.";
		d["{0} of {1}"] = "{0} sur {1}";
	}

	static void UiStrings1( Dictionary<string, string> d )
	{
		d["1 day"] = "1 jour";
		d["2 hours"] = "2 heures";
		d["3 days"] = "3 jours";
		d["30 days"] = "30 jours";
		d["30 min"] = "30 min";
		d["7 days"] = "7 jours";
		d["A map change is under way"] = "Un changement de carte est en cours";
		d["A player name to try the prefix with."] = "Nom de joueur pour tester le préfixe.";
		d["Activity"] = "Activité";
		d["Actor: name or Steam ID"] = "Auteur : nom ou Steam ID";
		d["Add an item, then Enter"] = "Ajoutez un élément, puis Entrée";
		d["Add player"] = "Ajouter un joueur";
		d["Already allowed to this player."] = "Déjà autorisé pour ce joueur.";
		d["Already being lifted"] = "Déjà en cours de levée";
		d["Already denied to this player."] = "Déjà refusé pour ce joueur.";
		d["Amend"] = "Modifier";
		d["An effect script, written in the code editor."] = "Un script d'effet écrit dans l'éditeur de code.";
		d["Asking for their rank"] = "Récupération du rang";
		d["Backspace: understood"] = "Retour arrière : compris";
		d["Balanced defaults for most servers."] = "Valeurs équilibrées pour la plupart des serveurs.";
		d["Banned"] = "Banni";
		d["Block"] = "Bloquer";
		d["Can't join the server"] = "Ne peut pas rejoindre le serveur";
		d["Can't use voice chat"] = "Ne peut pas utiliser le chat vocal";
		d["Cancelled"] = "Annulé";
		d["Change it at once"] = "Changer immédiatement";
		d["Change length"] = "Modifier la durée";
		d["Change the length from when it was issued"] = "Modifier la durée depuis la date d'émission";
		d["Change the reason"] = "Modifier la raison";
		d["Checking..."] = "Vérification...";
		d["Click, then press a key. Escape cancels."] = "Cliquez puis appuyez sur une touche. Échap annule.";
		d["Command failed."] = "Échec de la commande.";
		d["Conflict"] = "Conflit";
		d["Copies stay on the server; they never travel with the addon."] = "Les copies restent sur le serveur et ne voyagent pas avec l'addon.";
		d["Couldn't reach sbox.game. Check the connection, then try again."] = "Impossible de joindre sbox.game. Vérifiez la connexion et réessayez.";
		d["Couldn't send request."] = "Impossible d'envoyer la requête.";
		d["Countdown"] = "Compte à rebours";
		d["Days older than this are deleted at the next daily cleanup."] = "Les jours plus anciens sont supprimés lors du prochain nettoyage quotidien.";
		d["Default"] = "Par défaut";
		d["Default ({0})"] = "Par défaut ({0})";
		d["Default action: what a flag does when its check has none of its own."] = "Action par défaut lorsqu'une vérification n'en définit pas.";
		d["Denied by {0}"] = "Refusé par {0}";
		d["Disable all checks when off."] = "Désactive toutes les vérifications lorsque désactivé.";
		d["Disable all checks."] = "Désactiver toutes les vérifications.";
		d["Display language for this admin menu."] = "Langue d'affichage de ce menu d'administration.";
		d["Distance"] = "Distance";
	}

	static void UiStrings2( Dictionary<string, string> d )
	{
		d["Double-click to reset"] = "Double-cliquez pour réinitialiser";
		d["Each rank's immunity, members and permissions."] = "Immunité, membres et permissions de chaque rang.";
		d["Earlier"] = "Précédente";
		d["Effect"] = "Effet";
		d["Ending"] = "Expire bientôt";
		d["Ends on its own after 30 days."] = "Expire automatiquement après 30 jours.";
		d["Ends on its own after a day."] = "Expire automatiquement après un jour.";
		d["Ends on its own after a week."] = "Expire automatiquement après une semaine.";
		d["Ends on its own after an hour."] = "Expire automatiquement après une heure.";
		d["Every permission the server knows."] = "Toutes les permissions connues par le serveur.";
		d["Everyone"] = "Tout le monde";
		d["Everyone on the server reloads into this map."] = "Tout le monde sur le serveur recharge cette carte.";
		d["Everyone on the server reloads, and the map starts over."] = "Tout le monde recharge et la carte redémarre.";
		d["Everyone without a rank is a player: give a rank from that rank's members."] = "Toute personne sans rang est un joueur : attribuez un rang depuis ses membres.";
		d["Exemptions"] = "Exemptions";
		d["Favourite"] = "Ajouter aux favoris";
		d["Find a permission to give or deny"] = "Rechercher une permission à autoriser ou refuser";
		d["Flags are recorded and staff alerted; nothing is done to anyone."] = "Les alertes sont enregistrées et l'équipe avertie ; aucune sanction n'est appliquée.";
		d["From {0}"] = "De {0}";
		d["Game lent by"] = "Jeu prêté par";
		d["Give it permissions and members once it exists."] = "Attribuez-lui des permissions et des membres une fois créé.";
		d["High limits: only blatant abuse is flagged."] = "Seuils élevés : seuls les abus évidents sont signalés.";
		d["Hit"] = "Touché";
		d["Hits claimed"] = "Coups revendiqués";
		d["Hold key to peek"] = "Maintenir la touche pour apercevoir";
		d["Hold the menu key to keep the menu open until released."] = "Maintenez la touche du menu pour le garder ouvert jusqu'au relâchement.";
		d["ID"] = "ID";
		d["IP"] = "IP";
		d["IP ban"] = "Bannir l'IP";
		d["IP ban permanently"] = "Bannir l'IP définitivement";
		d["IP ban: also keeps out players joining from their network address."] = "Bannissement IP : bloque aussi les connexions depuis la même adresse réseau.";
		d["Immunity, inheritance and length limits."] = "Immunité, héritage et limites de durée.";
		d["Intent only"] = "Intention seule";
		d["Invalid"] = "Invalide";
		d["Keep for"] = "Conserver pendant";
		d["Kept on the server"] = "Conservé sur le serveur";
		d["Keys this rank allows or denies, itself or through the ranks it inherits."] = "Clés autorisées ou refusées par ce rang, directement ou par héritage.";
		d["Last known"] = "Dernière connue";
		d["Leave out"] = "Omettre";
		d["Left"] = "Parti";
		d["Loading checks..."] = "Chargement des vérifications...";
		d["Loading evidence..."] = "Chargement des preuves...";
		d["Loading maps"] = "Chargement des cartes";
		d["Loading rank..."] = "Chargement du rang...";
		d["Loading..."] = "Chargement...";
		d["Local preferences for this menu."] = "Préférences locales pour ce menu.";
	}

	static void UiStrings3( Dictionary<string, string> d )
	{
		d["Lock player movement while the menu is open."] = "Bloquer le mouvement du joueur tant que le menu est ouvert.";
		d["Log only"] = "Journaliser seulement";
		d["Low limits and lasting strikes: more flags, more false alarms."] = "Seuils bas et avertissements durables : plus d'alertes, plus de faux positifs.";
		d["Lowercase letters, digits, - or _; it can't change later."] = "Lettres minuscules, chiffres, - ou _ ; non modifiable ensuite.";
		d["Lowercase, e.g. trusted or senior-mod"] = "Minuscules, ex. trusted ou senior-mod";
		d["Make and edit prefixes"] = "Créer et modifier des préfixes";
		d["Maps isn't running on the server."] = "Le module Cartes ne tourne pas sur le serveur.";
		d["Name, e.g. weekend"] = "Nom, ex. weekend";
		d["Needs attention"] = "À vérifier";
		d["New length (30m, 2h, 7d, perm)"] = "Nouvelle durée (30m, 2h, 7d, perm)";
		d["New reason"] = "Nouvelle raison";
		d["No active issues"] = "Aucun problème actif";
		d["No address known."] = "Aucune adresse connue.";
		d["No answer from the server yet."] = "Aucune réponse du serveur pour le moment.";
		d["No favourite maps yet."] = "Aucune carte favorite pour le moment.";
		d["No maps loaded yet."] = "Aucune carte chargée pour le moment.";
		d["No maps match."] = "Aucune carte ne correspond.";
		d["No matches for \"{0}\""] = "Aucun résultat pour « {0} »";
		d["No modules match \"{0}\""] = "Aucun module ne correspond à « {0} »";
		d["No movement was recorded"] = "Aucun mouvement enregistré";
		d["No name known"] = "Aucun nom connu";
		d["No one is banned."] = "Personne n'est banni.";
		d["No one is gagged."] = "Personne n'est rendu muet.";
		d["No permissions match"] = "Aucune permission ne correspond";
		d["No rank"] = "Aucun rang";
		d["No ranks"] = "Aucun rang";
		d["Nobody has a rank or permissions of their own yet"] = "Personne n'a encore de rang ou de permissions directes";
		d["Nobody has this rank yet"] = "Personne n'a encore ce rang";
		d["Nobody matches \"{0}\""] = "Personne ne correspond à « {0} »";
		d["None yet"] = "Aucun pour l'instant";
		d["Not found"] = "Introuvable";
		d["Not saved"] = "Non enregistré";
		d["Not set"] = "Non défini";
		d["Note"] = "Note";
		d["Nothing given to this player directly: their rank decides. Find a permission above to give or deny it."] = "Aucune permission directe pour ce joueur : son rang décide. Recherchez une permission ci-dessus pour l'autoriser ou la refuser.";
		d["Nothing is set for this player."] = "Rien n'est défini pour ce joueur.";
		d["Nothing is set on this rank for it."] = "Rien n'est défini sur ce rang pour cette clé.";
		d["Nothing logged yet."] = "Rien n'est encore journalisé.";
		d["Nothing matches these filters."] = "Rien ne correspond à ces filtres.";
		d["Nothing to list."] = "Rien à afficher.";
		d["Nothing yet. You see only your own actions."] = "Rien pour l'instant. Vous ne voyez que vos propres actions.";
		d["Now"] = "Maintenant";
		d["Only staff with admin.players.ip see this."] = "Visible uniquement par le staff ayant admin.players.ip.";
		d["Open a player online, or paste a Steam ID"] = "Ouvrir un joueur en ligne ou coller un Steam ID";
		d["Open {0}"] = "Ouvrir {0}";
		d["Palette"] = "Palette";
	}

	static void UiStrings4( Dictionary<string, string> d )
	{
		d["Permission"] = "Permission";
		d["Permissions given to one player directly."] = "Permissions accordées directement à un joueur.";
		d["Pick a map to see it here."] = "Choisissez une carte pour l'afficher ici.";
		d["Pick a member first."] = "Choisissez d'abord un membre.";
		d["Pick a permission first."] = "Choisissez d'abord une permission.";
		d["Pick a player first."] = "Choisissez d'abord un joueur.";
		d["Pin: keep it on screen while the menu is closed"] = "Épingler : garder à l'écran lorsque le menu est fermé";
		d["Pitch"] = "Tangage";
		d["Player: name or Steam ID"] = "Joueur : nom ou Steam ID";
		d["Players aren't told why they were stopped, kicked or banned."] = "Les joueurs ne connaissent pas la raison de leur blocage, expulsion ou bannissement.";
		d["Players who left lately: ban, warn or note them by Steam ID"] = "Joueurs partis récemment : bannissez, avertissez ou notez par Steam ID";
		d["Players' own prefixes"] = "Préfixes personnels des joueurs";
		d["Pop out: this section in its own window"] = "Détacher : ouvrir cette section dans sa propre fenêtre";
		d["Prefix"] = "Préfixe";
		d["Preparing"] = "Préparation";
		d["Press Ctrl+C to copy"] = "Appuyez sur Ctrl+C pour copier";
		d["Problems"] = "Problèmes";
		d["Puts back every CAnticheat setting saved under this name (Undo restores the current ones)."] = "Restaure tous les paramètres CAnticheat enregistrés sous ce nom (Annuler rétablit les actuels).";
		d["Rank ends"] = "Fin du rang";
		d["Rank's prefix"] = "Préfixe du rang";
		d["Reason: they see it, and it stays in their history"] = "Raison : visible par le joueur et conservée dans son historique";
		d["Reasons you use are kept here (the last 8)."] = "Vos 8 dernières raisons utilisées sont conservées ici.";
		d["Reset {0}"] = "Réinitialiser {0}";
		d["Retention"] = "Conservation";
		d["Revoked"] = "Révoqué";
		d["Rising now"] = "En hausse maintenant";
		d["Saves every CAnticheat setting under this name in the server's data folder."] = "Enregistre tous les paramètres CAnticheat sous ce nom dans le dossier de données du serveur.";
		d["Saving..."] = "Enregistrement...";
		d["Screenshot"] = "Capture d'écran";
		d["Screenshot captured"] = "Capture d'écran reçue";
		d["Screenshot: capture failed"] = "Capture : échec";
		d["Screenshot: no answer"] = "Capture : aucune réponse";
		d["Screenshot: no longer kept"] = "Capture : non conservée";
		d["Screenshot: player left first"] = "Capture : le joueur est parti";
		d["Screenshot: waiting for player's game…"] = "Capture : en attente du jeu du joueur…";
		d["Search by name or Steam ID (Ctrl+F). A full Steam ID opens that player, online or not."] = "Recherchez par nom ou Steam ID (Ctrl+F). Un Steam ID complet ouvre le joueur, en ligne ou non.";
		d["Search name, Steam ID, ID, reason or issuer"] = "Rechercher nom, Steam ID, ID, raison ou auteur";
		d["Search these players"] = "Rechercher parmi ces joueurs";
		d["Searching…"] = "Recherche…";
		d["Section"] = "Section";
		d["Sections"] = "Sections";
		d["Server default ({0})"] = "Défaut du serveur ({0})";
		d["Settings differ from every preset; pick one to put them all back."] = "Les paramètres diffèrent de chaque préréglage ; choisissez-en un pour tout réinitialiser.";
		d["Shown on the body tag's type line and in lists."] = "Affiché sur l'étiquette corporelle et dans les listes.";
		d["Shows whether a player has a permission, and which rank or entry decides it."] = "Indique si un joueur dispose d'une permission et quel rang ou règle en décide.";
		d["Start with / to run a command: /kick, /ban …"] = "Commencez par / pour lancer une commande : /kick, /ban …";
	}

	static void UiStrings5( Dictionary<string, string> d )
	{
		d["Storage warning"] = "Avertissement de stockage";
		d["Strikes, alerts, exemptions, export and import."] = "Avertissements, alertes, exemptions, export et import.";
		d["Tap to open or close the menu. Function keys are reserved by the game."] = "Appuyez pour ouvrir ou fermer le menu. Les touches de fonction sont réservées au jeu.";
		d["Target: name or Steam ID"] = "Cible : nom ou Steam ID";
		d["Template"] = "Modèle";
		d["That command is empty or too long."] = "Cette commande est vide ou trop longue.";
		d["The last maps the server loaded"] = "Les dernières cartes chargées par le serveur";
		d["The latest published first"] = "Les plus récentes d'abord";
		d["The most played first"] = "Les plus jouées d'abord";
		d["The server couldn't send this list."] = "Le serveur n'a pas pu envoyer cette liste.";
		d["The server refused it."] = "Le serveur l'a refusé.";
		d["The server's favourite maps"] = "Les cartes favorites du serveur";
		d["The text before the name, such as [VIP]."] = "Texte devant le nom, par exemple [VIP].";
		d["This is the first page"] = "C'est la première page";
		d["This is the last page"] = "C'est la dernière page";
		d["This rank already allows it."] = "Ce rang l'autorise déjà.";
		d["This rank already denies it."] = "Ce rang le refuse déjà.";
		d["This rank grants nothing yet: show All to allow one"] = "Ce rang n'accorde encore rien : affichez Tout pour en autoriser une";
		d["Unban"] = "Débannir";
		d["Unfavourite"] = "Retirer des favoris";
		d["Unknown"] = "Inconnu";
		d["Unsupported"] = "Non pris en charge";
		d["Until someone takes it away."] = "Jusqu'à ce que quelqu'un le retire.";
		d["Up to 16 colours like #ff3333, separated by commas; effects read them as palette[0], palette[1]…"] = "Jusqu'à 16 couleurs comme #ff3333 séparées par des virgules ; lues via palette[0], palette[1]…";
		d["Use simple fades instead of slide animations."] = "Utiliser de simples fondus au lieu des animations de glissement.";
		d["Version {0}, by {1} ({2})"] = "Version {0}, par {1} ({2})";
		d["What happened"] = "Événement";
		d["What this rank may do."] = "Ce que ce rang peut faire.";
		d["Where the tag and the name go: %prefix% %name%."] = "Placement de l'étiquette et du nom : %prefix% %name%.";
		d["Whether a player has a permission, and why."] = "Si un joueur a une permission et pourquoi.";
		d["Which rank wears which prefix"] = "Quel rang porte quel préfixe";
		d["Who holds this rank, and until when."] = "Qui détient ce rang et jusqu'à quand.";
		d["Writes the entries as JSON to the server's data folder (superuser/exports)."] = "Écrit les entrées en JSON dans le dossier de données du serveur (superuser/exports).";
		d["Yaw"] = "Lacet";
		d["Your own"] = "Personnalisé";
		d["and {0} more"] = "et {0} de plus";
		d["just now"] = "à l'instant";
		d["never"] = "jamais";
		d["reported by"] = "signalé par";
		d["sbox.game's maps"] = "Cartes de sbox.game";
		d["temporary"] = "temporaire";
		d["{0} (current)"] = "{0} (actuel)";
		d["{0} and {1} more"] = "{0} et {1} autres";
		d["{0} is in its own window."] = "{0} est ouvert dans sa propre fenêtre.";
		d["↑ ↓ to choose, Enter to pick, Esc to close"] = "↑ ↓ pour choisir, Entrée pour sélectionner, Échap pour fermer";
	}

	static void UiStrings6( Dictionary<string, string> d )
	{
		d["1 flag in 24 h"] = "1 alerte en 24 h";
		d["{0} flags in 24 h"] = "{0} alertes en 24 h";
		d["Loading a preset needs admin.settings.presets."] = "Charger un préréglage nécessite admin.settings.presets.";
		d["{0} min ago"] = "il y a {0} min";
		d["{0} h ago"] = "il y a {0} h";
		d["{0} d ago"] = "il y a {0} j";
		d["Catches cheating and abuse with checks you tune, and keeps the evidence."] = "Détecte la triche et les abus grâce à des contrôles réglables et conserve les preuves.";
		d["Speeds, health, damage, weapons, tools, spawning and game speed per rank; protects higher ranks."] = "Vitesses, santé, dégâts, armes, outils, apparition et vitesse du jeu par rang ; protège les rangs supérieurs.";
		d["Translates the admin menu into 8 languages (English, Russian, Brazilian Portuguese, Simplified Chinese, German, French, Japanese, and Korean)."] = "Traduit le menu d'administration en 8 langues (anglais, russe, portugais brésilien, chinois simplifié, allemand, français, japonais et coréen).";
		d["Browse sbox.game's maps, keep favourites, see recent maps, and change the map with a countdown."] = "Parcourez les cartes de sbox.game, gardez des favoris, consultez les cartes récentes et changez de carte avec compte à rebours.";
		d["Slay, freeze, jail, teleport, spectate, god, health, cleanup, map change, server lock, announcements and scheduled actions."] = "Tuer, geler, emprisonner, téléporter, observer, invincibilité, santé, nettoyage, changement de carte, verrouillage du serveur, annonces et actions planifiées.";
		d["Staff-set prefixes before names on the scoreboard, nameplates and a body tag, with animated effects."] = "Préfixes définis par le staff devant les noms sur le tableau des scores, les plaques de nom et l'étiquette corporelle, avec effets animés.";
		d["Only owners, their buddies and higher ranks may move, tool, damage or remove a prop."] = "Seuls les propriétaires, leurs amis et les rangs supérieurs peuvent déplacer, modifier, endommager ou supprimer un objet.";
	}
}
