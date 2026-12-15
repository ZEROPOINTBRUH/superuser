/// <summary>Russian (ru) translations for the Superuser admin menu, loaded on demand.</summary>
public static class SuperuserLocaleRu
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
		d["Home"] = "Главная";
		d["Players"] = "Игроки";
		d["Bans"] = "Баны";
		d["Commands"] = "Команды";
		d["Settings"] = "Настройки";
		d["Ranks"] = "Ранги";
		d["Logs"] = "Журналы";
		d["Modules"] = "Модули";
		d["Maps"] = "Карты";
		d["Prefixes"] = "Префиксы";
		d["CAnticheat"] = "CAnticheat";
		d["Search"] = "Поиск";
		d["Search sections, players, commands and settings"] = "Поиск разделов, игроков, команд и настроек";
		d["Go to a section, player, command or setting"] = "Перейти к разделу, игроку, команде или настройке";
		d["In its own window: click to bring it to the front"] = "В отдельном окне: нажмите, чтобы вынести вперёд";
		d["Bring it back here"] = "Вернуть сюда";
		d["This section is already in its own window."] = "Этот раздел уже открыт в отдельном окне.";
		d["This section stopped working"] = "Этот раздел перестал работать";
	}

	static void Actions( Dictionary<string, string> d )
	{
		d["Save"] = "Сохранить";
		d["Cancel"] = "Отмена";
		d["Close"] = "Закрыть";
		d["Delete"] = "Удалить";
		d["Remove"] = "Убрать";
		d["Add"] = "Добавить";
		d["Reset"] = "Сбросить";
		d["Revert"] = "Вернуть";
		d["Retry"] = "Повторить";
		d["Undo"] = "Отменить";
		d["Redo"] = "Повторить действие";
		d["Open"] = "Открыть";
		d["Copy"] = "Копировать";
		d["Clear"] = "Очистить";
		d["Clear filters"] = "Сбросить фильтры";
		d["Export"] = "Экспорт";
		d["Import"] = "Импорт";
		d["Refresh"] = "Обновить";
		d["Pin"] = "Закрепить";
		d["Unpin"] = "Открепить";
		d["Maximise"] = "Развернуть";
		d["Minimise"] = "Свернуть";
		d["Restore"] = "Восстановить";
		d["Show it"] = "Показать";
	}

	static void Home( Dictionary<string, string> d )
	{
		d["Server"] = "Сервер";
		d["Map"] = "Карта";
		d["Uptime"] = "Время работы";
		d["Staff online"] = "Админы в сети";
		d["Needs you"] = "Требует внимания";
		d["Nothing needs you right now"] = "Сейчас всё спокойно";
		d["Open reports"] = "Открытые жалобы";
		d["Open reports ({0})"] = "Открытые жалобы ({0})";
		d["Handle"] = "Рассмотреть";
		d["Dismiss"] = "Отклонить";
		d["Recent activity"] = "Недавние действия";
		d["All activity"] = "Вся активность";
		d["No staff actions yet"] = "Действий администрации пока нет";
		d["Waiting for the server"] = "Ожидание ответа сервера";
		d["Unnamed server"] = "Безымянный сервер";
		d["Open player profile"] = "Открыть профиль игрока";
		d["Handled report #{0}"] = "Жалоба №{0} рассмотрена";
		d["Dismissed report #{0}"] = "Жалоба №{0} отклонена";
		d["Workshop map {0}"] = "Карта из Мастерской {0}";
	}

	static void Players( Dictionary<string, string> d )
	{
		d["Online"] = "В сети";
		d["Recently left"] = "Недавно вышли";
		d["Name"] = "Имя";
		d["Rank"] = "Ранг";
		d["Ping"] = "Пинг";
		d["State"] = "Статус";
		d["Playtime"] = "Время в игре";
		d["Steam ID"] = "Steam ID";
		d["Player"] = "Игрок";
		d["Players on the server now"] = "Игроки на сервере сейчас";
		d["Nobody is online"] = "Никого нет в сети";
		d["Nobody left lately"] = "Недавно никто не выходил";
		d["Open profile"] = "Открыть профиль";
		d["Back to the players"] = "Назад к игрокам";
		d["Copy name"] = "Копировать имя";
		d["Copy Steam ID"] = "Копировать Steam ID";
		d["Kick"] = "Кикнуть";
		d["Ban"] = "Забанить";
		d["Gag"] = "Заглушить голос";
		d["Warn"] = "Предупредить";
		d["Ban permanently"] = "Забанить навсегда";
		d["Reason"] = "Причина";
		d["Recent reasons"] = "Недавние причины";
		d["Add note"] = "Добавить заметку";
		d["Notes"] = "Заметки";
		d["Warnings"] = "Предупреждения";
		d["History"] = "История";
		d["Moderation"] = "Модерация";
	}

	static void PlayersProfile( Dictionary<string, string> d )
	{
		d["Connection"] = "Подключение";
		d["First seen"] = "Впервые замечен";
		d["Last seen"] = "Последний визит";
		d["Sessions"] = "Сессии";
		d["Earlier names"] = "Прошлые имена";
		d["Linked accounts"] = "Связанные аккаунты";
		d["Ban-evasion score"] = "Оценка обхода бана";
		d["Anticheat flags"] = "Срабатывания античита";
		d["In force"] = "Активно";
		d["Expired"] = "Истекло";
		d["Lifted"] = "Снято";
		d["Never seen here"] = "Ранее не заходил";
		d["No actions"] = "Нет действий";
		d["No ban or gag in force."] = "Активных банов и мутов нет.";
		d["No flags."] = "Срабатываний нет.";
		d["No linked accounts."] = "Связанных аккаунтов нет.";
		d["No notes."] = "Заметок нет.";
		d["Nothing on record."] = "Записей нет.";
		d["You can't act on this player"] = "Вы не можете воздействовать на этого игрока";
		d["Loading player"] = "Загрузка игрока";
		d["Unknown player"] = "Неизвестный игрок";
	}

	static void Bans( Dictionary<string, string> d )
	{
		d["Bans and gags"] = "Баны и муты голоса";
		d["Gags"] = "Муты голоса";
		d["All"] = "Все";
		d["Kind"] = "Тип";
		d["By"] = "Выдал";
		d["When"] = "Когда";
		d["Length"] = "Срок";
		d["Time left"] = "Осталось";
		d["Permanent"] = "Навсегда";
		d["Never ends"] = "Бессрочно";
		d["Lift"] = "Снять";
		d["Lift ban"] = "Разбанить";
		d["Ungag"] = "Снять мут";
		d["Lifting…"] = "Снятие…";
		d["Reason (optional)"] = "Причина (необязательно)";
		d["Open player"] = "Открыть игрока";
		d["Show in logs"] = "Показать в журнале";
		d["Search name, Steam ID, reason or issuer"] = "Поиск по имени, Steam ID, причине или админу";
		d["No bans or gags match."] = "Совпадений среди банов и мутов нет.";
		d["No one is banned or gagged."] = "Нет забаненных или заглушённых игроков.";
		d["You can't see bans or gags."] = "У вас нет доступа к списку банов и мутов.";
	}

	static void Commands( Dictionary<string, string> d )
	{
		d["Type a command"] = "Введите команду";
		d["Type a command; Enter runs it"] = "Введите команду; Enter — выполнить";
		d["Tab completes   Enter runs   Esc closes"] = "Tab — автодополнение   Enter — выполнить   Esc — закрыть";
		d["Search commands"] = "Поиск команд";
		d["Pick a command on the left."] = "Выберите команду слева.";
		d["No command matches."] = "Подходящих команд не найдено.";
		d["No commands you can run."] = "Нет доступных вам команд.";
		d["No command starts like that."] = "Нет команд с таким началом.";
		d["Command bar key"] = "Клавиша командной строки";
		d["Optional"] = "Необязательно";
		d["For good"] = "Навсегда";
		d["Any text"] = "Любой текст";
		d["A number"] = "Число";
		d["A whole number"] = "Целое число";
		d["Name or Steam ID"] = "Имя или Steam ID";
		d["Running…"] = "Выполняется…";
		d["Done."] = "Готово.";
		d["Undone."] = "Отменено.";
		d["It didn't work."] = "Не удалось выполнить.";
	}

	static void Settings( Dictionary<string, string> d )
	{
		d["Menu"] = "Меню";
		d["Yours alone: kept on this machine."] = "Только ваши настройки: хранятся на этом ПК.";
		d["Menu key"] = "Клавиша меню";
		d["Tap it to open or close the menu. Function keys belong to the game."] = "Нажмите для открытия или закрытия меню. Клавиши F1–F12 заняты игрой.";
		d["Hold the key to peek"] = "Удержание для быстрого просмотра";
		d["Holding the menu key opens the menu until you let go."] = "Удерживайте клавишу меню, чтобы держать его открытым, пока не отпустите.";
		d["Freeze movement while open"] = "Блокировать движение при открытом меню";
		d["Off: you can still walk with the menu open."] = "Выкл.: можно ходить, пока меню открыто.";
		d["Reduce motion"] = "Уменьшить анимации";
		d["Fades instead of movement; no glows or counting."] = "Плавное появление вместо смещений; без подсветки и перелистывания чисел.";
		d["Search settings"] = "Поиск настроек";
		d["Expand all"] = "Развернуть всё";
		d["Collapse all"] = "Свернуть всё";
		d["Reset all changed settings in this category, including those hidden by search?"] = "Сбросить все изменённые настройки этой категории, включая скрытые поиском?";
		d["Language"] = "Язык";
		d["Default language"] = "Язык по умолчанию";
		d["Menu language for admins who have not picked their own."] = "Язык меню для администраторов, не выбравших свой.";
		d["Audit"] = "Аудит";
		d["Days of audit log kept"] = "Срок хранения журнала аудита (дни)";
		d["Ban evasion"] = "Обход банов";
		d["Days identities are kept"] = "Срок хранения профилей (дни)";
		d["Alert staff from score"] = "Порог уведомления админов";
		d["Kick from score"] = "Порог автокика";
		d["Join alerts"] = "Уведомления о входе";
		d["Alert staff about returning offenders"] = "Предупреждать о вернувшихся нарушителях";
		d["Look back days"] = "Глубина проверки (дни)";
		d["How to appeal a ban"] = "Как обжаловать бан";
	}

	static void Ranks( Dictionary<string, string> d )
	{
		d["New rank"] = "Новый ранг";
		d["Create rank"] = "Создать ранг";
		d["Delete rank"] = "Удалить ранг";
		d["Give rank"] = "Выдать ранг";
		d["Change rank"] = "Изменить ранг";
		d["Remove from rank"] = "Снять ранг";
		d["Immunity"] = "Иммунитет";
		d["Inherits"] = "Наследует";
		d["Inherit a rank"] = "Унаследовать ранг";
		d["Members"] = "Участники";
		d["Permissions"] = "Права";
		d["Limits"] = "Лимиты";
		d["Direct"] = "Личные";
		d["Check access"] = "Проверить доступ";
		d["Allow"] = "Разрешить";
		d["Allowed"] = "Разрешено";
		d["Deny"] = "Запретить";
		d["Denied"] = "Запрещено";
		d["Granted"] = "Выдано";
		d["Not granted"] = "Не выдано";
		d["No limit"] = "Без лимита";
		d["Longest ban"] = "Макс. срок бана";
		d["Longest gag"] = "Макс. срок мута";
		d["Search members"] = "Поиск участников";
		d["Search permissions"] = "Поиск прав";
	}

	static void Logs( Dictionary<string, string> d )
	{
		d["Audit log"] = "Журнал аудита";
		d["Connections"] = "Подключения";
		d["Kills"] = "Убийства";
		d["Spawns"] = "Спавны";
		d["Tools"] = "Инструменты";
		d["Actor"] = "Инициатор";
		d["Target"] = "Цель";
		d["Command"] = "Команда";
		d["Outcome"] = "Результат";
		d["Details"] = "Подробности";
		d["Range"] = "Период";
		d["Time (UTC)"] = "Время (UTC)";
		d["Any command"] = "Любая команда";
		d["Any outcome"] = "Любой результат";
		d["Last 24 hours"] = "За 24 часа";
		d["Last 7 days"] = "За 7 дней";
		d["Last 30 days"] = "За 30 дней";
		d["Everything kept"] = "За всё время";
		d["Success"] = "Успешно";
		d["Failed"] = "Ошибка";
		d["Refused"] = "Отклонено";
		d["No change"] = "Без изменений";
		d["Retention and export"] = "Хранение и экспорт";
	}

	static void Modules( Dictionary<string, string> d )
	{
		d["Module"] = "Модуль";
		d["Source"] = "Источник";
		d["Version"] = "Версия";
		d["Author"] = "Автор";
		d["Added"] = "Добавляет";
		d["Bundled"] = "Встроенный";
		d["Workshop"] = "Мастерская";
		d["Running"] = "Работает";
		d["On"] = "Вкл.";
		d["Off"] = "Выкл.";
		d["Not installed"] = "Не установлен";
		d["Needs"] = "Требует";
		d["Needed by"] = "Нужен для";
		d["Documentation"] = "Документация";
		d["Read its guide"] = "Открыть руководство";
		d["Back to all modules"] = "Назад ко всем модулям";
		d["Search modules"] = "Поиск модулей";
		d["No modules are installed"] = "Модули не установлены";
	}

	static void CAnticheat( Dictionary<string, string> d )
	{
		d["Check"] = "Проверка";
		d["Flags 24h"] = "Флаги (24 ч)";
		d["Last flag"] = "Последний флаг";
		d["Recent flags"] = "Недавние флаги";
		d["No flags yet"] = "Срабатываний пока нет";
		d["Evidence"] = "Доказательства";
		d["Options"] = "Параметры";
		d["CAnticheat options"] = "Параметры CAnticheat";
		d["Sensitivity"] = "Чувствительность";
		d["Lenient"] = "Мягкая";
		d["Standard"] = "Стандартная";
		d["Strict"] = "Строгая";
		d["Custom"] = "Своя";
		d["Action"] = "Действие";
		d["Strikes"] = "Нарушения";
		d["Dry run"] = "Тестовый режим";
		d["Silent"] = "Тихий режим";
		d["Alerts"] = "Оповещения";
		d["Advanced"] = "Расширенные";
		d["Screenshots"] = "Скриншоты";
		d["Open screenshot"] = "Открыть скриншот";
		d["Export and import"] = "Экспорт и импорт";
		d["Last 30 seconds"] = "Последние 30 секунд";
		d["Every check rests (CAnticheat off)."] = "Все проверки приостановлены (CAnticheat выключен).";
	}

	static void CAnticheatChecks( Dictionary<string, string> d )
	{
		d["Aimbot"] = "Аимбот";
		d["pSilent"] = "pSilent";
		d["Silent aim"] = "Сайлент-аим";
		d["Triggerbot"] = "Триггербот";
		d["ESP / wallhack"] = "ESP / валлхак";
		d["Ammo"] = "Боеприпасы";
		d["Impossible angles"] = "Невозможные углы";
		d["Bait player"] = "Игрок-приманка";
		d["Floods"] = "Флуд запросами";
		d["Heartbeat"] = "Пульс клиента";
		d["Honeypots"] = "Ловушки";
		d["Join floods"] = "Флуд подключениями";
		d["Lag blame"] = "Выявление лаггеров";
		d["Names"] = "Имена игроков";
		d["Shot validation"] = "Проверка выстрелов";
		d["No spread"] = "Без разброса";
		d["Visual tampering"] = "Подмена графики";
		d["Air jump"] = "Прыжок в воздухе";
		d["Cameras"] = "Камеры";
		d["Prop driving"] = "Управление пропом";
		d["Fake lag"] = "Фейк-лаг";
		d["Fly and noclip"] = "Полёт и ноуклип";
		d["Physgun and carry"] = "Физган и перенос";
		d["Ownership"] = "Владение объектами";
		d["Prop kills"] = "Убийства пропами";
		d["Spawn and dupe guard"] = "Защита спавна и дубликатов";
		d["Speed"] = "Скорость";
		d["Prop surf"] = "Проп-сёрф";
		d["Teleport"] = "Телепорт";
		d["Throw speed"] = "Скорость броска";
		d["Out of world"] = "Выход за карту";
	}

	static void PrefixesAndMaps( Dictionary<string, string> d )
	{
		d["New prefix"] = "Новый префикс";
		d["No prefix"] = "Без префикса";
		d["Tag"] = "Тег";
		d["Tag effect"] = "Эффект тега";
		d["Name effect"] = "Эффект имени";
		d["Effects"] = "Эффекты";
		d["Presets"] = "Пресеты";
		d["Preview as"] = "Предпросмотр для";
		d["Custom code"] = "Свой код";
		d["Edit the code"] = "Редактировать код";
		d["Body tag"] = "Нагрудный тег";
		d["Display"] = "Отображение";
		d["Playing now"] = "Текущая карта";
		d["Change map"] = "Сменить карту";
		d["Change the map?"] = "Сменить карту?";
		d["Restart"] = "Перезапустить";
		d["Restart the map?"] = "Перезапустить карту?";
		d["Browse"] = "Обзор";
		d["Favourites"] = "Избранное";
		d["Recent"] = "Недавние";
		d["Popular"] = "Популярные";
		d["Trending"] = "В тренде";
		d["Newest"] = "Новые";
		d["Search sbox.game's maps"] = "Поиск карт на sbox.game";
	}

	static void Common( Dictionary<string, string> d )
	{
		d["Loading"] = "Загрузка";
		d["Loading…"] = "Загрузка…";
		d["Saving"] = "Сохранение";
		d["Saved"] = "Сохранено";
		d["Working…"] = "Выполняется…";
		d["Asking the server"] = "Запрос к серверу";
		d["None"] = "Нет";
		d["Nothing"] = "Ничего";
		d["Nothing matches"] = "Ничего не найдено";
		d["Nothing here yet"] = "Здесь пока пусто";
		d["No results"] = "Нет результатов";
		d["No players found"] = "Игроки не найдены";
		d["Previous page"] = "Предыдущая страница";
		d["Next page"] = "Следующая страница";
		d["Type to filter"] = "Введите для фильтрации";
		d["Warning"] = "Предупреждение";
		d["VANISHED"] = "НЕВИДИМ";
		d["Press a key"] = "Нажмите клавишу";
		d["Language set to {0}."] = "Язык изменён на {0}.";
		d["Language reset to server default ({0})."] = "Язык сброшен на значение сервера ({0}).";
		d["Current language: {0} ({1}). Supported: {2}."] = "Текущий язык: {0} ({1}). Доступные: {2}.";
		d["{0} of {1}"] = "{0} из {1}";
	}

	static void UiStrings1( Dictionary<string, string> d )
	{
		d["1 day"] = "1 день";
		d["2 hours"] = "2 часа";
		d["3 days"] = "3 дня";
		d["30 days"] = "30 дней";
		d["30 min"] = "30 мин";
		d["7 days"] = "7 дней";
		d["A map change is under way"] = "Идёт смена карты";
		d["A player name to try the prefix with."] = "Имя игрока для проверки префикса.";
		d["Activity"] = "Активность";
		d["Actor: name or Steam ID"] = "Инициатор: имя или Steam ID";
		d["Add an item, then Enter"] = "Введите элемент и нажмите Enter";
		d["Add player"] = "Добавить игрока";
		d["Already allowed to this player."] = "Уже разрешено этому игроку.";
		d["Already being lifted"] = "Уже снимается";
		d["Already denied to this player."] = "Уже запрещено этому игроку.";
		d["Amend"] = "Изменить";
		d["An effect script, written in the code editor."] = "Скрипт эффекта, написанный в редакторе кода.";
		d["Asking for their rank"] = "Запрос ранга игрока";
		d["Backspace: understood"] = "Backspace: понятно";
		d["Balanced defaults for most servers."] = "Сбалансированные настройки для большинства серверов.";
		d["Banned"] = "Забанен";
		d["Block"] = "Блокировать";
		d["Can't join the server"] = "Не может зайти на сервер";
		d["Can't use voice chat"] = "Не может говорить в голосовом чате";
		d["Cancelled"] = "Отменено";
		d["Change it at once"] = "Сменить немедленно";
		d["Change length"] = "Изменить срок";
		d["Change the length from when it was issued"] = "Изменить срок с момента выдачи";
		d["Change the reason"] = "Изменить причину";
		d["Checking..."] = "Проверка...";
		d["Click, then press a key. Escape cancels."] = "Нажмите, затем выберите клавишу. Escape — отмена.";
		d["Command failed."] = "Не удалось выполнить команду.";
		d["Conflict"] = "Конфликт";
		d["Copies stay on the server; they never travel with the addon."] = "Копии хранятся на сервере и не передаются с аддоном.";
		d["Couldn't reach sbox.game. Check the connection, then try again."] = "Не удалось связаться с sbox.game. Проверьте соединение и повторите попытку.";
		d["Couldn't send request."] = "Не удалось отправить запрос.";
		d["Countdown"] = "Обратный отсчёт";
		d["Days older than this are deleted at the next daily cleanup."] = "Записи старше этого срока удаляются при следующей ежедневной очистке.";
		d["Default"] = "По умолчанию";
		d["Default ({0})"] = "По умолчанию ({0})";
		d["Default action: what a flag does when its check has none of its own."] = "Действие по умолчанию, если у проверки не задано своё.";
		d["Denied by {0}"] = "Запрещено рангом {0}";
		d["Disable all checks when off."] = "При выключении останавливает все проверки.";
		d["Disable all checks."] = "Отключить все проверки.";
		d["Display language for this admin menu."] = "Язык интерфейса этого меню администратора.";
		d["Distance"] = "Дистанция";
	}

	static void UiStrings2( Dictionary<string, string> d )
	{
		d["Double-click to reset"] = "Двойной клик для сброса";
		d["Each rank's immunity, members and permissions."] = "Иммунитет, участники и права каждого ранга.";
		d["Earlier"] = "Ранее";
		d["Effect"] = "Эффект";
		d["Ending"] = "Завершается";
		d["Ends on its own after 30 days."] = "Истекает автоматически через 30 дней.";
		d["Ends on its own after a day."] = "Истекает автоматически через день.";
		d["Ends on its own after a week."] = "Истекает автоматически через неделю.";
		d["Ends on its own after an hour."] = "Истекает автоматически через час.";
		d["Every permission the server knows."] = "Все права, известные серверу.";
		d["Everyone"] = "Все";
		d["Everyone on the server reloads into this map."] = "Все игроки на сервере перезагрузятся на эту карту.";
		d["Everyone on the server reloads, and the map starts over."] = "Все игроки перезагрузятся, и карта начнётся заново.";
		d["Everyone without a rank is a player: give a rank from that rank's members."] = "Все без ранга считаются игроками: назначьте ранг в списке участников нужного ранга.";
		d["Exemptions"] = "Исключения";
		d["Favourite"] = "В избранное";
		d["Find a permission to give or deny"] = "Найдите право, чтобы выдать или запретить";
		d["Flags are recorded and staff alerted; nothing is done to anyone."] = "Флаги записываются, админы уведомляются, меры к игрокам не применяются.";
		d["From {0}"] = "От {0}";
		d["Game lent by"] = "Игра предоставлена";
		d["Give it permissions and members once it exists."] = "После создания вы сможете задать ему права и участников.";
		d["High limits: only blatant abuse is flagged."] = "Высокие пороги: фиксируются только явные нарушения.";
		d["Hit"] = "Попадание";
		d["Hits claimed"] = "Заявленные попадания";
		d["Hold key to peek"] = "Удерживать клавишу для просмотра";
		d["Hold the menu key to keep the menu open until released."] = "Удерживайте клавишу меню, чтобы держать его открытым, пока не отпустите.";
		d["ID"] = "ID";
		d["IP"] = "IP";
		d["IP ban"] = "Бан по IP";
		d["IP ban permanently"] = "Забанить по IP навсегда";
		d["IP ban: also keeps out players joining from their network address."] = "Бан по IP: также не пускает игроков с того же сетевого адреса.";
		d["Immunity, inheritance and length limits."] = "Иммунитет, наследование и лимиты сроков.";
		d["Intent only"] = "Только намерение";
		d["Invalid"] = "Неверно";
		d["Keep for"] = "Хранить";
		d["Kept on the server"] = "Хранится на сервере";
		d["Keys this rank allows or denies, itself or through the ranks it inherits."] = "Права, разрешённые или запрещённые этому рангу напрямую или по наследованию.";
		d["Last known"] = "Последний известный";
		d["Leave out"] = "Не указывать";
		d["Left"] = "Вышел";
		d["Loading checks..."] = "Загрузка проверок...";
		d["Loading evidence..."] = "Загрузка доказательств...";
		d["Loading maps"] = "Загрузка карт";
		d["Loading rank..."] = "Загрузка ранга...";
		d["Loading..."] = "Загрузка...";
		d["Local preferences for this menu."] = "Локальные настройки этого меню.";
	}

	static void UiStrings3( Dictionary<string, string> d )
	{
		d["Lock player movement while the menu is open."] = "Блокировать движение игрока, пока меню открыто.";
		d["Log only"] = "Только журнал";
		d["Low limits and lasting strikes: more flags, more false alarms."] = "Низкие пороги и длительные нарушения: больше флагов и ложных срабатываний.";
		d["Lowercase letters, digits, - or _; it can't change later."] = "Строчные буквы, цифры, - или _; изменить позже нельзя.";
		d["Lowercase, e.g. trusted or senior-mod"] = "В нижнем регистре, напр. trusted или senior-mod";
		d["Make and edit prefixes"] = "Создание и редактирование префиксов";
		d["Maps isn't running on the server."] = "Модуль карт не запущен на сервере.";
		d["Name, e.g. weekend"] = "Название, напр. weekend";
		d["Needs attention"] = "Требует внимания";
		d["New length (30m, 2h, 7d, perm)"] = "Новый срок (30m, 2h, 7d, perm)";
		d["New reason"] = "Новая причина";
		d["No active issues"] = "Активных проблем нет";
		d["No address known."] = "Адрес неизвестен.";
		d["No answer from the server yet."] = "Сервер пока не ответил.";
		d["No favourite maps yet."] = "Избранных карт пока нет.";
		d["No maps loaded yet."] = "Карты ещё не загружались.";
		d["No maps match."] = "Подходящих карт не найдено.";
		d["No matches for \"{0}\""] = "Нет совпадений для «{0}»";
		d["No modules match \"{0}\""] = "Нет модулей по запросу «{0}»";
		d["No movement was recorded"] = "Движение не записано";
		d["No name known"] = "Имя неизвестно";
		d["No one is banned."] = "Забаненных игроков нет.";
		d["No one is gagged."] = "Заглушённых игроков нет.";
		d["No permissions match"] = "Подходящих прав нет";
		d["No rank"] = "Без ранга";
		d["No ranks"] = "Рангов нет";
		d["Nobody has a rank or permissions of their own yet"] = "Пока ни у кого нет ранга или личных прав";
		d["Nobody has this rank yet"] = "Этим рангом пока никто не обладает";
		d["Nobody matches \"{0}\""] = "Никто не найден по запросу «{0}»";
		d["None yet"] = "Пока нет";
		d["Not found"] = "Не найдено";
		d["Not saved"] = "Не сохранено";
		d["Not set"] = "Не задано";
		d["Note"] = "Заметка";
		d["Nothing given to this player directly: their rank decides. Find a permission above to give or deny it."] = "Личных прав этому игроку не задано: действуют права его ранга. Найдите право выше, чтобы выдать или запретить его.";
		d["Nothing is set for this player."] = "Для этого игрока ничего не задано.";
		d["Nothing is set on this rank for it."] = "Для этого ранга это право не задано.";
		d["Nothing logged yet."] = "Записей пока нет.";
		d["Nothing matches these filters."] = "По этим фильтрам ничего не найдено.";
		d["Nothing to list."] = "Список пуст.";
		d["Nothing yet. You see only your own actions."] = "Пока пусто. Вы видите только свои действия.";
		d["Now"] = "Сейчас";
		d["Only staff with admin.players.ip see this."] = "Видно только админам с правом admin.players.ip.";
		d["Open a player online, or paste a Steam ID"] = "Откройте игрока в сети или вставьте Steam ID";
		d["Open {0}"] = "Открыть {0}";
		d["Palette"] = "Палитра";
	}

	static void UiStrings4( Dictionary<string, string> d )
	{
		d["Permission"] = "Право";
		d["Permissions given to one player directly."] = "Права, выданные конкретному игроку напрямую.";
		d["Pick a map to see it here."] = "Выберите карту, чтобы увидеть её здесь.";
		d["Pick a member first."] = "Сначала выберите участника.";
		d["Pick a permission first."] = "Сначала выберите право.";
		d["Pick a player first."] = "Сначала выберите игрока.";
		d["Pin: keep it on screen while the menu is closed"] = "Закрепить: оставить на экране при закрытом меню";
		d["Pitch"] = "Тангаж";
		d["Player: name or Steam ID"] = "Игрок: имя или Steam ID";
		d["Players aren't told why they were stopped, kicked or banned."] = "Игрокам не сообщается причина блокировки, кика или бана.";
		d["Players who left lately: ban, warn or note them by Steam ID"] = "Недавно вышедшие игроки: бан, предупреждение или заметка по Steam ID";
		d["Players' own prefixes"] = "Личные префиксы игроков";
		d["Pop out: this section in its own window"] = "Вынести в отдельное окно";
		d["Prefix"] = "Префикс";
		d["Preparing"] = "Подготовка";
		d["Press Ctrl+C to copy"] = "Нажмите Ctrl+C, чтобы скопировать";
		d["Problems"] = "Проблемы";
		d["Puts back every CAnticheat setting saved under this name (Undo restores the current ones)."] = "Восстанавливает все настройки CAnticheat с этим именем (Отмена вернёт текущие).";
		d["Rank ends"] = "Ранг до";
		d["Rank's prefix"] = "Префикс ранга";
		d["Reason: they see it, and it stays in their history"] = "Причина: игрок её увидит, и она останется в истории";
		d["Reasons you use are kept here (the last 8)."] = "Здесь сохраняются последние 8 использованных причин.";
		d["Reset {0}"] = "Сбросить {0}";
		d["Retention"] = "Хранение";
		d["Revoked"] = "Отозвано";
		d["Rising now"] = "Набирающие популярность";
		d["Saves every CAnticheat setting under this name in the server's data folder."] = "Сохраняет все настройки CAnticheat под этим именем в папке данных сервера.";
		d["Saving..."] = "Сохранение...";
		d["Screenshot"] = "Скриншот";
		d["Screenshot captured"] = "Скриншот получен";
		d["Screenshot: capture failed"] = "Скриншот: ошибка захвата";
		d["Screenshot: no answer"] = "Скриншот: нет ответа";
		d["Screenshot: no longer kept"] = "Скриншот: больше не хранится";
		d["Screenshot: player left first"] = "Скриншот: игрок уже вышел";
		d["Screenshot: waiting for player's game…"] = "Скриншот: ожидание клиента игрока…";
		d["Search by name or Steam ID (Ctrl+F). A full Steam ID opens that player, online or not."] = "Поиск по имени или Steam ID (Ctrl+F). Полный Steam ID открывает профиль, даже если игрок офлайн.";
		d["Search name, Steam ID, ID, reason or issuer"] = "Поиск по имени, Steam ID, ID, причине или админу";
		d["Search these players"] = "Поиск среди этих игроков";
		d["Searching…"] = "Поиск…";
		d["Section"] = "Раздел";
		d["Sections"] = "Разделы";
		d["Server default ({0})"] = "По умолчанию сервера ({0})";
		d["Settings differ from every preset; pick one to put them all back."] = "Настройки отличаются от пресетов; выберите пресет, чтобы сбросить их.";
		d["Shown on the body tag's type line and in lists."] = "Отображается в строке нагрудного тега и в списках.";
		d["Shows whether a player has a permission, and which rank or entry decides it."] = "Показывает, есть ли у игрока право и какой ранг или запись это определяет.";
		d["Start with / to run a command: /kick, /ban …"] = "Начните с /, чтобы выполнить команду: /kick, /ban …";
	}

	static void UiStrings5( Dictionary<string, string> d )
	{
		d["Storage warning"] = "Предупреждение хранилища";
		d["Strikes, alerts, exemptions, export and import."] = "Нарушения, оповещения, исключения, экспорт и импорт.";
		d["Tap to open or close the menu. Function keys are reserved by the game."] = "Нажмите для открытия или закрытия меню. Функциональные клавиши заняты игрой.";
		d["Target: name or Steam ID"] = "Цель: имя или Steam ID";
		d["Template"] = "Шаблон";
		d["That command is empty or too long."] = "Команда пуста или слишком длинная.";
		d["The last maps the server loaded"] = "Последние карты, загруженные сервером";
		d["The latest published first"] = "Сначала недавно опубликованные";
		d["The most played first"] = "Сначала самые популярные";
		d["The server couldn't send this list."] = "Сервер не смог отправить этот список.";
		d["The server refused it."] = "Сервер отклонил запрос.";
		d["The server's favourite maps"] = "Избранные карты сервера";
		d["The text before the name, such as [VIP]."] = "Текст перед именем, например [VIP].";
		d["This is the first page"] = "Это первая страница";
		d["This is the last page"] = "Это последняя страница";
		d["This rank already allows it."] = "Этот ранг уже разрешает это право.";
		d["This rank already denies it."] = "Этот ранг уже запрещает это право.";
		d["This rank grants nothing yet: show All to allow one"] = "Этому рангу пока ничего не выдано: откройте «Все», чтобы разрешить право";
		d["Unban"] = "Разбанить";
		d["Unfavourite"] = "Убрать из избранного";
		d["Unknown"] = "Неизвестно";
		d["Unsupported"] = "Не поддерживается";
		d["Until someone takes it away."] = "Пока кто-нибудь не снимет.";
		d["Up to 16 colours like #ff3333, separated by commas; effects read them as palette[0], palette[1]…"] = "До 16 цветов вида #ff3333 через запятую; эффекты читают их как palette[0], palette[1]…";
		d["Use simple fades instead of slide animations."] = "Использовать плавное появление вместо анимаций сдвига.";
		d["Version {0}, by {1} ({2})"] = "Версия {0}, автор {1} ({2})";
		d["What happened"] = "Событие";
		d["What this rank may do."] = "Что разрешено этому рангу.";
		d["Where the tag and the name go: %prefix% %name%."] = "Расположение тега и имени: %prefix% %name%.";
		d["Whether a player has a permission, and why."] = "Есть ли у игрока право и почему.";
		d["Which rank wears which prefix"] = "Какой ранг носит какой префикс";
		d["Who holds this rank, and until when."] = "Кто носит этот ранг и до какого времени.";
		d["Writes the entries as JSON to the server's data folder (superuser/exports)."] = "Записывает записи в формате JSON в папку данных сервера (superuser/exports).";
		d["Yaw"] = "Рыскание";
		d["Your own"] = "Свой";
		d["and {0} more"] = "и ещё {0}";
		d["just now"] = "только что";
		d["never"] = "никогда";
		d["reported by"] = "жалоба от";
		d["sbox.game's maps"] = "Карты с sbox.game";
		d["temporary"] = "временно";
		d["{0} (current)"] = "{0} (текущий)";
		d["{0} and {1} more"] = "{0} и ещё {1}";
		d["{0} is in its own window."] = "Раздел «{0}» открыт в отдельном окне.";
		d["↑ ↓ to choose, Enter to pick, Esc to close"] = "↑ ↓ — выбор, Enter — открыть, Esc — закрыть";
	}

	static void UiStrings6( Dictionary<string, string> d )
	{
		d["1 flag in 24 h"] = "1 срабатывание за 24 ч";
		d["{0} flags in 24 h"] = "{0} срабатываний за 24 ч";
		d["Loading a preset needs admin.settings.presets."] = "Для загрузки пресета требуется право admin.settings.presets.";
		d["{0} min ago"] = "{0} мин назад";
		d["{0} h ago"] = "{0} ч назад";
		d["{0} d ago"] = "{0} дн назад";
		d["Catches cheating and abuse with checks you tune, and keeps the evidence."] = "Выявляет читы и злоупотребления с настраиваемыми проверками и сохраняет доказательства.";
		d["Speeds, health, damage, weapons, tools, spawning and game speed per rank; protects higher ranks."] = "Скорость, здоровье, урон, оружие, инструменты, спавн и скорость игры по рангам; защита старших рангов.";
		d["Translates the admin menu into 8 languages (English, Russian, Brazilian Portuguese, Simplified Chinese, German, French, Japanese, and Korean)."] = "Переводит меню администратора на 8 языков (английский, русский, португальский, китайский, немецкий, французский, японский и корейский).";
		d["Browse sbox.game's maps, keep favourites, see recent maps, and change the map with a countdown."] = "Просмотр карт с sbox.game, избранное, история карт и смена карты с обратным отсчётом.";
		d["Slay, freeze, jail, teleport, spectate, god, health, cleanup, map change, server lock, announcements and scheduled actions."] = "Убийство, заморозка, тюрьма, телепорт, наблюдение, бессмертие, здоровье, очистка, смена карты, блокировка сервера, объявления и отложенные действия.";
		d["Staff-set prefixes before names on the scoreboard, nameplates and a body tag, with animated effects."] = "Префиксы перед именами в таблице счёта, над головой и на теле, с анимированными эффектами.";
		d["Only owners, their buddies and higher ranks may move, tool, damage or remove a prop."] = "Только владельцы, их друзья и старшие ранги могут перемещать, изменять, повреждать или удалять пропы.";
	}
}
