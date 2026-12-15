/// <summary>Simplified Chinese (zh-cn) translations for the Superuser admin menu, loaded on demand.</summary>
public static class SuperuserLocaleZhCn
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
		d["Home"] = "首页";
		d["Players"] = "玩家";
		d["Bans"] = "封禁";
		d["Commands"] = "命令";
		d["Settings"] = "设置";
		d["Ranks"] = "权限组";
		d["Logs"] = "日志";
		d["Modules"] = "模块";
		d["Maps"] = "地图";
		d["Prefixes"] = "前缀";
		d["CAnticheat"] = "CAnticheat";
		d["Search"] = "搜索";
		d["Search sections, players, commands and settings"] = "搜索页面、玩家、命令和设置";
		d["Go to a section, player, command or setting"] = "跳转到页面、玩家、命令或设置";
		d["In its own window: click to bring it to the front"] = "已在独立窗口打开：点击置顶";
		d["Bring it back here"] = "移回主窗口";
		d["This section is already in its own window."] = "此页面已在独立窗口中打开。";
		d["This section stopped working"] = "此页面已停止工作";
	}

	static void Actions( Dictionary<string, string> d )
	{
		d["Save"] = "保存";
		d["Cancel"] = "取消";
		d["Close"] = "关闭";
		d["Delete"] = "删除";
		d["Remove"] = "移除";
		d["Add"] = "添加";
		d["Reset"] = "重置";
		d["Revert"] = "还原";
		d["Retry"] = "重试";
		d["Undo"] = "撤销";
		d["Redo"] = "重做";
		d["Open"] = "打开";
		d["Copy"] = "复制";
		d["Clear"] = "清空";
		d["Clear filters"] = "清除筛选";
		d["Export"] = "导出";
		d["Import"] = "导入";
		d["Refresh"] = "刷新";
		d["Pin"] = "置顶固定";
		d["Unpin"] = "取消固定";
		d["Maximise"] = "最大化";
		d["Minimise"] = "最小化";
		d["Restore"] = "恢复";
		d["Show it"] = "显示";
	}

	static void Home( Dictionary<string, string> d )
	{
		d["Server"] = "服务器";
		d["Map"] = "地图";
		d["Uptime"] = "运行时间";
		d["Staff online"] = "在线管理员";
		d["Needs you"] = "待处理事项";
		d["Nothing needs you right now"] = "目前没有待处理事项";
		d["Open reports"] = "未处理举报";
		d["Open reports ({0})"] = "未处理举报（{0}）";
		d["Handle"] = "处理";
		d["Dismiss"] = "忽略";
		d["Recent activity"] = "近期动态";
		d["All activity"] = "全部动态";
		d["No staff actions yet"] = "暂无管理操作记录";
		d["Waiting for the server"] = "正在等待服务器响应";
		d["Unnamed server"] = "未命名服务器";
		d["Open player profile"] = "打开玩家资料";
		d["Handled report #{0}"] = "已处理举报 #{0}";
		d["Dismissed report #{0}"] = "已忽略举报 #{0}";
		d["Workshop map {0}"] = "创意工坊地图 {0}";
	}

	static void Players( Dictionary<string, string> d )
	{
		d["Online"] = "在线";
		d["Recently left"] = "最近离开";
		d["Name"] = "名称";
		d["Rank"] = "权限组";
		d["Ping"] = "延迟";
		d["State"] = "状态";
		d["Playtime"] = "游玩时长";
		d["Steam ID"] = "Steam ID";
		d["Player"] = "玩家";
		d["Players on the server now"] = "当前在线玩家";
		d["Nobody is online"] = "当前无人在线";
		d["Nobody left lately"] = "最近无人离开";
		d["Open profile"] = "查看资料";
		d["Back to the players"] = "返回玩家列表";
		d["Copy name"] = "复制名称";
		d["Copy Steam ID"] = "复制 Steam ID";
		d["Kick"] = "踢出";
		d["Ban"] = "封禁";
		d["Gag"] = "语音禁言";
		d["Warn"] = "警告";
		d["Ban permanently"] = "永久封禁";
		d["Reason"] = "原因";
		d["Recent reasons"] = "常用原因";
		d["Add note"] = "添加备注";
		d["Notes"] = "备注";
		d["Warnings"] = "警告记录";
		d["History"] = "历史记录";
		d["Moderation"] = "处罚管理";
	}

	static void PlayersProfile( Dictionary<string, string> d )
	{
		d["Connection"] = "连接信息";
		d["First seen"] = "首次加入";
		d["Last seen"] = "最后在线";
		d["Sessions"] = "会话次数";
		d["Earlier names"] = "曾用名";
		d["Linked accounts"] = "关联账号";
		d["Ban-evasion score"] = "绕封风险分";
		d["Anticheat flags"] = "反作弊标记";
		d["In force"] = "生效中";
		d["Expired"] = "已过期";
		d["Lifted"] = "已解除";
		d["Never seen here"] = "从未在此服务器出现";
		d["No actions"] = "无可用操作";
		d["No ban or gag in force."] = "当前无生效中的封禁或禁言。";
		d["No flags."] = "无反作弊标记。";
		d["No linked accounts."] = "无关联账号。";
		d["No notes."] = "暂无备注。";
		d["Nothing on record."] = "暂无记录。";
		d["You can't act on this player"] = "你无法对该玩家执行操作";
		d["Loading player"] = "正在加载玩家信息";
		d["Unknown player"] = "未知玩家";
	}

	static void Bans( Dictionary<string, string> d )
	{
		d["Bans and gags"] = "封禁与语音禁言";
		d["Gags"] = "语音禁言";
		d["All"] = "全部";
		d["Kind"] = "类型";
		d["By"] = "执行者";
		d["When"] = "时间";
		d["Length"] = "时长";
		d["Time left"] = "剩余时间";
		d["Permanent"] = "永久";
		d["Never ends"] = "永不过期";
		d["Lift"] = "解除";
		d["Lift ban"] = "解除封禁";
		d["Ungag"] = "解除禁言";
		d["Lifting…"] = "正在解除…";
		d["Reason (optional)"] = "原因（可选）";
		d["Open player"] = "查看玩家";
		d["Show in logs"] = "在日志中查看";
		d["Search name, Steam ID, reason or issuer"] = "搜索名称、Steam ID、原因或执行者";
		d["No bans or gags match."] = "没有匹配的封禁或禁言记录。";
		d["No one is banned or gagged."] = "当前没有被封禁或禁言的玩家。";
		d["You can't see bans or gags."] = "你没有权限查看封禁或禁言列表。";
	}

	static void Commands( Dictionary<string, string> d )
	{
		d["Type a command"] = "输入命令";
		d["Type a command; Enter runs it"] = "输入命令，按 Enter 执行";
		d["Tab completes   Enter runs   Esc closes"] = "Tab 补全   Enter 执行   Esc 关闭";
		d["Search commands"] = "搜索命令";
		d["Pick a command on the left."] = "请在左侧选择一条命令。";
		d["No command matches."] = "没有匹配的命令。";
		d["No commands you can run."] = "没有可执行的命令。";
		d["No command starts like that."] = "没有以此开头的命令。";
		d["Command bar key"] = "命令栏快捷键";
		d["Optional"] = "可选";
		d["For good"] = "永久";
		d["Any text"] = "任意文本";
		d["A number"] = "数字";
		d["A whole number"] = "整数";
		d["Name or Steam ID"] = "名称或 Steam ID";
		d["Running…"] = "正在执行…";
		d["Done."] = "完成。";
		d["Undone."] = "已撤销。";
		d["It didn't work."] = "执行失败。";
	}

	static void Settings( Dictionary<string, string> d )
	{
		d["Menu"] = "菜单";
		d["Yours alone: kept on this machine."] = "仅限本地：保存在当前设备上。";
		d["Menu key"] = "菜单快捷键";
		d["Tap it to open or close the menu. Function keys belong to the game."] = "轻按打开或关闭菜单。F1–F12 功能键由游戏保留。";
		d["Hold the key to peek"] = "长按快速查看";
		d["Holding the menu key opens the menu until you let go."] = "按住菜单键打开菜单，松开后自动关闭。";
		d["Freeze movement while open"] = "打开菜单时锁定移动";
		d["Off: you can still walk with the menu open."] = "关闭后，打开菜单时仍可自由移动。";
		d["Reduce motion"] = "减弱动态效果";
		d["Fades instead of movement; no glows or counting."] = "用淡入淡出代替位移，关闭高亮闪烁和数字滚动。";
		d["Search settings"] = "搜索设置";
		d["Expand all"] = "全部展开";
		d["Collapse all"] = "全部折叠";
		d["Reset all changed settings in this category, including those hidden by search?"] = "重置此类别中所有已更改的设置，包括搜索时隐藏的设置吗？";
		d["Language"] = "语言";
		d["Default language"] = "默认语言";
		d["Menu language for admins who have not picked their own."] = "未自行选择语言的管理员所使用的默认菜单语言。";
		d["Audit"] = "审计";
		d["Days of audit log kept"] = "审计日志保留天数";
		d["Ban evasion"] = "反绕封";
		d["Days identities are kept"] = "身份记录保留天数";
		d["Alert staff from score"] = "触发提醒的风险分";
		d["Kick from score"] = "自动踢出的风险分";
		d["Join alerts"] = "进服提醒";
		d["Alert staff about returning offenders"] = "违规玩家重返服务器时提醒管理员";
		d["Look back days"] = "回溯天数";
		d["How to appeal a ban"] = "封禁申诉说明";
	}

	static void Ranks( Dictionary<string, string> d )
	{
		d["New rank"] = "新建权限组";
		d["Create rank"] = "创建权限组";
		d["Delete rank"] = "删除权限组";
		d["Give rank"] = "授予权限组";
		d["Change rank"] = "更改权限组";
		d["Remove from rank"] = "移出权限组";
		d["Immunity"] = "免疫等级";
		d["Inherits"] = "继承自";
		d["Inherit a rank"] = "继承权限组";
		d["Members"] = "成员";
		d["Permissions"] = "权限";
		d["Limits"] = "上限";
		d["Direct"] = "直接授权";
		d["Check access"] = "检查权限";
		d["Allow"] = "允许";
		d["Allowed"] = "已允许";
		d["Deny"] = "拒绝";
		d["Denied"] = "已拒绝";
		d["Granted"] = "已拥有";
		d["Not granted"] = "未拥有";
		d["No limit"] = "无限制";
		d["Longest ban"] = "最长封禁时长";
		d["Longest gag"] = "最长禁言时长";
		d["Search members"] = "搜索成员";
		d["Search permissions"] = "搜索权限";
	}

	static void Logs( Dictionary<string, string> d )
	{
		d["Audit log"] = "审计日志";
		d["Connections"] = "连接记录";
		d["Kills"] = "击杀记录";
		d["Spawns"] = "生成记录";
		d["Tools"] = "工具记录";
		d["Actor"] = "操作者";
		d["Target"] = "目标";
		d["Command"] = "命令";
		d["Outcome"] = "结果";
		d["Details"] = "详情";
		d["Range"] = "时间范围";
		d["Time (UTC)"] = "时间（UTC）";
		d["Any command"] = "任意命令";
		d["Any outcome"] = "任意结果";
		d["Last 24 hours"] = "最近 24 小时";
		d["Last 7 days"] = "最近 7 天";
		d["Last 30 days"] = "最近 30 天";
		d["Everything kept"] = "全部保留记录";
		d["Success"] = "成功";
		d["Failed"] = "失败";
		d["Refused"] = "已拒绝";
		d["No change"] = "无变化";
		d["Retention and export"] = "保留与导出";
	}

	static void Modules( Dictionary<string, string> d )
	{
		d["Module"] = "模块";
		d["Source"] = "来源";
		d["Version"] = "版本";
		d["Author"] = "作者";
		d["Added"] = "提供内容";
		d["Bundled"] = "内置";
		d["Workshop"] = "创意工坊";
		d["Running"] = "运行中";
		d["On"] = "开启";
		d["Off"] = "关闭";
		d["Not installed"] = "未安装";
		d["Needs"] = "依赖";
		d["Needed by"] = "被依赖于";
		d["Documentation"] = "文档";
		d["Read its guide"] = "阅读指南";
		d["Back to all modules"] = "返回全部模块";
		d["Search modules"] = "搜索模块";
		d["No modules are installed"] = "未安装任何模块";
	}

	static void CAnticheat( Dictionary<string, string> d )
	{
		d["Check"] = "检测项";
		d["Flags 24h"] = "24 小时标记";
		d["Last flag"] = "最近标记";
		d["Recent flags"] = "近期标记";
		d["No flags yet"] = "暂无标记";
		d["Evidence"] = "证据";
		d["Options"] = "选项";
		d["CAnticheat options"] = "CAnticheat 选项";
		d["Sensitivity"] = "灵敏度";
		d["Lenient"] = "宽松";
		d["Standard"] = "标准";
		d["Strict"] = "严格";
		d["Custom"] = "自定义";
		d["Action"] = "处理方式";
		d["Strikes"] = "违规次数";
		d["Dry run"] = "试运行模式";
		d["Silent"] = "静默模式";
		d["Alerts"] = "提醒";
		d["Advanced"] = "高级";
		d["Screenshots"] = "截图";
		d["Open screenshot"] = "查看截图";
		d["Export and import"] = "导出与导入";
		d["Last 30 seconds"] = "最近 30 秒";
		d["Every check rests (CAnticheat off)."] = "所有检测已暂停（CAnticheat 已关闭）。";
	}

	static void CAnticheatChecks( Dictionary<string, string> d )
	{
		d["Aimbot"] = "自瞄";
		d["pSilent"] = "pSilent";
		d["Silent aim"] = "静默自瞄";
		d["Triggerbot"] = "自动扳机";
		d["ESP / wallhack"] = "透视 / 穿墙";
		d["Ammo"] = "弹药异常";
		d["Impossible angles"] = "非法视角角度";
		d["Bait player"] = "诱饵玩家";
		d["Floods"] = "请求刷屏";
		d["Heartbeat"] = "客户端心跳";
		d["Honeypots"] = "蜜罐诱捕";
		d["Join floods"] = "连接洪泛";
		d["Lag blame"] = "卡顿归因";
		d["Names"] = "非法名称";
		d["Shot validation"] = "射击校验";
		d["No spread"] = "无扩散";
		d["Visual tampering"] = "画面篡改";
		d["Air jump"] = "空中连跳";
		d["Cameras"] = "视角相机";
		d["Prop driving"] = "道具驾驶";
		d["Fake lag"] = "伪造延迟";
		d["Fly and noclip"] = "飞行与穿墙";
		d["Physgun and carry"] = "物理枪与搬运";
		d["Ownership"] = "归属权保护";
		d["Prop kills"] = "道具击杀";
		d["Spawn and dupe guard"] = "生成与复制体防护";
		d["Speed"] = "加速检测";
		d["Prop surf"] = "道具滑翔";
		d["Teleport"] = "瞬移检测";
		d["Throw speed"] = "投掷速度";
		d["Out of world"] = "越界检测";
	}

	static void PrefixesAndMaps( Dictionary<string, string> d )
	{
		d["New prefix"] = "新建前缀";
		d["No prefix"] = "无前缀";
		d["Tag"] = "标签";
		d["Tag effect"] = "标签特效";
		d["Name effect"] = "名称特效";
		d["Effects"] = "特效";
		d["Presets"] = "预设";
		d["Preview as"] = "预览效果";
		d["Custom code"] = "自定义代码";
		d["Edit the code"] = "编辑代码";
		d["Body tag"] = "头顶/胸前铭牌";
		d["Display"] = "显示";
		d["Playing now"] = "当前地图";
		d["Change map"] = "切换地图";
		d["Change the map?"] = "确定切换地图？";
		d["Restart"] = "重新开始";
		d["Restart the map?"] = "确定重启当前地图？";
		d["Browse"] = "浏览";
		d["Favourites"] = "收藏";
		d["Recent"] = "最近使用";
		d["Popular"] = "热门";
		d["Trending"] = "趋势";
		d["Newest"] = "最新";
		d["Search sbox.game's maps"] = "搜索 sbox.game 地图";
	}

	static void Common( Dictionary<string, string> d )
	{
		d["Loading"] = "加载中";
		d["Loading…"] = "加载中…";
		d["Saving"] = "保存中";
		d["Saved"] = "已保存";
		d["Working…"] = "处理中…";
		d["Asking the server"] = "正在请求服务器";
		d["None"] = "无";
		d["Nothing"] = "无内容";
		d["Nothing matches"] = "无匹配结果";
		d["Nothing here yet"] = "这里还没有内容";
		d["No results"] = "没有结果";
		d["No players found"] = "未找到玩家";
		d["Previous page"] = "上一页";
		d["Next page"] = "下一页";
		d["Type to filter"] = "输入以筛选";
		d["Warning"] = "警告";
		d["VANISHED"] = "隐身中";
		d["Press a key"] = "请按任意键";
		d["Language set to {0}."] = "语言已切换为 {0}。";
		d["Language reset to server default ({0})."] = "语言已重置为服务器默认（{0}）。";
		d["Current language: {0} ({1}). Supported: {2}."] = "当前语言：{0}（{1}）。支持：{2}。";
		d["{0} of {1}"] = "{0} / {1}";
	}

	static void UiStrings1( Dictionary<string, string> d )
	{
		d["1 day"] = "1 天";
		d["2 hours"] = "2 小时";
		d["3 days"] = "3 天";
		d["30 days"] = "30 天";
		d["30 min"] = "30 分钟";
		d["7 days"] = "7 天";
		d["A map change is under way"] = "正在切换地图";
		d["A player name to try the prefix with."] = "用于预览前缀的玩家名称。";
		d["Activity"] = "活动";
		d["Actor: name or Steam ID"] = "操作者：名称或 Steam ID";
		d["Add an item, then Enter"] = "输入项目后按 Enter";
		d["Add player"] = "添加玩家";
		d["Already allowed to this player."] = "已对该玩家允许。";
		d["Already being lifted"] = "正在解除中";
		d["Already denied to this player."] = "已对该玩家拒绝。";
		d["Amend"] = "修改";
		d["An effect script, written in the code editor."] = "在代码编辑器中编写的效果脚本。";
		d["Asking for their rank"] = "正在查询其职级";
		d["Backspace: understood"] = "Backspace：知道了";
		d["Balanced defaults for most servers."] = "适用于大多数服务器的均衡默认设置。";
		d["Banned"] = "已封禁";
		d["Block"] = "拦截";
		d["Can't join the server"] = "无法加入服务器";
		d["Can't use voice chat"] = "无法使用语音聊天";
		d["Cancelled"] = "已取消";
		d["Change it at once"] = "立即切换";
		d["Change length"] = "修改时长";
		d["Change the length from when it was issued"] = "从生效时间起修改时长";
		d["Change the reason"] = "修改原因";
		d["Checking..."] = "正在检查...";
		d["Click, then press a key. Escape cancels."] = "点击后按任意键，按 Escape 取消。";
		d["Command failed."] = "命令执行失败。";
		d["Conflict"] = "冲突";
		d["Copies stay on the server; they never travel with the addon."] = "副本仅保存在服务器本地，不会随插件分发。";
		d["Couldn't reach sbox.game. Check the connection, then try again."] = "无法连接 sbox.game。请检查网络后重试。";
		d["Couldn't send request."] = "无法发送请求。";
		d["Countdown"] = "倒计时";
		d["Days older than this are deleted at the next daily cleanup."] = "超过此天数的记录将在下次每日清理时删除。";
		d["Default"] = "默认";
		d["Default ({0})"] = "默认（{0}）";
		d["Default action: what a flag does when its check has none of its own."] = "默认处理方式：当某项检测未单独设置时使用。";
		d["Denied by {0}"] = "由 {0} 拒绝";
		d["Disable all checks when off."] = "关闭时停用所有检测。";
		d["Disable all checks."] = "停用所有检测。";
		d["Display language for this admin menu."] = "此管理菜单的显示语言。";
		d["Distance"] = "距离";
	}

	static void UiStrings2( Dictionary<string, string> d )
	{
		d["Double-click to reset"] = "双击重置";
		d["Each rank's immunity, members and permissions."] = "各职级的免疫等级、成员与权限。";
		d["Earlier"] = "更早";
		d["Effect"] = "生效状态";
		d["Ending"] = "即将到期";
		d["Ends on its own after 30 days."] = "30 天后自动到期。";
		d["Ends on its own after a day."] = "1 天后自动到期。";
		d["Ends on its own after a week."] = "1 周后自动到期。";
		d["Ends on its own after an hour."] = "1 小时后自动到期。";
		d["Every permission the server knows."] = "服务器已知的所有权限。";
		d["Everyone"] = "所有人";
		d["Everyone on the server reloads into this map."] = "服务器上的所有玩家都将重新加载到此地图。";
		d["Everyone on the server reloads, and the map starts over."] = "服务器上的所有玩家都将重新加载，地图将重新开始。";
		d["Everyone without a rank is a player: give a rank from that rank's members."] = "所有无职级用户默认为普通玩家：请在目标职级的成员列表中分配。";
		d["Exemptions"] = "豁免";
		d["Favourite"] = "收藏";
		d["Find a permission to give or deny"] = "搜索要允许或拒绝的权限";
		d["Flags are recorded and staff alerted; nothing is done to anyone."] = "仅记录标记并通知管理员，不对玩家采取任何操作。";
		d["From {0}"] = "继承自 {0}";
		d["Game lent by"] = "游戏借自";
		d["Give it permissions and members once it exists."] = "创建后即可为其配置权限和成员。";
		d["High limits: only blatant abuse is flagged."] = "高阈值：仅标记明显作弊行为。";
		d["Hit"] = "命中";
		d["Hits claimed"] = "客户端上报命中";
		d["Hold key to peek"] = "按住快捷键临时查看";
		d["Hold the menu key to keep the menu open until released."] = "按住菜单键保持打开，松开后自动关闭。";
		d["ID"] = "ID";
		d["IP"] = "IP";
		d["IP ban"] = "封禁 IP";
		d["IP ban permanently"] = "永久封禁 IP";
		d["IP ban: also keeps out players joining from their network address."] = "IP 封禁：同时阻止来自同一网络地址的玩家加入。";
		d["Immunity, inheritance and length limits."] = "免疫等级、继承关系与时长限制。";
		d["Intent only"] = "仅记录意图";
		d["Invalid"] = "无效";
		d["Keep for"] = "保留时长";
		d["Kept on the server"] = "保存在服务器上";
		d["Keys this rank allows or denies, itself or through the ranks it inherits."] = "此职级自身或通过继承允许/拒绝的权限键。";
		d["Last known"] = "最近记录";
		d["Leave out"] = "留空";
		d["Left"] = "离开";
		d["Loading checks..."] = "正在加载检测...";
		d["Loading evidence..."] = "正在加载证据...";
		d["Loading maps"] = "正在加载地图";
		d["Loading rank..."] = "正在加载职级...";
		d["Loading..."] = "加载中...";
		d["Local preferences for this menu."] = "此菜单的本地偏好设置。";
	}

	static void UiStrings3( Dictionary<string, string> d )
	{
		d["Lock player movement while the menu is open."] = "打开菜单时锁定玩家移动。";
		d["Log only"] = "仅记录";
		d["Low limits and lasting strikes: more flags, more false alarms."] = "低阈值与持久违规记录：更多标记，也更容易误报。";
		d["Lowercase letters, digits, - or _; it can't change later."] = "小写字母、数字、- 或 _；创建后不可更改。";
		d["Lowercase, e.g. trusted or senior-mod"] = "小写字母，例如 trusted 或 senior-mod";
		d["Make and edit prefixes"] = "创建和编辑前缀";
		d["Maps isn't running on the server."] = "服务器未运行地图模块。";
		d["Name, e.g. weekend"] = "名称，例如 weekend";
		d["Needs attention"] = "需要处理";
		d["New length (30m, 2h, 7d, perm)"] = "新时长（30m、2h、7d、perm）";
		d["New reason"] = "新原因";
		d["No active issues"] = "当前无异常";
		d["No address known."] = "无已知地址。";
		d["No answer from the server yet."] = "服务器尚未响应。";
		d["No favourite maps yet."] = "暂无收藏地图。";
		d["No maps loaded yet."] = "尚无已加载的地图。";
		d["No maps match."] = "没有匹配的地图。";
		d["No matches for \"{0}\""] = "没有与“{0}”匹配的结果";
		d["No modules match \"{0}\""] = "没有与“{0}”匹配的模块";
		d["No movement was recorded"] = "未记录移动数据";
		d["No name known"] = "未知名称";
		d["No one is banned."] = "当前没有被封禁的玩家。";
		d["No one is gagged."] = "当前没有被禁言的玩家。";
		d["No permissions match"] = "没有匹配的权限";
		d["No rank"] = "无职级";
		d["No ranks"] = "暂无职级";
		d["Nobody has a rank or permissions of their own yet"] = "尚无玩家拥有职级或直接权限";
		d["Nobody has this rank yet"] = "尚无玩家拥有此职级";
		d["Nobody matches \"{0}\""] = "没有与“{0}”匹配的玩家";
		d["None yet"] = "暂无";
		d["Not found"] = "未找到";
		d["Not saved"] = "未保存";
		d["Not set"] = "未设置";
		d["Note"] = "备注";
		d["Nothing given to this player directly: their rank decides. Find a permission above to give or deny it."] = "尚未为此玩家单独设置权限：由其职级决定。请在上方搜索权限进行允许或拒绝。";
		d["Nothing is set for this player."] = "未为此玩家设置此权限。";
		d["Nothing is set on this rank for it."] = "此职级未设置该权限。";
		d["Nothing logged yet."] = "暂无日志记录。";
		d["Nothing matches these filters."] = "没有符合筛选条件的记录。";
		d["Nothing to list."] = "没有可列出的内容。";
		d["Nothing yet. You see only your own actions."] = "暂无记录。您只能看到自己的操作。";
		d["Now"] = "现在";
		d["Only staff with admin.players.ip see this."] = "仅拥有 admin.players.ip 权限的管理员可见。";
		d["Open a player online, or paste a Steam ID"] = "选择在线玩家，或粘贴 Steam ID";
		d["Open {0}"] = "打开 {0}";
		d["Palette"] = "调色板";
	}

	static void UiStrings4( Dictionary<string, string> d )
	{
		d["Permission"] = "权限";
		d["Permissions given to one player directly."] = "直接赋予单个玩家的权限。";
		d["Pick a map to see it here."] = "选择一张地图以在此查看。";
		d["Pick a member first."] = "请先选择一名成员。";
		d["Pick a permission first."] = "请先选择一项权限。";
		d["Pick a player first."] = "请先选择一名玩家。";
		d["Pin: keep it on screen while the menu is closed"] = "固定：关闭菜单时保持显示在屏幕上";
		d["Pitch"] = "俯仰角";
		d["Player: name or Steam ID"] = "玩家：名称或 Steam ID";
		d["Players aren't told why they were stopped, kicked or banned."] = "不向玩家告知拦截、踢出或封禁原因。";
		d["Players who left lately: ban, warn or note them by Steam ID"] = "最近离开的玩家：可通过 Steam ID 封禁、警告或添加备注";
		d["Players' own prefixes"] = "玩家个人前缀";
		d["Pop out: this section in its own window"] = "弹出：在独立窗口中打开此栏目";
		d["Prefix"] = "前缀";
		d["Preparing"] = "正在准备";
		d["Press Ctrl+C to copy"] = "按 Ctrl+C 复制";
		d["Problems"] = "问题";
		d["Puts back every CAnticheat setting saved under this name (Undo restores the current ones)."] = "还原以此名称保存的所有 CAnticheat 设置（撤销可恢复当前设置）。";
		d["Rank ends"] = "职级到期";
		d["Rank's prefix"] = "跟随职级前缀";
		d["Reason: they see it, and it stays in their history"] = "原因：玩家可见，并保留在历史记录中";
		d["Reasons you use are kept here (the last 8)."] = "这里会保留您最近使用过的 8 条原因。";
		d["Reset {0}"] = "重置 {0}";
		d["Retention"] = "保留策略";
		d["Revoked"] = "已撤销";
		d["Rising now"] = "正在升温";
		d["Saves every CAnticheat setting under this name in the server's data folder."] = "将所有 CAnticheat 设置以此名称保存到服务器数据文件夹中。";
		d["Saving..."] = "正在保存...";
		d["Screenshot"] = "截图";
		d["Screenshot captured"] = "已获取截图";
		d["Screenshot: capture failed"] = "截图：捕获失败";
		d["Screenshot: no answer"] = "截图：无响应";
		d["Screenshot: no longer kept"] = "截图：已过期清除";
		d["Screenshot: player left first"] = "截图：玩家已离开";
		d["Screenshot: waiting for player's game…"] = "截图：正在等待玩家客户端响应…";
		d["Search by name or Steam ID (Ctrl+F). A full Steam ID opens that player, online or not."] = "按名称或 Steam ID 搜索（Ctrl+F）。输入完整 Steam ID 可直接打开玩家档案（无论是否在线）。";
		d["Search name, Steam ID, ID, reason or issuer"] = "搜索名称、Steam ID、编号、原因或操作者";
		d["Search these players"] = "搜索这些玩家";
		d["Searching…"] = "搜索中…";
		d["Section"] = "栏目";
		d["Sections"] = "栏目";
		d["Server default ({0})"] = "服务器默认（{0}）";
		d["Settings differ from every preset; pick one to put them all back."] = "当前设置与所有预设均不同；选择一个预设即可恢复。";
		d["Shown on the body tag's type line and in lists."] = "显示在角色名牌的类型行和列表中。";
		d["Shows whether a player has a permission, and which rank or entry decides it."] = "查看玩家是否拥有某项权限，以及由哪个职级或规则决定。";
		d["Start with / to run a command: /kick, /ban …"] = "以 / 开头运行命令：/kick、/ban …";
	}

	static void UiStrings5( Dictionary<string, string> d )
	{
		d["Storage warning"] = "存储警告";
		d["Strikes, alerts, exemptions, export and import."] = "违规计数、警报、豁免、导出和导入。";
		d["Tap to open or close the menu. Function keys are reserved by the game."] = "点按打开或关闭菜单。功能键由游戏保留。";
		d["Target: name or Steam ID"] = "目标：名称或 Steam ID";
		d["Template"] = "模板";
		d["That command is empty or too long."] = "该命令为空或过长。";
		d["The last maps the server loaded"] = "服务器最近加载的地图";
		d["The latest published first"] = "按最新发布排序";
		d["The most played first"] = "按游玩人数最多排序";
		d["The server couldn't send this list."] = "服务器无法发送此列表。";
		d["The server refused it."] = "服务器已拒绝该请求。";
		d["The server's favourite maps"] = "服务器收藏的地图";
		d["The text before the name, such as [VIP]."] = "显示在名称前的文本，例如 [VIP]。";
		d["This is the first page"] = "这已是第一页";
		d["This is the last page"] = "这已是最后一页";
		d["This rank already allows it."] = "此职级已允许该权限。";
		d["This rank already denies it."] = "此职级已拒绝该权限。";
		d["This rank grants nothing yet: show All to allow one"] = "此职级尚未授予任何权限：请切换到“全部”以允许权限";
		d["Unban"] = "解封";
		d["Unfavourite"] = "取消收藏";
		d["Unknown"] = "未知";
		d["Unsupported"] = "不支持";
		d["Until someone takes it away."] = "直到有人手动移除。";
		d["Up to 16 colours like #ff3333, separated by commas; effects read them as palette[0], palette[1]…"] = "最多 16 个颜色（如 #ff3333），以逗号分隔；效果脚本通过 palette[0]、palette[1]… 读取。";
		d["Use simple fades instead of slide animations."] = "使用简单淡入淡出代替滑动动画。";
		d["Version {0}, by {1} ({2})"] = "版本 {0}，作者 {1}（{2}）";
		d["What happened"] = "事件";
		d["What this rank may do."] = "此职级允许执行的操作。";
		d["Where the tag and the name go: %prefix% %name%."] = "标签与名称的位置：%prefix% %name%。";
		d["Whether a player has a permission, and why."] = "检查玩家是否拥有权限及原因。";
		d["Which rank wears which prefix"] = "各职级使用的前缀";
		d["Who holds this rank, and until when."] = "拥有此职级的玩家及到期时间。";
		d["Writes the entries as JSON to the server's data folder (superuser/exports)."] = "将日志以 JSON 格式写入服务器数据文件夹（superuser/exports）。";
		d["Yaw"] = "偏航角";
		d["Your own"] = "自定义";
		d["and {0} more"] = "以及另外 {0} 项";
		d["just now"] = "刚刚";
		d["never"] = "从未";
		d["reported by"] = "举报人";
		d["sbox.game's maps"] = "sbox.game 上的地图";
		d["temporary"] = "临时";
		d["{0} (current)"] = "{0}（当前）";
		d["{0} and {1} more"] = "{0} 等共多出 {1} 人";
		d["{0} is in its own window."] = "“{0}”已在独立窗口中打开。";
		d["↑ ↓ to choose, Enter to pick, Esc to close"] = "↑ ↓ 选择，Enter 确认，Esc 关闭";
	}

	static void UiStrings6( Dictionary<string, string> d )
	{
		d["1 flag in 24 h"] = "24 小时内 1 次标记";
		d["{0} flags in 24 h"] = "24 小时内 {0} 次标记";
		d["Loading a preset needs admin.settings.presets."] = "加载预设需要 admin.settings.presets 权限。";
		d["{0} min ago"] = "{0} 分钟前";
		d["{0} h ago"] = "{0} 小时前";
		d["{0} d ago"] = "{0} 天前";
		d["Catches cheating and abuse with checks you tune, and keeps the evidence."] = "通过可调检测项发现作弊与滥用行为，并保留相关证据。";
		d["Speeds, health, damage, weapons, tools, spawning and game speed per rank; protects higher ranks."] = "按职级设置移动速度、生命值、伤害、武器、工具、生成权限与游戏速度，并保护更高职级。";
		d["Translates the admin menu into 8 languages (English, Russian, Brazilian Portuguese, Simplified Chinese, German, French, Japanese, and Korean)."] = "将管理菜单翻译为 8 种语言（英语、俄语、巴西葡萄牙语、简体中文、德语、法语、日语和韩语）。";
		d["Browse sbox.game's maps, keep favourites, see recent maps, and change the map with a countdown."] = "浏览 sbox.game 地图、管理收藏夹、查看最近地图，并支持倒计时切换地图。";
		d["Slay, freeze, jail, teleport, spectate, god, health, cleanup, map change, server lock, announcements and scheduled actions."] = "处决、冻结、关押、传送、旁观、无敌、生命值、清理、换图、锁定服务器、公告及定时操作。";
		d["Staff-set prefixes before names on the scoreboard, nameplates and a body tag, with animated effects."] = "管理员在计分板、名牌及角色标识中设置名字前缀，支持动态效果。";
		d["Only owners, their buddies and higher ranks may move, tool, damage or remove a prop."] = "仅所有者、好友及更高职级可移动、使用工具、破坏或移除道具。";
	}
}
