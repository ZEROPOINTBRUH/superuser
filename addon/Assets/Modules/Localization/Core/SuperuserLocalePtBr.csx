/// <summary>Brazilian Portuguese (pt-br) translations for the Superuser admin menu, loaded on demand.</summary>
public static class SuperuserLocalePtBr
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
		d["Home"] = "Início";
		d["Players"] = "Jogadores";
		d["Bans"] = "Banimentos";
		d["Commands"] = "Comandos";
		d["Settings"] = "Configurações";
		d["Ranks"] = "Cargos";
		d["Logs"] = "Registros";
		d["Modules"] = "Módulos";
		d["Maps"] = "Mapas";
		d["Prefixes"] = "Prefixos";
		d["CAnticheat"] = "CAnticheat";
		d["Search"] = "Buscar";
		d["Search sections, players, commands and settings"] = "Buscar seções, jogadores, comandos e configurações";
		d["Go to a section, player, command or setting"] = "Ir para uma seção, jogador, comando ou configuração";
		d["In its own window: click to bring it to the front"] = "Em janela própria: clique para trazer à frente";
		d["Bring it back here"] = "Trazer de volta para cá";
		d["This section is already in its own window."] = "Esta seção já está em uma janela própria.";
		d["This section stopped working"] = "Esta seção parou de funcionar";
	}

	static void Actions( Dictionary<string, string> d )
	{
		d["Save"] = "Salvar";
		d["Cancel"] = "Cancelar";
		d["Close"] = "Fechar";
		d["Delete"] = "Excluir";
		d["Remove"] = "Remover";
		d["Add"] = "Adicionar";
		d["Reset"] = "Redefinir";
		d["Revert"] = "Reverter";
		d["Retry"] = "Tentar novamente";
		d["Undo"] = "Desfazer";
		d["Redo"] = "Refazer";
		d["Open"] = "Abrir";
		d["Copy"] = "Copiar";
		d["Clear"] = "Limpar";
		d["Clear filters"] = "Limpar filtros";
		d["Export"] = "Exportar";
		d["Import"] = "Importar";
		d["Refresh"] = "Atualizar";
		d["Pin"] = "Fixar";
		d["Unpin"] = "Desafixar";
		d["Maximise"] = "Maximizar";
		d["Minimise"] = "Minimizar";
		d["Restore"] = "Restaurar";
		d["Show it"] = "Mostrar";
	}

	static void Home( Dictionary<string, string> d )
	{
		d["Server"] = "Servidor";
		d["Map"] = "Mapa";
		d["Uptime"] = "Tempo ativo";
		d["Staff online"] = "Equipe online";
		d["Needs you"] = "Precisa de atenção";
		d["Nothing needs you right now"] = "Nada precisa de atenção agora";
		d["Open reports"] = "Denúncias abertas";
		d["Open reports ({0})"] = "Denúncias abertas ({0})";
		d["Handle"] = "Resolver";
		d["Dismiss"] = "Dispensar";
		d["Recent activity"] = "Atividade recente";
		d["All activity"] = "Toda a atividade";
		d["No staff actions yet"] = "Nenhuma ação da equipe ainda";
		d["Waiting for the server"] = "Aguardando o servidor";
		d["Unnamed server"] = "Servidor sem nome";
		d["Open player profile"] = "Abrir perfil do jogador";
		d["Handled report #{0}"] = "Denúncia #{0} resolvida";
		d["Dismissed report #{0}"] = "Denúncia #{0} dispensada";
		d["Workshop map {0}"] = "Mapa da Oficina {0}";
	}

	static void Players( Dictionary<string, string> d )
	{
		d["Online"] = "Online";
		d["Recently left"] = "Saíram recentemente";
		d["Name"] = "Nome";
		d["Rank"] = "Cargo";
		d["Ping"] = "Ping";
		d["State"] = "Estado";
		d["Playtime"] = "Tempo jogado";
		d["Steam ID"] = "Steam ID";
		d["Player"] = "Jogador";
		d["Players on the server now"] = "Jogadores no servidor agora";
		d["Nobody is online"] = "Ninguém está online";
		d["Nobody left lately"] = "Ninguém saiu recentemente";
		d["Open profile"] = "Abrir perfil";
		d["Back to the players"] = "Voltar aos jogadores";
		d["Copy name"] = "Copiar nome";
		d["Copy Steam ID"] = "Copiar Steam ID";
		d["Kick"] = "Expulsar";
		d["Ban"] = "Banir";
		d["Gag"] = "Silenciar voz";
		d["Warn"] = "Advertir";
		d["Ban permanently"] = "Banir permanentemente";
		d["Reason"] = "Motivo";
		d["Recent reasons"] = "Motivos recentes";
		d["Add note"] = "Adicionar nota";
		d["Notes"] = "Notas";
		d["Warnings"] = "Advertências";
		d["History"] = "Histórico";
		d["Moderation"] = "Moderação";
	}

	static void PlayersProfile( Dictionary<string, string> d )
	{
		d["Connection"] = "Conexão";
		d["First seen"] = "Primeira vez visto";
		d["Last seen"] = "Visto por último";
		d["Sessions"] = "Sessões";
		d["Earlier names"] = "Nomes anteriores";
		d["Linked accounts"] = "Contas vinculadas";
		d["Ban-evasion score"] = "Índice de evasão de ban";
		d["Anticheat flags"] = "Alertas do anticheat";
		d["In force"] = "Em vigor";
		d["Expired"] = "Expirado";
		d["Lifted"] = "Removido";
		d["Never seen here"] = "Nunca visto aqui";
		d["No actions"] = "Sem ações";
		d["No ban or gag in force."] = "Nenhum banimento ou silenciamento ativo.";
		d["No flags."] = "Sem alertas.";
		d["No linked accounts."] = "Nenhuma conta vinculada.";
		d["No notes."] = "Sem notas.";
		d["Nothing on record."] = "Nada registrado.";
		d["You can't act on this player"] = "Você não pode agir sobre este jogador";
		d["Loading player"] = "Carregando jogador";
		d["Unknown player"] = "Jogador desconhecido";
	}

	static void Bans( Dictionary<string, string> d )
	{
		d["Bans and gags"] = "Banimentos e silenciamentos";
		d["Gags"] = "Silenciamentos";
		d["All"] = "Todos";
		d["Kind"] = "Tipo";
		d["By"] = "Por";
		d["When"] = "Quando";
		d["Length"] = "Duração";
		d["Time left"] = "Tempo restante";
		d["Permanent"] = "Permanente";
		d["Never ends"] = "Sem expiração";
		d["Lift"] = "Revogar";
		d["Lift ban"] = "Desbanir";
		d["Ungag"] = "Remover silenciamento";
		d["Lifting…"] = "Revogando…";
		d["Reason (optional)"] = "Motivo (opcional)";
		d["Open player"] = "Abrir jogador";
		d["Show in logs"] = "Ver nos registros";
		d["Search name, Steam ID, reason or issuer"] = "Buscar por nome, Steam ID, motivo ou autor";
		d["No bans or gags match."] = "Nenhum banimento ou silenciamento encontrado.";
		d["No one is banned or gagged."] = "Ninguém está banido ou silenciado.";
		d["You can't see bans or gags."] = "Você não tem permissão para ver banimentos ou silenciamentos.";
	}

	static void Commands( Dictionary<string, string> d )
	{
		d["Type a command"] = "Digite um comando";
		d["Type a command; Enter runs it"] = "Digite um comando; Enter executa";
		d["Tab completes   Enter runs   Esc closes"] = "Tab completa   Enter executa   Esc fecha";
		d["Search commands"] = "Buscar comandos";
		d["Pick a command on the left."] = "Escolha um comando à esquerda.";
		d["No command matches."] = "Nenhum comando corresponde.";
		d["No commands you can run."] = "Nenhum comando disponível para você.";
		d["No command starts like that."] = "Nenhum comando começa assim.";
		d["Command bar key"] = "Tecla da barra de comandos";
		d["Optional"] = "Opcional";
		d["For good"] = "Para sempre";
		d["Any text"] = "Qualquer texto";
		d["A number"] = "Um número";
		d["A whole number"] = "Um número inteiro";
		d["Name or Steam ID"] = "Nome ou Steam ID";
		d["Running…"] = "Executando…";
		d["Done."] = "Concluído.";
		d["Undone."] = "Desfeito.";
		d["It didn't work."] = "Não funcionou.";
	}

	static void Settings( Dictionary<string, string> d )
	{
		d["Menu"] = "Menu";
		d["Yours alone: kept on this machine."] = "Apenas suas: salvas neste computador.";
		d["Menu key"] = "Tecla do menu";
		d["Tap it to open or close the menu. Function keys belong to the game."] = "Toque para abrir ou fechar o menu. As teclas F1–F12 pertencem ao jogo.";
		d["Hold the key to peek"] = "Segurar tecla para espiar";
		d["Holding the menu key opens the menu until you let go."] = "Segurar a tecla do menu o mantém aberto até você soltar.";
		d["Freeze movement while open"] = "Travar movimento enquanto aberto";
		d["Off: you can still walk with the menu open."] = "Desativado: você ainda pode andar com o menu aberto.";
		d["Reduce motion"] = "Reduzir animações";
		d["Fades instead of movement; no glows or counting."] = "Transições suaves sem deslocamento, brilho ou contagem animada.";
		d["Search settings"] = "Buscar configurações";
		d["Expand all"] = "Expandir tudo";
		d["Collapse all"] = "Recolher tudo";
		d["Reset all changed settings in this category, including those hidden by search?"] = "Redefinir todas as configurações alteradas nesta categoria, inclusive as ocultas pela busca?";
		d["Language"] = "Idioma";
		d["Default language"] = "Idioma padrão";
		d["Menu language for admins who have not picked their own."] = "Idioma do menu para administradores que não escolheram o próprio.";
		d["Audit"] = "Auditoria";
		d["Days of audit log kept"] = "Dias de retenção da auditoria";
		d["Ban evasion"] = "Evasão de banimento";
		d["Days identities are kept"] = "Dias de retenção de identidades";
		d["Alert staff from score"] = "Alertar equipe a partir da pontuação";
		d["Kick from score"] = "Expulsar a partir da pontuação";
		d["Join alerts"] = "Alertas de entrada";
		d["Alert staff about returning offenders"] = "Alertar equipe sobre infratores reincidentes";
		d["Look back days"] = "Dias de retrospectiva";
		d["How to appeal a ban"] = "Como recorrer de um banimento";
	}

	static void Ranks( Dictionary<string, string> d )
	{
		d["New rank"] = "Novo cargo";
		d["Create rank"] = "Criar cargo";
		d["Delete rank"] = "Excluir cargo";
		d["Give rank"] = "Atribuir cargo";
		d["Change rank"] = "Alterar cargo";
		d["Remove from rank"] = "Remover do cargo";
		d["Immunity"] = "Imunidade";
		d["Inherits"] = "Herda";
		d["Inherit a rank"] = "Herdar um cargo";
		d["Members"] = "Membros";
		d["Permissions"] = "Permissões";
		d["Limits"] = "Limites";
		d["Direct"] = "Diretas";
		d["Check access"] = "Verificar acesso";
		d["Allow"] = "Permitir";
		d["Allowed"] = "Permitido";
		d["Deny"] = "Negar";
		d["Denied"] = "Negado";
		d["Granted"] = "Concedida";
		d["Not granted"] = "Não concedida";
		d["No limit"] = "Sem limite";
		d["Longest ban"] = "Banimento máximo";
		d["Longest gag"] = "Silenciamento máximo";
		d["Search members"] = "Buscar membros";
		d["Search permissions"] = "Buscar permissões";
	}

	static void Logs( Dictionary<string, string> d )
	{
		d["Audit log"] = "Registro de auditoria";
		d["Connections"] = "Conexões";
		d["Kills"] = "Abates";
		d["Spawns"] = "Spawns";
		d["Tools"] = "Ferramentas";
		d["Actor"] = "Autor";
		d["Target"] = "Alvo";
		d["Command"] = "Comando";
		d["Outcome"] = "Resultado";
		d["Details"] = "Detalhes";
		d["Range"] = "Período";
		d["Time (UTC)"] = "Hora (UTC)";
		d["Any command"] = "Qualquer comando";
		d["Any outcome"] = "Qualquer resultado";
		d["Last 24 hours"] = "Últimas 24 horas";
		d["Last 7 days"] = "Últimos 7 dias";
		d["Last 30 days"] = "Últimos 30 dias";
		d["Everything kept"] = "Todo o histórico";
		d["Success"] = "Sucesso";
		d["Failed"] = "Falhou";
		d["Refused"] = "Recusado";
		d["No change"] = "Sem alterações";
		d["Retention and export"] = "Retenção e exportação";
	}

	static void Modules( Dictionary<string, string> d )
	{
		d["Module"] = "Módulo";
		d["Source"] = "Origem";
		d["Version"] = "Versão";
		d["Author"] = "Autor";
		d["Added"] = "Adiciona";
		d["Bundled"] = "Integrado";
		d["Workshop"] = "Oficina";
		d["Running"] = "Em execução";
		d["On"] = "Ativo";
		d["Off"] = "Inativo";
		d["Not installed"] = "Não instalado";
		d["Needs"] = "Requer";
		d["Needed by"] = "Necessário para";
		d["Documentation"] = "Documentação";
		d["Read its guide"] = "Ler guia";
		d["Back to all modules"] = "Voltar a todos os módulos";
		d["Search modules"] = "Buscar módulos";
		d["No modules are installed"] = "Nenhum módulo instalado";
	}

	static void CAnticheat( Dictionary<string, string> d )
	{
		d["Check"] = "Verificação";
		d["Flags 24h"] = "Alertas 24h";
		d["Last flag"] = "Último alerta";
		d["Recent flags"] = "Alertas recentes";
		d["No flags yet"] = "Nenhum alerta ainda";
		d["Evidence"] = "Evidências";
		d["Options"] = "Opções";
		d["CAnticheat options"] = "Opções do CAnticheat";
		d["Sensitivity"] = "Sensibilidade";
		d["Lenient"] = "Branda";
		d["Standard"] = "Padrão";
		d["Strict"] = "Rigorosa";
		d["Custom"] = "Personalizada";
		d["Action"] = "Ação";
		d["Strikes"] = "Infrações";
		d["Dry run"] = "Modo simulação";
		d["Silent"] = "Silencioso";
		d["Alerts"] = "Alertas";
		d["Advanced"] = "Avançado";
		d["Screenshots"] = "Capturas de tela";
		d["Open screenshot"] = "Abrir captura";
		d["Export and import"] = "Exportar e importar";
		d["Last 30 seconds"] = "Últimos 30 segundos";
		d["Every check rests (CAnticheat off)."] = "Todas as verificações estão pausadas (CAnticheat desativado).";
	}

	static void CAnticheatChecks( Dictionary<string, string> d )
	{
		d["Aimbot"] = "Aimbot";
		d["pSilent"] = "pSilent";
		d["Silent aim"] = "Silent aim";
		d["Triggerbot"] = "Triggerbot";
		d["ESP / wallhack"] = "ESP / wallhack";
		d["Ammo"] = "Munição";
		d["Impossible angles"] = "Ângulos impossíveis";
		d["Bait player"] = "Jogador isca";
		d["Floods"] = "Flood de requisições";
		d["Heartbeat"] = "Sinal de vida";
		d["Honeypots"] = "Armadilhas";
		d["Join floods"] = "Flood de conexões";
		d["Lag blame"] = "Culpado por lag";
		d["Names"] = "Nomes";
		d["Shot validation"] = "Validação de disparos";
		d["No spread"] = "Sem dispersão";
		d["Visual tampering"] = "Adulteração visual";
		d["Air jump"] = "Pulo no ar";
		d["Cameras"] = "Câmeras";
		d["Prop driving"] = "Condução de props";
		d["Fake lag"] = "Fake lag";
		d["Fly and noclip"] = "Voo e noclip";
		d["Physgun and carry"] = "Physgun e transporte";
		d["Ownership"] = "Propriedade";
		d["Prop kills"] = "Prop kill";
		d["Spawn and dupe guard"] = "Proteção de spawn e dupes";
		d["Speed"] = "Velocidade";
		d["Prop surf"] = "Prop surf";
		d["Teleport"] = "Teleporte";
		d["Throw speed"] = "Velocidade de arremesso";
		d["Out of world"] = "Fora do mapa";
	}

	static void PrefixesAndMaps( Dictionary<string, string> d )
	{
		d["New prefix"] = "Novo prefixo";
		d["No prefix"] = "Sem prefixo";
		d["Tag"] = "Tag";
		d["Tag effect"] = "Efeito da tag";
		d["Name effect"] = "Efeito do nome";
		d["Effects"] = "Efeitos";
		d["Presets"] = "Predefinições";
		d["Preview as"] = "Visualizar como";
		d["Custom code"] = "Código personalizado";
		d["Edit the code"] = "Editar código";
		d["Body tag"] = "Tag corporal";
		d["Display"] = "Exibição";
		d["Playing now"] = "Em execução";
		d["Change map"] = "Trocar mapa";
		d["Change the map?"] = "Trocar o mapa?";
		d["Restart"] = "Reiniciar";
		d["Restart the map?"] = "Reiniciar o mapa?";
		d["Browse"] = "Explorar";
		d["Favourites"] = "Favoritos";
		d["Recent"] = "Recentes";
		d["Popular"] = "Populares";
		d["Trending"] = "Em alta";
		d["Newest"] = "Mais recentes";
		d["Search sbox.game's maps"] = "Buscar mapas no sbox.game";
	}

	static void Common( Dictionary<string, string> d )
	{
		d["Loading"] = "Carregando";
		d["Loading…"] = "Carregando…";
		d["Saving"] = "Salvando";
		d["Saved"] = "Salvo";
		d["Working…"] = "Processando…";
		d["Asking the server"] = "Consultando o servidor";
		d["None"] = "Nenhum";
		d["Nothing"] = "Nada";
		d["Nothing matches"] = "Nenhum resultado correspondente";
		d["Nothing here yet"] = "Nada por aqui ainda";
		d["No results"] = "Sem resultados";
		d["No players found"] = "Nenhum jogador encontrado";
		d["Previous page"] = "Página anterior";
		d["Next page"] = "Próxima página";
		d["Type to filter"] = "Digite para filtrar";
		d["Warning"] = "Aviso";
		d["VANISHED"] = "INVISÍVEL";
		d["Press a key"] = "Pressione uma tecla";
		d["Language set to {0}."] = "Idioma definido para {0}.";
		d["Language reset to server default ({0})."] = "Idioma redefinido para o padrão do servidor ({0}).";
		d["Current language: {0} ({1}). Supported: {2}."] = "Idioma atual: {0} ({1}). Suportados: {2}.";
		d["{0} of {1}"] = "{0} de {1}";
	}

	static void UiStrings1( Dictionary<string, string> d )
	{
		d["1 day"] = "1 dia";
		d["2 hours"] = "2 horas";
		d["3 days"] = "3 dias";
		d["30 days"] = "30 dias";
		d["30 min"] = "30 min";
		d["7 days"] = "7 dias";
		d["A map change is under way"] = "Uma troca de mapa está em andamento";
		d["A player name to try the prefix with."] = "Nome de jogador para testar o prefixo.";
		d["Activity"] = "Atividade";
		d["Actor: name or Steam ID"] = "Autor: nome ou Steam ID";
		d["Add an item, then Enter"] = "Adicione um item e pressione Enter";
		d["Add player"] = "Adicionar jogador";
		d["Already allowed to this player."] = "Já permitido para este jogador.";
		d["Already being lifted"] = "Já está sendo removido";
		d["Already denied to this player."] = "Já negado para este jogador.";
		d["Amend"] = "Alterar";
		d["An effect script, written in the code editor."] = "Um script de efeito escrito no editor de código.";
		d["Asking for their rank"] = "Consultando o cargo do jogador";
		d["Backspace: understood"] = "Backspace: entendido";
		d["Balanced defaults for most servers."] = "Padrões equilibrados para a maioria dos servidores.";
		d["Banned"] = "Banido";
		d["Block"] = "Bloquear";
		d["Can't join the server"] = "Não pode entrar no servidor";
		d["Can't use voice chat"] = "Não pode usar o chat de voz";
		d["Cancelled"] = "Cancelado";
		d["Change it at once"] = "Trocar imediatamente";
		d["Change length"] = "Alterar duração";
		d["Change the length from when it was issued"] = "Alterar a duração a partir de quando foi aplicado";
		d["Change the reason"] = "Alterar o motivo";
		d["Checking..."] = "Verificando...";
		d["Click, then press a key. Escape cancels."] = "Clique e pressione uma tecla. Escape cancela.";
		d["Command failed."] = "Falha ao executar o comando.";
		d["Conflict"] = "Conflito";
		d["Copies stay on the server; they never travel with the addon."] = "As cópias ficam no servidor e não acompanham o addon.";
		d["Couldn't reach sbox.game. Check the connection, then try again."] = "Não foi possível acessar sbox.game. Verifique a conexão e tente novamente.";
		d["Couldn't send request."] = "Não foi possível enviar a solicitação.";
		d["Countdown"] = "Contagem regressiva";
		d["Days older than this are deleted at the next daily cleanup."] = "Dias mais antigos que isso são excluídos na próxima limpeza diária.";
		d["Default"] = "Padrão";
		d["Default ({0})"] = "Padrão ({0})";
		d["Default action: what a flag does when its check has none of its own."] = "Ação padrão quando uma verificação não define uma própria.";
		d["Denied by {0}"] = "Negado por {0}";
		d["Disable all checks when off."] = "Desativa todas as verificações quando desligado.";
		d["Disable all checks."] = "Desativar todas as verificações.";
		d["Display language for this admin menu."] = "Idioma de exibição deste menu de administração.";
		d["Distance"] = "Distância";
	}

	static void UiStrings2( Dictionary<string, string> d )
	{
		d["Double-click to reset"] = "Clique duas vezes para redefinir";
		d["Each rank's immunity, members and permissions."] = "Imunidade, membros e permissões de cada cargo.";
		d["Earlier"] = "Anterior";
		d["Effect"] = "Efeito";
		d["Ending"] = "Terminando";
		d["Ends on its own after 30 days."] = "Expira automaticamente após 30 dias.";
		d["Ends on its own after a day."] = "Expira automaticamente após um dia.";
		d["Ends on its own after a week."] = "Expira automaticamente após uma semana.";
		d["Ends on its own after an hour."] = "Expira automaticamente após uma hora.";
		d["Every permission the server knows."] = "Todas as permissões conhecidas pelo servidor.";
		d["Everyone"] = "Todos";
		d["Everyone on the server reloads into this map."] = "Todos no servidor serão recarregados neste mapa.";
		d["Everyone on the server reloads, and the map starts over."] = "Todos no servidor serão recarregados e o mapa recomeçará.";
		d["Everyone without a rank is a player: give a rank from that rank's members."] = "Todos sem cargo são jogadores: atribua um cargo pela aba de membros desse cargo.";
		d["Exemptions"] = "Isenções";
		d["Favourite"] = "Favoritar";
		d["Find a permission to give or deny"] = "Procure uma permissão para permitir ou negar";
		d["Flags are recorded and staff alerted; nothing is done to anyone."] = "Os alertas são registrados e a equipe é avisada; nenhuma punição é aplicada.";
		d["From {0}"] = "De {0}";
		d["Game lent by"] = "Jogo emprestado por";
		d["Give it permissions and members once it exists."] = "Defina permissões e membros depois de criá-lo.";
		d["High limits: only blatant abuse is flagged."] = "Limites altos: apenas abusos óbvios são sinalizados.";
		d["Hit"] = "Acerto";
		d["Hits claimed"] = "Acertos reivindicados";
		d["Hold key to peek"] = "Segurar tecla para espiar";
		d["Hold the menu key to keep the menu open until released."] = "Segure a tecla do menu para mantê-lo aberto até soltar.";
		d["ID"] = "ID";
		d["IP"] = "IP";
		d["IP ban"] = "Banir IP";
		d["IP ban permanently"] = "Banir IP permanentemente";
		d["IP ban: also keeps out players joining from their network address."] = "Ban de IP: também impede entradas pelo mesmo endereço de rede.";
		d["Immunity, inheritance and length limits."] = "Imunidade, herança e limites de duração.";
		d["Intent only"] = "Apenas intenção";
		d["Invalid"] = "Inválido";
		d["Keep for"] = "Manter por";
		d["Kept on the server"] = "Armazenado no servidor";
		d["Keys this rank allows or denies, itself or through the ranks it inherits."] = "Chaves permitidas ou negadas por este cargo, diretamente ou por herança.";
		d["Last known"] = "Último conhecido";
		d["Leave out"] = "Omitir";
		d["Left"] = "Saiu";
		d["Loading checks..."] = "Carregando verificações...";
		d["Loading evidence..."] = "Carregando evidências...";
		d["Loading maps"] = "Carregando mapas";
		d["Loading rank..."] = "Carregando cargo...";
		d["Loading..."] = "Carregando...";
		d["Local preferences for this menu."] = "Preferências locais para este menu.";
	}

	static void UiStrings3( Dictionary<string, string> d )
	{
		d["Lock player movement while the menu is open."] = "Bloquear o movimento do jogador enquanto o menu estiver aberto.";
		d["Log only"] = "Apenas registrar";
		d["Low limits and lasting strikes: more flags, more false alarms."] = "Limites baixos e infrações duradouras: mais alertas e falsos positivos.";
		d["Lowercase letters, digits, - or _; it can't change later."] = "Letras minúsculas, dígitos, - ou _; não pode ser alterado depois.";
		d["Lowercase, e.g. trusted or senior-mod"] = "Minúsculas, ex.: trusted ou senior-mod";
		d["Make and edit prefixes"] = "Criar e editar prefixos";
		d["Maps isn't running on the server."] = "O módulo de mapas não está ativo no servidor.";
		d["Name, e.g. weekend"] = "Nome, ex.: weekend";
		d["Needs attention"] = "Requer atenção";
		d["New length (30m, 2h, 7d, perm)"] = "Nova duração (30m, 2h, 7d, perm)";
		d["New reason"] = "Novo motivo";
		d["No active issues"] = "Nenhum problema ativo";
		d["No address known."] = "Nenhum endereço conhecido.";
		d["No answer from the server yet."] = "Ainda sem resposta do servidor.";
		d["No favourite maps yet."] = "Nenhum mapa favorito ainda.";
		d["No maps loaded yet."] = "Nenhum mapa carregado ainda.";
		d["No maps match."] = "Nenhum mapa encontrado.";
		d["No matches for \"{0}\""] = "Nenhum resultado para \"{0}\"";
		d["No modules match \"{0}\""] = "Nenhum módulo corresponde a \"{0}\"";
		d["No movement was recorded"] = "Nenhum movimento registrado";
		d["No name known"] = "Nome desconhecido";
		d["No one is banned."] = "Ninguém está banido.";
		d["No one is gagged."] = "Ninguém está silenciado.";
		d["No permissions match"] = "Nenhuma permissão corresponde";
		d["No rank"] = "Sem cargo";
		d["No ranks"] = "Sem cargos";
		d["Nobody has a rank or permissions of their own yet"] = "Ninguém tem cargo ou permissões diretas ainda";
		d["Nobody has this rank yet"] = "Ninguém tem este cargo ainda";
		d["Nobody matches \"{0}\""] = "Ninguém corresponde a \"{0}\"";
		d["None yet"] = "Nenhum ainda";
		d["Not found"] = "Não encontrado";
		d["Not saved"] = "Não salvo";
		d["Not set"] = "Não definido";
		d["Note"] = "Nota";
		d["Nothing given to this player directly: their rank decides. Find a permission above to give or deny it."] = "Nenhuma permissão direta definida para este jogador: vale o cargo dele. Procure uma permissão acima para permitir ou negar.";
		d["Nothing is set for this player."] = "Nada está definido para este jogador.";
		d["Nothing is set on this rank for it."] = "Nada está definido neste cargo para isso.";
		d["Nothing logged yet."] = "Nada registrado ainda.";
		d["Nothing matches these filters."] = "Nada corresponde a esses filtros.";
		d["Nothing to list."] = "Nada para listar.";
		d["Nothing yet. You see only your own actions."] = "Nada ainda. Você vê apenas suas próprias ações.";
		d["Now"] = "Agora";
		d["Only staff with admin.players.ip see this."] = "Apenas a equipe com admin.players.ip vê isso.";
		d["Open a player online, or paste a Steam ID"] = "Abra um jogador online ou cole um Steam ID";
		d["Open {0}"] = "Abrir {0}";
		d["Palette"] = "Paleta";
	}

	static void UiStrings4( Dictionary<string, string> d )
	{
		d["Permission"] = "Permissão";
		d["Permissions given to one player directly."] = "Permissões dadas diretamente a um jogador.";
		d["Pick a map to see it here."] = "Escolha um mapa para vê-lo aqui.";
		d["Pick a member first."] = "Escolha um membro primeiro.";
		d["Pick a permission first."] = "Escolha uma permissão primeiro.";
		d["Pick a player first."] = "Escolha um jogador primeiro.";
		d["Pin: keep it on screen while the menu is closed"] = "Fixar: manter na tela com o menu fechado";
		d["Pitch"] = "Inclinação";
		d["Player: name or Steam ID"] = "Jogador: nome ou Steam ID";
		d["Players aren't told why they were stopped, kicked or banned."] = "Jogadores não são informados do motivo de bloqueio, expulsão ou ban.";
		d["Players who left lately: ban, warn or note them by Steam ID"] = "Jogadores que saíram recentemente: bana, avise ou anote pelo Steam ID";
		d["Players' own prefixes"] = "Prefixos próprios dos jogadores";
		d["Pop out: this section in its own window"] = "Destacar esta seção em sua própria janela";
		d["Prefix"] = "Prefixo";
		d["Preparing"] = "Preparando";
		d["Press Ctrl+C to copy"] = "Pressione Ctrl+C para copiar";
		d["Problems"] = "Problemas";
		d["Puts back every CAnticheat setting saved under this name (Undo restores the current ones)."] = "Restaura todas as configurações do CAnticheat salvas com este nome (Desfazer restaura as atuais).";
		d["Rank ends"] = "Cargo expira";
		d["Rank's prefix"] = "Prefixo do cargo";
		d["Reason: they see it, and it stays in their history"] = "Motivo: o jogador vê e fica no histórico dele";
		d["Reasons you use are kept here (the last 8)."] = "Os últimos 8 motivos que você usou ficam salvos aqui.";
		d["Reset {0}"] = "Redefinir {0}";
		d["Retention"] = "Retenção";
		d["Revoked"] = "Revogado";
		d["Rising now"] = "Em alta agora";
		d["Saves every CAnticheat setting under this name in the server's data folder."] = "Salva todas as configurações do CAnticheat com este nome na pasta de dados do servidor.";
		d["Saving..."] = "Salvando...";
		d["Screenshot"] = "Captura de tela";
		d["Screenshot captured"] = "Captura de tela obtida";
		d["Screenshot: capture failed"] = "Captura: falha ao capturar";
		d["Screenshot: no answer"] = "Captura: sem resposta";
		d["Screenshot: no longer kept"] = "Captura: não mantida";
		d["Screenshot: player left first"] = "Captura: jogador saiu antes";
		d["Screenshot: waiting for player's game…"] = "Captura: aguardando o jogo do jogador…";
		d["Search by name or Steam ID (Ctrl+F). A full Steam ID opens that player, online or not."] = "Busque por nome ou Steam ID (Ctrl+F). Um Steam ID completo abre o jogador, online ou não.";
		d["Search name, Steam ID, ID, reason or issuer"] = "Buscar nome, Steam ID, ID, motivo ou autor";
		d["Search these players"] = "Buscar nestes jogadores";
		d["Searching…"] = "Buscando…";
		d["Section"] = "Seção";
		d["Sections"] = "Seções";
		d["Server default ({0})"] = "Padrão do servidor ({0})";
		d["Settings differ from every preset; pick one to put them all back."] = "As configurações diferem de todos os presets; escolha um para restaurar.";
		d["Shown on the body tag's type line and in lists."] = "Exibido na linha de tipo da etiqueta corporal e nas listas.";
		d["Shows whether a player has a permission, and which rank or entry decides it."] = "Mostra se um jogador tem uma permissão e qual cargo ou regra decide isso.";
		d["Start with / to run a command: /kick, /ban …"] = "Comece com / para executar um comando: /kick, /ban …";
	}

	static void UiStrings5( Dictionary<string, string> d )
	{
		d["Storage warning"] = "Aviso de armazenamento";
		d["Strikes, alerts, exemptions, export and import."] = "Infrações, alertas, isenções, exportar e importar.";
		d["Tap to open or close the menu. Function keys are reserved by the game."] = "Toque para abrir ou fechar o menu. Teclas de função são reservadas pelo jogo.";
		d["Target: name or Steam ID"] = "Alvo: nome ou Steam ID";
		d["Template"] = "Modelo";
		d["That command is empty or too long."] = "Esse comando está vazio ou é longo demais.";
		d["The last maps the server loaded"] = "Os últimos mapas carregados pelo servidor";
		d["The latest published first"] = "Mais recentes primeiro";
		d["The most played first"] = "Mais jogados primeiro";
		d["The server couldn't send this list."] = "O servidor não conseguiu enviar esta lista.";
		d["The server refused it."] = "O servidor recusou.";
		d["The server's favourite maps"] = "Os mapas favoritos do servidor";
		d["The text before the name, such as [VIP]."] = "Texto antes do nome, como [VIP].";
		d["This is the first page"] = "Esta é a primeira página";
		d["This is the last page"] = "Esta é a última página";
		d["This rank already allows it."] = "Este cargo já permite isso.";
		d["This rank already denies it."] = "Este cargo já nega isso.";
		d["This rank grants nothing yet: show All to allow one"] = "Este cargo ainda não concede nada: mostre Todos para permitir";
		d["Unban"] = "Desbanir";
		d["Unfavourite"] = "Desfavoritar";
		d["Unknown"] = "Desconhecido";
		d["Unsupported"] = "Não suportado";
		d["Until someone takes it away."] = "Até alguém remover.";
		d["Up to 16 colours like #ff3333, separated by commas; effects read them as palette[0], palette[1]…"] = "Até 16 cores como #ff3333 separadas por vírgula; efeitos leem como palette[0], palette[1]…";
		d["Use simple fades instead of slide animations."] = "Usar transições suaves em vez de animações de deslize.";
		d["Version {0}, by {1} ({2})"] = "Versão {0}, por {1} ({2})";
		d["What happened"] = "O que aconteceu";
		d["What this rank may do."] = "O que este cargo pode fazer.";
		d["Where the tag and the name go: %prefix% %name%."] = "Onde ficam a tag e o nome: %prefix% %name%.";
		d["Whether a player has a permission, and why."] = "Se um jogador tem uma permissão e o motivo.";
		d["Which rank wears which prefix"] = "Qual cargo usa qual prefixo";
		d["Who holds this rank, and until when."] = "Quem tem este cargo e até quando.";
		d["Writes the entries as JSON to the server's data folder (superuser/exports)."] = "Grava os registros em JSON na pasta de dados do servidor (superuser/exports).";
		d["Yaw"] = "Guinada";
		d["Your own"] = "Personalizado";
		d["and {0} more"] = "e mais {0}";
		d["just now"] = "agora mesmo";
		d["never"] = "nunca";
		d["reported by"] = "denunciado por";
		d["sbox.game's maps"] = "Mapas de sbox.game";
		d["temporary"] = "temporário";
		d["{0} (current)"] = "{0} (atual)";
		d["{0} and {1} more"] = "{0} e mais {1}";
		d["{0} is in its own window."] = "{0} está em sua própria janela.";
		d["↑ ↓ to choose, Enter to pick, Esc to close"] = "↑ ↓ para escolher, Enter para selecionar, Esc para fechar";
	}

	static void UiStrings6( Dictionary<string, string> d )
	{
		d["1 flag in 24 h"] = "1 alerta em 24 h";
		d["{0} flags in 24 h"] = "{0} alertas em 24 h";
		d["Loading a preset needs admin.settings.presets."] = "Carregar uma predefinição requer admin.settings.presets.";
		d["{0} min ago"] = "há {0} min";
		d["{0} h ago"] = "há {0} h";
		d["{0} d ago"] = "há {0} d";
		d["Catches cheating and abuse with checks you tune, and keeps the evidence."] = "Detecta trapaças e abusos com verificações ajustáveis e guarda as evidências.";
		d["Speeds, health, damage, weapons, tools, spawning and game speed per rank; protects higher ranks."] = "Velocidade, vida, dano, armas, ferramentas, criação e velocidade do jogo por cargo; protege cargos superiores.";
		d["Translates the admin menu into 8 languages (English, Russian, Brazilian Portuguese, Simplified Chinese, German, French, Japanese, and Korean)."] = "Traduz o menu administrativo para 8 idiomas (inglês, russo, português do Brasil, chinês simplificado, alemão, francês, japonês e coreano).";
		d["Browse sbox.game's maps, keep favourites, see recent maps, and change the map with a countdown."] = "Navegue pelos mapas do sbox.game, salve favoritos, veja mapas recentes e troque de mapa com contagem regressiva.";
		d["Slay, freeze, jail, teleport, spectate, god, health, cleanup, map change, server lock, announcements and scheduled actions."] = "Abater, congelar, prender, teletransportar, assistir, invencibilidade, vida, limpeza, troca de mapa, bloqueio do servidor, anúncios e ações agendadas.";
		d["Staff-set prefixes before names on the scoreboard, nameplates and a body tag, with animated effects."] = "Prefixos definidos pela equipe antes dos nomes no placar, placas de nome e etiqueta corporal, com efeitos animados.";
		d["Only owners, their buddies and higher ranks may move, tool, damage or remove a prop."] = "Apenas donos, amigos autorizados e cargos superiores podem mover, editar, danificar ou remover um prop.";
	}
}
