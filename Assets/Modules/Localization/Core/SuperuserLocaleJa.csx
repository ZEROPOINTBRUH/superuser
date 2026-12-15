/// <summary>Japanese (ja) translations for the Superuser admin menu, loaded on demand.</summary>
public static class SuperuserLocaleJa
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
		d["Home"] = "ホーム";
		d["Players"] = "プレイヤー";
		d["Bans"] = "BAN一覧";
		d["Commands"] = "コマンド";
		d["Settings"] = "設定";
		d["Ranks"] = "ランク";
		d["Logs"] = "ログ";
		d["Modules"] = "モジュール";
		d["Maps"] = "マップ";
		d["Prefixes"] = "プレフィックス";
		d["CAnticheat"] = "CAnticheat";
		d["Search"] = "検索";
		d["Search sections, players, commands and settings"] = "セクション・プレイヤー・コマンド・設定を検索";
		d["Go to a section, player, command or setting"] = "セクション・プレイヤー・コマンド・設定へ移動";
		d["In its own window: click to bring it to the front"] = "別ウィンドウで表示中：クリックで前面へ";
		d["Bring it back here"] = "ここに戻す";
		d["This section is already in its own window."] = "このセクションはすでに別ウィンドウで開いています。";
		d["This section stopped working"] = "このセクションでエラーが発生しました";
	}

	static void Actions( Dictionary<string, string> d )
	{
		d["Save"] = "保存";
		d["Cancel"] = "キャンセル";
		d["Close"] = "閉じる";
		d["Delete"] = "削除";
		d["Remove"] = "外す";
		d["Add"] = "追加";
		d["Reset"] = "リセット";
		d["Revert"] = "元に戻す";
		d["Retry"] = "再試行";
		d["Undo"] = "取り消す";
		d["Redo"] = "やり直す";
		d["Open"] = "開く";
		d["Copy"] = "コピー";
		d["Clear"] = "クリア";
		d["Clear filters"] = "フィルターをクリア";
		d["Export"] = "エクスポート";
		d["Import"] = "インポート";
		d["Refresh"] = "更新";
		d["Pin"] = "ピン留め";
		d["Unpin"] = "ピン解除";
		d["Maximise"] = "最大化";
		d["Minimise"] = "最小化";
		d["Restore"] = "元のサイズに戻す";
		d["Show it"] = "表示";
	}

	static void Home( Dictionary<string, string> d )
	{
		d["Server"] = "サーバー";
		d["Map"] = "マップ";
		d["Uptime"] = "稼働時間";
		d["Staff online"] = "オンライン中のスタッフ";
		d["Needs you"] = "要対応";
		d["Nothing needs you right now"] = "現在対応が必要な項目はありません";
		d["Open reports"] = "未対応の通報";
		d["Open reports ({0})"] = "未対応の通報 ({0})";
		d["Handle"] = "対応済みにする";
		d["Dismiss"] = "却下";
		d["Recent activity"] = "最近の操作";
		d["All activity"] = "すべての操作";
		d["No staff actions yet"] = "スタッフの操作履歴はまだありません";
		d["Waiting for the server"] = "サーバーの応答を待機中";
		d["Unnamed server"] = "無名のサーバー";
		d["Open player profile"] = "プレイヤープロフィールを開く";
		d["Handled report #{0}"] = "通報 #{0} を対応済みにしました";
		d["Dismissed report #{0}"] = "通報 #{0} を却下しました";
		d["Workshop map {0}"] = "ワークショップマップ {0}";
	}

	static void Players( Dictionary<string, string> d )
	{
		d["Online"] = "オンライン";
		d["Recently left"] = "最近退出";
		d["Name"] = "名前";
		d["Rank"] = "ランク";
		d["Ping"] = "Ping";
		d["State"] = "状態";
		d["Playtime"] = "プレイ時間";
		d["Steam ID"] = "Steam ID";
		d["Player"] = "プレイヤー";
		d["Players on the server now"] = "現在サーバーにいるプレイヤー";
		d["Nobody is online"] = "オンラインのプレイヤーはいません";
		d["Nobody left lately"] = "最近退出したプレイヤーはいません";
		d["Open profile"] = "プロフィールを開く";
		d["Back to the players"] = "プレイヤー一覧へ戻る";
		d["Copy name"] = "名前をコピー";
		d["Copy Steam ID"] = "Steam IDをコピー";
		d["Kick"] = "キック";
		d["Ban"] = "BAN";
		d["Gag"] = "ボイスミュート";
		d["Warn"] = "警告";
		d["Ban permanently"] = "永久BAN";
		d["Reason"] = "理由";
		d["Recent reasons"] = "最近の理由";
		d["Add note"] = "メモを追加";
		d["Notes"] = "メモ";
		d["Warnings"] = "警告履歴";
		d["History"] = "履歴";
		d["Moderation"] = "モデレーション";
	}

	static void PlayersProfile( Dictionary<string, string> d )
	{
		d["Connection"] = "接続情報";
		d["First seen"] = "初回参加";
		d["Last seen"] = "最終確認";
		d["Sessions"] = "セッション数";
		d["Earlier names"] = "過去の名前";
		d["Linked accounts"] = "関連アカウント";
		d["Ban-evasion score"] = "BAN回避スコア";
		d["Anticheat flags"] = "アンチチート検知";
		d["In force"] = "有効";
		d["Expired"] = "期限切れ";
		d["Lifted"] = "解除済み";
		d["Never seen here"] = "参加記録なし";
		d["No actions"] = "操作不可";
		d["No ban or gag in force."] = "有効なBANやボイスミュートはありません。";
		d["No flags."] = "検知はありません。";
		d["No linked accounts."] = "関連アカウントはありません。";
		d["No notes."] = "メモはありません。";
		d["Nothing on record."] = "記録はありません。";
		d["You can't act on this player"] = "このプレイヤーに対して操作できません";
		d["Loading player"] = "プレイヤー情報を読み込み中";
		d["Unknown player"] = "不明なプレイヤー";
	}

	static void Bans( Dictionary<string, string> d )
	{
		d["Bans and gags"] = "BANとボイスミュート";
		d["Gags"] = "ボイスミュート";
		d["All"] = "すべて";
		d["Kind"] = "種別";
		d["By"] = "実行者";
		d["When"] = "日時";
		d["Length"] = "期間";
		d["Time left"] = "残り時間";
		d["Permanent"] = "永久";
		d["Never ends"] = "無期限";
		d["Lift"] = "解除";
		d["Lift ban"] = "BAN解除";
		d["Ungag"] = "ミュート解除";
		d["Lifting…"] = "解除中…";
		d["Reason (optional)"] = "理由（任意）";
		d["Open player"] = "プレイヤーを開く";
		d["Show in logs"] = "ログで表示";
		d["Search name, Steam ID, reason or issuer"] = "名前・Steam ID・理由・実行者で検索";
		d["No bans or gags match."] = "一致するBANまたはボイスミュートはありません。";
		d["No one is banned or gagged."] = "BANまたはボイスミュート中のプレイヤーはいません。";
		d["You can't see bans or gags."] = "BAN・ボイスミュート一覧を閲覧する権限がありません。";
	}

	static void Commands( Dictionary<string, string> d )
	{
		d["Type a command"] = "コマンドを入力";
		d["Type a command; Enter runs it"] = "コマンドを入力（Enterで実行）";
		d["Tab completes   Enter runs   Esc closes"] = "Tab 補完   Enter 実行   Esc 閉じる";
		d["Search commands"] = "コマンドを検索";
		d["Pick a command on the left."] = "左からコマンドを選択してください。";
		d["No command matches."] = "一致するコマンドはありません。";
		d["No commands you can run."] = "実行できるコマンドがありません。";
		d["No command starts like that."] = "その文字で始まるコマンドはありません。";
		d["Command bar key"] = "コマンドバーのキー";
		d["Optional"] = "任意";
		d["For good"] = "無期限";
		d["Any text"] = "任意のテキスト";
		d["A number"] = "数値";
		d["A whole number"] = "整数";
		d["Name or Steam ID"] = "名前またはSteam ID";
		d["Running…"] = "実行中…";
		d["Done."] = "完了しました。";
		d["Undone."] = "取り消しました。";
		d["It didn't work."] = "実行できませんでした。";
	}

	static void Settings( Dictionary<string, string> d )
	{
		d["Menu"] = "メニュー";
		d["Yours alone: kept on this machine."] = "個人設定：このPCにのみ保存されます。";
		d["Menu key"] = "メニューキー";
		d["Tap it to open or close the menu. Function keys belong to the game."] = "短押しでメニューを開閉します。F1〜F12キーはゲーム専用です。";
		d["Hold the key to peek"] = "長押しで一時表示";
		d["Holding the menu key opens the menu until you let go."] = "メニューキーを押している間だけメニューを開きます。";
		d["Freeze movement while open"] = "メニュー表示中は移動を停止";
		d["Off: you can still walk with the menu open."] = "オフにするとメニューを開いたまま歩けます。";
		d["Reduce motion"] = "アニメーションを抑える";
		d["Fades instead of movement; no glows or counting."] = "スライド移動の代わりにフェードを使い、発光や数値アニメーションを省きます。";
		d["Search settings"] = "設定を検索";
		d["Expand all"] = "すべて展開";
		d["Collapse all"] = "すべて折りたたむ";
		d["Reset all changed settings in this category, including those hidden by search?"] = "検索で非表示の項目も含め、このカテゴリで変更した設定をすべてリセットしますか？";
		d["Language"] = "言語";
		d["Default language"] = "デフォルト言語";
		d["Menu language for admins who have not picked their own."] = "個別に言語を選んでいない管理者に使うメニュー言語。";
		d["Audit"] = "監査ログ";
		d["Days of audit log kept"] = "監査ログの保存日数";
		d["Ban evasion"] = "BAN回避対策";
		d["Days identities are kept"] = "識別情報の保存日数";
		d["Alert staff from score"] = "スタッフ通知スコア";
		d["Kick from score"] = "自動キックスコア";
		d["Join alerts"] = "参加アラート";
		d["Alert staff about returning offenders"] = "過去の違反者の再参加をスタッフに通知";
		d["Look back days"] = "参照期間（日数）";
		d["How to appeal a ban"] = "BAN異議申し立て案内";
	}

	static void Ranks( Dictionary<string, string> d )
	{
		d["New rank"] = "新規ランク";
		d["Create rank"] = "ランクを作成";
		d["Delete rank"] = "ランクを削除";
		d["Give rank"] = "ランクを付与";
		d["Change rank"] = "ランクを変更";
		d["Remove from rank"] = "ランクを外す";
		d["Immunity"] = "免疫レベル";
		d["Inherits"] = "継承元";
		d["Inherit a rank"] = "ランクを継承";
		d["Members"] = "メンバー";
		d["Permissions"] = "権限";
		d["Limits"] = "上限";
		d["Direct"] = "個別権限";
		d["Check access"] = "権限を確認";
		d["Allow"] = "許可";
		d["Allowed"] = "許可済み";
		d["Deny"] = "拒否";
		d["Denied"] = "拒否済み";
		d["Granted"] = "付与あり";
		d["Not granted"] = "付与なし";
		d["No limit"] = "上限なし";
		d["Longest ban"] = "最大BAN期間";
		d["Longest gag"] = "最大ミュート期間";
		d["Search members"] = "メンバーを検索";
		d["Search permissions"] = "権限を検索";
	}

	static void Logs( Dictionary<string, string> d )
	{
		d["Audit log"] = "監査ログ";
		d["Connections"] = "接続";
		d["Kills"] = "キル";
		d["Spawns"] = "スポーン";
		d["Tools"] = "ツール";
		d["Actor"] = "実行者";
		d["Target"] = "対象";
		d["Command"] = "コマンド";
		d["Outcome"] = "結果";
		d["Details"] = "詳細";
		d["Range"] = "期間";
		d["Time (UTC)"] = "時刻 (UTC)";
		d["Any command"] = "すべてのコマンド";
		d["Any outcome"] = "すべての結果";
		d["Last 24 hours"] = "過去24時間";
		d["Last 7 days"] = "過去7日間";
		d["Last 30 days"] = "過去30日間";
		d["Everything kept"] = "保存済みのすべて";
		d["Success"] = "成功";
		d["Failed"] = "失敗";
		d["Refused"] = "拒否";
		d["No change"] = "変更なし";
		d["Retention and export"] = "保持期間とエクスポート";
	}

	static void Modules( Dictionary<string, string> d )
	{
		d["Module"] = "モジュール";
		d["Source"] = "提供元";
		d["Version"] = "バージョン";
		d["Author"] = "作者";
		d["Added"] = "追加機能";
		d["Bundled"] = "標準搭載";
		d["Workshop"] = "ワークショップ";
		d["Running"] = "稼働中";
		d["On"] = "オン";
		d["Off"] = "オフ";
		d["Not installed"] = "未インストール";
		d["Needs"] = "依存先";
		d["Needed by"] = "依存元";
		d["Documentation"] = "ドキュメント";
		d["Read its guide"] = "ガイドを読む";
		d["Back to all modules"] = "すべてのモジュールへ戻る";
		d["Search modules"] = "モジュールを検索";
		d["No modules are installed"] = "インストール済みのモジュールはありません";
	}

	static void CAnticheat( Dictionary<string, string> d )
	{
		d["Check"] = "検知項目";
		d["Flags 24h"] = "24時間検知数";
		d["Last flag"] = "最新検知";
		d["Recent flags"] = "最近の検知";
		d["No flags yet"] = "検知はまだありません";
		d["Evidence"] = "証拠";
		d["Options"] = "オプション";
		d["CAnticheat options"] = "CAnticheat オプション";
		d["Sensitivity"] = "感度";
		d["Lenient"] = "緩め";
		d["Standard"] = "標準";
		d["Strict"] = "厳格";
		d["Custom"] = "カスタム";
		d["Action"] = "対処";
		d["Strikes"] = "違反回数";
		d["Dry run"] = "テスト実行";
		d["Silent"] = "サイレント";
		d["Alerts"] = "通知";
		d["Advanced"] = "詳細設定";
		d["Screenshots"] = "スクリーンショット";
		d["Open screenshot"] = "スクリーンショットを開く";
		d["Export and import"] = "エクスポートとインポート";
		d["Last 30 seconds"] = "直近30秒";
		d["Every check rests (CAnticheat off)."] = "すべての検知が停止中です（CAnticheat オフ）。";
	}

	static void CAnticheatChecks( Dictionary<string, string> d )
	{
		d["Aimbot"] = "エイムボット";
		d["pSilent"] = "pSilent";
		d["Silent aim"] = "サイレントエイム";
		d["Triggerbot"] = "トリガーボット";
		d["ESP / wallhack"] = "ESP / ウォールハック";
		d["Ammo"] = "弾薬異常";
		d["Impossible angles"] = "不正な視点角度";
		d["Bait player"] = "おとりプレイヤー";
		d["Floods"] = "リクエスト連打";
		d["Heartbeat"] = "ハートビート";
		d["Honeypots"] = "ハニーポット";
		d["Join floods"] = "接続フラッド";
		d["Lag blame"] = "ラグ発生源判定";
		d["Names"] = "不正な名前";
		d["Shot validation"] = "射撃検証";
		d["No spread"] = "無拡散";
		d["Visual tampering"] = "描画改ざん";
		d["Air jump"] = "空中ジャンプ";
		d["Cameras"] = "カメラ操作";
		d["Prop driving"] = "プロップ操作";
		d["Fake lag"] = "フェイクラグ";
		d["Fly and noclip"] = "飛行・ノークリップ";
		d["Physgun and carry"] = "フィズガン・運搬";
		d["Ownership"] = "所有権保護";
		d["Prop kills"] = "プロップキル";
		d["Spawn and dupe guard"] = "スポーン・デュプ保護";
		d["Speed"] = "移動速度異常";
		d["Prop surf"] = "プロップサーフ";
		d["Teleport"] = "テレポート";
		d["Throw speed"] = "投擲速度";
		d["Out of world"] = "マップ外移動";
	}

	static void PrefixesAndMaps( Dictionary<string, string> d )
	{
		d["New prefix"] = "新規プレフィックス";
		d["No prefix"] = "プレフィックスなし";
		d["Tag"] = "タグ";
		d["Tag effect"] = "タグエフェクト";
		d["Name effect"] = "名前エフェクト";
		d["Effects"] = "エフェクト";
		d["Presets"] = "プリセット";
		d["Preview as"] = "プレビュー対象";
		d["Custom code"] = "カスタムコード";
		d["Edit the code"] = "コードを編集";
		d["Body tag"] = "ボディタグ";
		d["Display"] = "表示";
		d["Playing now"] = "プレイ中";
		d["Change map"] = "マップを変更";
		d["Change the map?"] = "マップを変更しますか？";
		d["Restart"] = "リスタート";
		d["Restart the map?"] = "マップをリスタートしますか？";
		d["Browse"] = "探す";
		d["Favourites"] = "お気に入り";
		d["Recent"] = "最近";
		d["Popular"] = "人気";
		d["Trending"] = "急上昇";
		d["Newest"] = "新着";
		d["Search sbox.game's maps"] = "sbox.gameのマップを検索";
	}

	static void Common( Dictionary<string, string> d )
	{
		d["Loading"] = "読み込み中";
		d["Loading…"] = "読み込み中…";
		d["Saving"] = "保存中";
		d["Saved"] = "保存済み";
		d["Working…"] = "処理中…";
		d["Asking the server"] = "サーバーに問い合わせ中";
		d["None"] = "なし";
		d["Nothing"] = "なし";
		d["Nothing matches"] = "一致する項目がありません";
		d["Nothing here yet"] = "まだ何もありません";
		d["No results"] = "結果がありません";
		d["No players found"] = "プレイヤーが見つかりません";
		d["Previous page"] = "前のページ";
		d["Next page"] = "次のページ";
		d["Type to filter"] = "入力して絞り込み";
		d["Warning"] = "警告";
		d["VANISHED"] = "透明化中";
		d["Press a key"] = "キーを押してください";
		d["Language set to {0}."] = "言語を {0} に変更しました。";
		d["Language reset to server default ({0})."] = "言語をサーバーのデフォルト ({0}) に戻しました。";
		d["Current language: {0} ({1}). Supported: {2}."] = "現在の言語: {0} ({1})。対応言語: {2}。";
		d["{0} of {1}"] = "{0} / {1}";
	}

	static void UiStrings1( Dictionary<string, string> d )
	{
		d["1 day"] = "1日";
		d["2 hours"] = "2時間";
		d["3 days"] = "3日";
		d["30 days"] = "30日";
		d["30 min"] = "30分";
		d["7 days"] = "7日";
		d["A map change is under way"] = "マップの変更が進行中です";
		d["A player name to try the prefix with."] = "プレフィックスを試すプレイヤー名。";
		d["Activity"] = "アクティビティ";
		d["Actor: name or Steam ID"] = "実行者: 名前または Steam ID";
		d["Add an item, then Enter"] = "項目を入力して Enter";
		d["Add player"] = "プレイヤーを追加";
		d["Already allowed to this player."] = "このプレイヤーには既に許可されています。";
		d["Already being lifted"] = "既に解除処理中です";
		d["Already denied to this player."] = "このプレイヤーには既に拒否されています。";
		d["Amend"] = "変更";
		d["An effect script, written in the code editor."] = "コードエディタで記述するエフェクトスクリプト。";
		d["Asking for their rank"] = "ランクを照会中";
		d["Backspace: understood"] = "Backspace: 了解";
		d["Balanced defaults for most servers."] = "多くのサーバー向けの標準的な設定です。";
		d["Banned"] = "BAN済み";
		d["Block"] = "ブロック";
		d["Can't join the server"] = "サーバーに参加できません";
		d["Can't use voice chat"] = "ボイスチャットを使用できません";
		d["Cancelled"] = "キャンセル済み";
		d["Change it at once"] = "すぐに変更";
		d["Change length"] = "期間を変更";
		d["Change the length from when it was issued"] = "適用時刻からの期間を変更";
		d["Change the reason"] = "理由を変更";
		d["Checking..."] = "確認中...";
		d["Click, then press a key. Escape cancels."] = "クリックしてからキーを押してください。Esc でキャンセル。";
		d["Command failed."] = "コマンドの実行に失敗しました。";
		d["Conflict"] = "競合";
		d["Copies stay on the server; they never travel with the addon."] = "コピーはサーバーにのみ保存され、アドオンには含まれません。";
		d["Couldn't reach sbox.game. Check the connection, then try again."] = "sbox.game に接続できませんでした。接続を確認して再試行してください。";
		d["Couldn't send request."] = "リクエストを送信できませんでした。";
		d["Countdown"] = "カウントダウン";
		d["Days older than this are deleted at the next daily cleanup."] = "これより古い記録は次の日次クリーンアップで削除されます。";
		d["Default"] = "デフォルト";
		d["Default ({0})"] = "デフォルト ({0})";
		d["Default action: what a flag does when its check has none of its own."] = "個別設定がない検出に適用されるデフォルトの対処です。";
		d["Denied by {0}"] = "{0} により拒否";
		d["Disable all checks when off."] = "オフにするとすべての検出を停止します。";
		d["Disable all checks."] = "すべての検出を無効にします。";
		d["Display language for this admin menu."] = "この管理メニューの表示言語です。";
		d["Distance"] = "距離";
	}

	static void UiStrings2( Dictionary<string, string> d )
	{
		d["Double-click to reset"] = "ダブルクリックでリセット";
		d["Each rank's immunity, members and permissions."] = "各ランクの優先度・メンバー・権限を管理します。";
		d["Earlier"] = "以前";
		d["Effect"] = "状態";
		d["Ending"] = "まもなく終了";
		d["Ends on its own after 30 days."] = "30日後に自動で終了します。";
		d["Ends on its own after a day."] = "1日後に自動で終了します。";
		d["Ends on its own after a week."] = "1週間後に自動で終了します。";
		d["Ends on its own after an hour."] = "1時間後に自動で終了します。";
		d["Every permission the server knows."] = "サーバーに登録されているすべての権限。";
		d["Everyone"] = "全員";
		d["Everyone on the server reloads into this map."] = "サーバー上の全員がこのマップを再読み込みします。";
		d["Everyone on the server reloads, and the map starts over."] = "サーバー上の全員が再読み込みし、マップを最初から開始します。";
		d["Everyone without a rank is a player: give a rank from that rank's members."] = "ランクのない全員がプレイヤー扱いです。各ランクのメンバー一覧から付与してください。";
		d["Exemptions"] = "除外設定";
		d["Favourite"] = "お気に入り";
		d["Find a permission to give or deny"] = "許可または拒否する権限を検索";
		d["Flags are recorded and staff alerted; nothing is done to anyone."] = "検出を記録しスタッフに通知しますが、プレイヤーへの対処は行いません。";
		d["From {0}"] = "{0} から継承";
		d["Game lent by"] = "ゲーム共有元";
		d["Give it permissions and members once it exists."] = "作成後に権限とメンバーを設定できます。";
		d["High limits: only blatant abuse is flagged."] = "高いしきい値：明白な不正のみ検出します。";
		d["Hit"] = "命中";
		d["Hits claimed"] = "申告された命中";
		d["Hold key to peek"] = "キー長押しで一時表示";
		d["Hold the menu key to keep the menu open until released."] = "メニューキーを押している間だけメニューを開いたままにします。";
		d["ID"] = "ID";
		d["IP"] = "IP";
		d["IP ban"] = "IP BAN";
		d["IP ban permanently"] = "永久 IP BAN";
		d["IP ban: also keeps out players joining from their network address."] = "IP BAN: 同じネットワークアドレスからの参加も拒否します。";
		d["Immunity, inheritance and length limits."] = "優先度・継承・期間制限を設定します。";
		d["Intent only"] = "意図のみ";
		d["Invalid"] = "無効";
		d["Keep for"] = "保持期間";
		d["Kept on the server"] = "サーバーに保存";
		d["Keys this rank allows or denies, itself or through the ranks it inherits."] = "このランク自体または継承によって許可・拒否されている権限です。";
		d["Last known"] = "最後に確認";
		d["Leave out"] = "省略";
		d["Left"] = "退出";
		d["Loading checks..."] = "検出項目を読み込み中...";
		d["Loading evidence..."] = "証拠を読み込み中...";
		d["Loading maps"] = "マップを読み込み中";
		d["Loading rank..."] = "ランクを読み込み中...";
		d["Loading..."] = "読み込み中...";
		d["Local preferences for this menu."] = "このメニューのローカル設定です。";
	}

	static void UiStrings3( Dictionary<string, string> d )
	{
		d["Lock player movement while the menu is open."] = "メニューが開いている間、プレイヤーの移動をロックします。";
		d["Log only"] = "記録のみ";
		d["Low limits and lasting strikes: more flags, more false alarms."] = "低いしきい値と長めの違反保持：検出が増えますが誤検出も増えます。";
		d["Lowercase letters, digits, - or _; it can't change later."] = "小文字・数字・-・_ のみ。後から変更できません。";
		d["Lowercase, e.g. trusted or senior-mod"] = "小文字（例: trusted や senior-mod）";
		d["Make and edit prefixes"] = "プレフィックスの作成と編集";
		d["Maps isn't running on the server."] = "サーバーでマップモジュールが動作していません。";
		d["Name, e.g. weekend"] = "名前（例: weekend）";
		d["Needs attention"] = "対応が必要";
		d["New length (30m, 2h, 7d, perm)"] = "新しい期間 (30m, 2h, 7d, perm)";
		d["New reason"] = "新しい理由";
		d["No active issues"] = "現在問題はありません";
		d["No address known."] = "不明なアドレスです。";
		d["No answer from the server yet."] = "サーバーからの応答がまだありません。";
		d["No favourite maps yet."] = "お気に入りマップはまだありません。";
		d["No maps loaded yet."] = "まだ読み込まれたマップはありません。";
		d["No maps match."] = "一致するマップがありません。";
		d["No matches for \"{0}\""] = "「{0}」に一致する項目はありません";
		d["No modules match \"{0}\""] = "「{0}」に一致するモジュールはありません";
		d["No movement was recorded"] = "移動履歴は記録されていません";
		d["No name known"] = "名前不明";
		d["No one is banned."] = "BANされているプレイヤーはいません。";
		d["No one is gagged."] = "ボイスミュート中のプレイヤーはいません。";
		d["No permissions match"] = "一致する権限がありません";
		d["No rank"] = "ランクなし";
		d["No ranks"] = "ランクがありません";
		d["Nobody has a rank or permissions of their own yet"] = "ランクまたは個別権限を持つプレイヤーはまだいません";
		d["Nobody has this rank yet"] = "このランクのメンバーはまだいません";
		d["Nobody matches \"{0}\""] = "「{0}」に一致するプレイヤーはいません";
		d["None yet"] = "まだありません";
		d["Not found"] = "見つかりません";
		d["Not saved"] = "未保存";
		d["Not set"] = "未設定";
		d["Note"] = "メモ";
		d["Nothing given to this player directly: their rank decides. Find a permission above to give or deny it."] = "このプレイヤーへの個別権限はありません。ランクの権限が適用されます。上で権限を検索して設定できます。";
		d["Nothing is set for this player."] = "このプレイヤーには何も設定されていません。";
		d["Nothing is set on this rank for it."] = "このランクには何も設定されていません。";
		d["Nothing logged yet."] = "まだログがありません。";
		d["Nothing matches these filters."] = "条件に一致する項目がありません。";
		d["Nothing to list."] = "表示する項目がありません。";
		d["Nothing yet. You see only your own actions."] = "まだありません。自分の操作のみ表示されます。";
		d["Now"] = "現在";
		d["Only staff with admin.players.ip see this."] = "admin.players.ip 権限を持つスタッフのみ閲覧できます。";
		d["Open a player online, or paste a Steam ID"] = "オンラインのプレイヤーを開くか Steam ID を貼り付け";
		d["Open {0}"] = "{0} を開く";
		d["Palette"] = "パレット";
	}

	static void UiStrings4( Dictionary<string, string> d )
	{
		d["Permission"] = "権限";
		d["Permissions given to one player directly."] = "特定のプレイヤーに直接付与された権限です。";
		d["Pick a map to see it here."] = "マップを選ぶとここに表示されます。";
		d["Pick a member first."] = "先にメンバーを選択してください。";
		d["Pick a permission first."] = "先に権限を選択してください。";
		d["Pick a player first."] = "先にプレイヤーを選択してください。";
		d["Pin: keep it on screen while the menu is closed"] = "ピン留め: メニューを閉じても画面に残す";
		d["Pitch"] = "ピッチ";
		d["Player: name or Steam ID"] = "プレイヤー: 名前または Steam ID";
		d["Players aren't told why they were stopped, kicked or banned."] = "ブロック・キック・BANの理由をプレイヤーに通知しません。";
		d["Players who left lately: ban, warn or note them by Steam ID"] = "最近退出したプレイヤー：Steam ID で BAN・警告・メモが可能です";
		d["Players' own prefixes"] = "プレイヤー個別のプレフィックス";
		d["Pop out: this section in its own window"] = "別ウィンドウで開く";
		d["Prefix"] = "プレフィックス";
		d["Preparing"] = "準備中";
		d["Press Ctrl+C to copy"] = "Ctrl+C でコピー";
		d["Problems"] = "問題";
		d["Puts back every CAnticheat setting saved under this name (Undo restores the current ones)."] = "この名前で保存された CAnticheat 設定をすべて復元します（元に戻すで現在値に戻せます）。";
		d["Rank ends"] = "ランク期限";
		d["Rank's prefix"] = "ランクのプレフィックス";
		d["Reason: they see it, and it stays in their history"] = "理由：プレイヤーに表示され、履歴に残ります";
		d["Reasons you use are kept here (the last 8)."] = "直近8件の使用した理由がここに保存されます。";
		d["Reset {0}"] = "{0} をリセット";
		d["Retention"] = "保持期間";
		d["Revoked"] = "取り消し済み";
		d["Rising now"] = "急上昇中";
		d["Saves every CAnticheat setting under this name in the server's data folder."] = "すべての CAnticheat 設定をこの名前でサーバーのデータフォルダに保存します。";
		d["Saving..."] = "保存中...";
		d["Screenshot"] = "スクリーンショット";
		d["Screenshot captured"] = "スクリーンショット取得済み";
		d["Screenshot: capture failed"] = "スクリーンショット: 取得失敗";
		d["Screenshot: no answer"] = "スクリーンショット: 応答なし";
		d["Screenshot: no longer kept"] = "スクリーンショット: 保存期限切れ";
		d["Screenshot: player left first"] = "スクリーンショット: プレイヤーが退出済み";
		d["Screenshot: waiting for player's game…"] = "スクリーンショット: プレイヤーの応答待ち…";
		d["Search by name or Steam ID (Ctrl+F). A full Steam ID opens that player, online or not."] = "名前または Steam ID で検索 (Ctrl+F)。完全な Steam ID ならオフラインでも開けます。";
		d["Search name, Steam ID, ID, reason or issuer"] = "名前・Steam ID・ID・理由・実行者で検索";
		d["Search these players"] = "これらのプレイヤーを検索";
		d["Searching…"] = "検索中…";
		d["Section"] = "セクション";
		d["Sections"] = "セクション";
		d["Server default ({0})"] = "サーバーのデフォルト ({0})";
		d["Settings differ from every preset; pick one to put them all back."] = "設定がプリセットと異なります。いずれかを選ぶと元に戻ります。";
		d["Shown on the body tag's type line and in lists."] = "ボディタグの種別行や一覧に表示されます。";
		d["Shows whether a player has a permission, and which rank or entry decides it."] = "プレイヤーが権限を持つか、どのランクまたは設定で決まるかを表示します。";
		d["Start with / to run a command: /kick, /ban …"] = "/ で始めるとコマンドを実行できます: /kick, /ban …";
	}

	static void UiStrings5( Dictionary<string, string> d )
	{
		d["Storage warning"] = "ストレージ警告";
		d["Strikes, alerts, exemptions, export and import."] = "違反回数・通知・除外・エクスポート/インポート。";
		d["Tap to open or close the menu. Function keys are reserved by the game."] = "短押しでメニューを開閉します。ファンクションキーはゲーム側で予約されています。";
		d["Target: name or Steam ID"] = "対象: 名前または Steam ID";
		d["Template"] = "テンプレート";
		d["That command is empty or too long."] = "コマンドが空か長すぎます。";
		d["The last maps the server loaded"] = "サーバーが最近読み込んだマップ";
		d["The latest published first"] = "公開が新しい順";
		d["The most played first"] = "プレイ数が多い順";
		d["The server couldn't send this list."] = "サーバーはこの一覧を送信できませんでした。";
		d["The server refused it."] = "サーバーに拒否されました。";
		d["The server's favourite maps"] = "サーバーのお気に入りマップ";
		d["The text before the name, such as [VIP]."] = "名前の前に表示する文字（例: [VIP]）。";
		d["This is the first page"] = "これが最初のページです";
		d["This is the last page"] = "これが最後のページです";
		d["This rank already allows it."] = "このランクでは既に許可されています。";
		d["This rank already denies it."] = "このランクでは既に拒否されています。";
		d["This rank grants nothing yet: show All to allow one"] = "このランクにはまだ権限がありません。「すべて」から許可してください";
		d["Unban"] = "BAN解除";
		d["Unfavourite"] = "お気に入り解除";
		d["Unknown"] = "不明";
		d["Unsupported"] = "未対応";
		d["Until someone takes it away."] = "誰かが解除するまで有効です。";
		d["Up to 16 colours like #ff3333, separated by commas; effects read them as palette[0], palette[1]…"] = "#ff3333 のような色をカンマ区切りで最大16色。エフェクトは palette[0], palette[1]… で参照します。";
		d["Use simple fades instead of slide animations."] = "スライド演出の代わりにシンプルなフェードを使います。";
		d["Version {0}, by {1} ({2})"] = "バージョン {0}、作者 {1} ({2})";
		d["What happened"] = "内容";
		d["What this rank may do."] = "このランクでできる操作です。";
		d["Where the tag and the name go: %prefix% %name%."] = "タグと名前の配置: %prefix% %name%。";
		d["Whether a player has a permission, and why."] = "プレイヤーの権限の有無と理由を確認します。";
		d["Which rank wears which prefix"] = "各ランクが使用するプレフィックス";
		d["Who holds this rank, and until when."] = "このランクのメンバーと期限です。";
		d["Writes the entries as JSON to the server's data folder (superuser/exports)."] = "サーバーのデータフォルダ (superuser/exports) に JSON で書き出します。";
		d["Yaw"] = "ヨー";
		d["Your own"] = "カスタム";
		d["and {0} more"] = "ほか {0} 件";
		d["just now"] = "たった今";
		d["never"] = "なし";
		d["reported by"] = "通報者:";
		d["sbox.game's maps"] = "sbox.game のマップ";
		d["temporary"] = "一時的";
		d["{0} (current)"] = "{0} (現在)";
		d["{0} and {1} more"] = "{0} ほか {1} 名";
		d["{0} is in its own window."] = "{0} は別ウィンドウで開いています。";
		d["↑ ↓ to choose, Enter to pick, Esc to close"] = "↑ ↓ で選択、Enter で決定、Esc で閉じる";
	}

	static void UiStrings6( Dictionary<string, string> d )
	{
		d["1 flag in 24 h"] = "24 時間以内に 1 件の検出";
		d["{0} flags in 24 h"] = "24 時間以内に {0} 件の検出";
		d["Loading a preset needs admin.settings.presets."] = "プリセットの読み込みには admin.settings.presets が必要です。";
		d["{0} min ago"] = "{0} 分前";
		d["{0} h ago"] = "{0} 時間前";
		d["{0} d ago"] = "{0} 日前";
		d["Catches cheating and abuse with checks you tune, and keeps the evidence."] = "調整可能なチェックでチートや不正行為を検出し、証拠を記録します。";
		d["Speeds, health, damage, weapons, tools, spawning and game speed per rank; protects higher ranks."] = "ランクごとの移動速度、体力、ダメージ、武器、ツール、スポーン、ゲーム速度を設定し、上位ランクを保護します。";
		d["Translates the admin menu into 8 languages (English, Russian, Brazilian Portuguese, Simplified Chinese, German, French, Japanese, and Korean)."] = "管理メニューを 8 言語（英語、ロシア語、ブラジルポルトガル語、簡体字中国語、ドイツ語、フランス語、日本語、韓国語）に翻訳します。";
		d["Browse sbox.game's maps, keep favourites, see recent maps, and change the map with a countdown."] = "sbox.game のマップ検索、お気に入り管理、履歴表示、カウントダウン付きマップ変更を行います。";
		d["Slay, freeze, jail, teleport, spectate, god, health, cleanup, map change, server lock, announcements and scheduled actions."] = "処刑、凍結、収監、テレポート、観戦、無敵、体力変更、クリーンアップ、マップ変更、サーバーロック、告知、予約実行を行います。";
		d["Staff-set prefixes before names on the scoreboard, nameplates and a body tag, with animated effects."] = "スコアボード、ネームプレート、ボディタグの名前の前にスタッフ設定のプレフィックスとアニメーション効果を表示します。";
		d["Only owners, their buddies and higher ranks may move, tool, damage or remove a prop."] = "所有者、フレンド、上位ランクのみがプロップの移動、ツール使用、破壊、削除を行えます。";
	}
}
