/// <summary>Korean (ko) translations for the Superuser admin menu, loaded on demand.</summary>
public static class SuperuserLocaleKo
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
		d["Home"] = "홈";
		d["Players"] = "플레이어";
		d["Bans"] = "차단";
		d["Commands"] = "명령어";
		d["Settings"] = "설정";
		d["Ranks"] = "등급";
		d["Logs"] = "로그";
		d["Modules"] = "모듈";
		d["Maps"] = "맵";
		d["Prefixes"] = "칭호";
		d["CAnticheat"] = "CAnticheat";
		d["Search"] = "검색";
		d["Search sections, players, commands and settings"] = "섹션, 플레이어, 명령어, 설정 검색";
		d["Go to a section, player, command or setting"] = "섹션, 플레이어, 명령어 또는 설정으로 이동";
		d["In its own window: click to bring it to the front"] = "별도 창으로 열려 있음: 클릭하여 앞으로 가져오기";
		d["Bring it back here"] = "여기로 되돌리기";
		d["This section is already in its own window."] = "이 섹션은 이미 별도의 창에서 열려 있습니다.";
		d["This section stopped working"] = "이 섹션이 작동하지 않습니다";
	}

	static void Actions( Dictionary<string, string> d )
	{
		d["Save"] = "저장";
		d["Cancel"] = "취소";
		d["Close"] = "닫기";
		d["Delete"] = "삭제";
		d["Remove"] = "제거";
		d["Add"] = "추가";
		d["Reset"] = "초기화";
		d["Revert"] = "되돌리기";
		d["Retry"] = "다시 시도";
		d["Undo"] = "실행 취소";
		d["Redo"] = "다시 실행";
		d["Open"] = "열기";
		d["Copy"] = "복사";
		d["Clear"] = "지우기";
		d["Clear filters"] = "필터 초기화";
		d["Export"] = "내보내기";
		d["Import"] = "가져오기";
		d["Refresh"] = "새로고침";
		d["Pin"] = "고정";
		d["Unpin"] = "고정 해제";
		d["Maximise"] = "최대화";
		d["Minimise"] = "최소화";
		d["Restore"] = "복원";
		d["Show it"] = "보기";
	}

	static void Home( Dictionary<string, string> d )
	{
		d["Server"] = "서버";
		d["Map"] = "맵";
		d["Uptime"] = "가동 시간";
		d["Staff online"] = "접속 중인 관리자";
		d["Needs you"] = "확인 필요";
		d["Nothing needs you right now"] = "지금 처리할 항목이 없습니다";
		d["Open reports"] = "미처리 신고";
		d["Open reports ({0})"] = "미처리 신고 ({0})";
		d["Handle"] = "처리";
		d["Dismiss"] = "기각";
		d["Recent activity"] = "최근 활동";
		d["All activity"] = "전체 활동";
		d["No staff actions yet"] = "아직 관리자 기록이 없습니다";
		d["Waiting for the server"] = "서버 응답 대기 중";
		d["Unnamed server"] = "이름 없는 서버";
		d["Open player profile"] = "플레이어 프로필 열기";
		d["Handled report #{0}"] = "신고 #{0} 처리 완료";
		d["Dismissed report #{0}"] = "신고 #{0} 기각됨";
		d["Workshop map {0}"] = "창작마당 맵 {0}";
	}

	static void Players( Dictionary<string, string> d )
	{
		d["Online"] = "온라인";
		d["Recently left"] = "최근 퇴장";
		d["Name"] = "이름";
		d["Rank"] = "등급";
		d["Ping"] = "핑";
		d["State"] = "상태";
		d["Playtime"] = "플레이 시간";
		d["Steam ID"] = "Steam ID";
		d["Player"] = "플레이어";
		d["Players on the server now"] = "현재 서버 접속자";
		d["Nobody is online"] = "접속 중인 플레이어가 없습니다";
		d["Nobody left lately"] = "최근 퇴장한 플레이어가 없습니다";
		d["Open profile"] = "프로필 열기";
		d["Back to the players"] = "플레이어 목록으로";
		d["Copy name"] = "이름 복사";
		d["Copy Steam ID"] = "Steam ID 복사";
		d["Kick"] = "추방";
		d["Ban"] = "차단";
		d["Gag"] = "음성 차단";
		d["Warn"] = "경고";
		d["Ban permanently"] = "영구 차단";
		d["Reason"] = "사유";
		d["Recent reasons"] = "최근 사유";
		d["Add note"] = "메모 추가";
		d["Notes"] = "메모";
		d["Warnings"] = "경고 내역";
		d["History"] = "기록";
		d["Moderation"] = "제재";
	}

	static void PlayersProfile( Dictionary<string, string> d )
	{
		d["Connection"] = "연결 정보";
		d["First seen"] = "최초 접속";
		d["Last seen"] = "마지막 접속";
		d["Sessions"] = "세션 수";
		d["Earlier names"] = "이전 닉네임";
		d["Linked accounts"] = "연결된 계정";
		d["Ban-evasion score"] = "차단 우회 점수";
		d["Anticheat flags"] = "안티치트 감지";
		d["In force"] = "적용 중";
		d["Expired"] = "만료됨";
		d["Lifted"] = "해제됨";
		d["Never seen here"] = "접속 기록 없음";
		d["No actions"] = "작업 불가";
		d["No ban or gag in force."] = "적용 중인 차단이나 음성 차단이 없습니다.";
		d["No flags."] = "감지 기록이 없습니다.";
		d["No linked accounts."] = "연결된 계정이 없습니다.";
		d["No notes."] = "메모가 없습니다.";
		d["Nothing on record."] = "기록이 없습니다.";
		d["You can't act on this player"] = "이 플레이어에게 제재를 가할 수 없습니다";
		d["Loading player"] = "플레이어 불러오는 중";
		d["Unknown player"] = "알 수 없는 플레이어";
	}

	static void Bans( Dictionary<string, string> d )
	{
		d["Bans and gags"] = "차단 및 음성 차단";
		d["Gags"] = "음성 차단";
		d["All"] = "전체";
		d["Kind"] = "종류";
		d["By"] = "처리자";
		d["When"] = "일시";
		d["Length"] = "기간";
		d["Time left"] = "남은 시간";
		d["Permanent"] = "영구";
		d["Never ends"] = "만료 없음";
		d["Lift"] = "해제";
		d["Lift ban"] = "차단 해제";
		d["Ungag"] = "음성 차단 해제";
		d["Lifting…"] = "해제 중…";
		d["Reason (optional)"] = "사유 (선택)";
		d["Open player"] = "플레이어 열기";
		d["Show in logs"] = "로그에서 보기";
		d["Search name, Steam ID, reason or issuer"] = "이름, Steam ID, 사유 또는 처리자 검색";
		d["No bans or gags match."] = "일치하는 차단 또는 음성 차단이 없습니다.";
		d["No one is banned or gagged."] = "차단되거나 음성 차단된 플레이어가 없습니다.";
		d["You can't see bans or gags."] = "차단 및 음성 차단 목록을 볼 권한이 없습니다.";
	}

	static void Commands( Dictionary<string, string> d )
	{
		d["Type a command"] = "명령어 입력";
		d["Type a command; Enter runs it"] = "명령어 입력 (Enter로 실행)";
		d["Tab completes   Enter runs   Esc closes"] = "Tab 자동완성   Enter 실행   Esc 닫기";
		d["Search commands"] = "명령어 검색";
		d["Pick a command on the left."] = "왼쪽에서 명령어를 선택하세요.";
		d["No command matches."] = "일치하는 명령어가 없습니다.";
		d["No commands you can run."] = "실행할 수 있는 명령어가 없습니다.";
		d["No command starts like that."] = "해당 문자로 시작하는 명령어가 없습니다.";
		d["Command bar key"] = "명령어 바 단축키";
		d["Optional"] = "선택";
		d["For good"] = "영구";
		d["Any text"] = "임의 텍스트";
		d["A number"] = "숫자";
		d["A whole number"] = "정수";
		d["Name or Steam ID"] = "이름 또는 Steam ID";
		d["Running…"] = "실행 중…";
		d["Done."] = "완료되었습니다.";
		d["Undone."] = "실행 취소되었습니다.";
		d["It didn't work."] = "실행에 실패했습니다.";
	}

	static void Settings( Dictionary<string, string> d )
	{
		d["Menu"] = "메뉴";
		d["Yours alone: kept on this machine."] = "개인 설정: 이 PC에만 저장됩니다.";
		d["Menu key"] = "메뉴 키";
		d["Tap it to open or close the menu. Function keys belong to the game."] = "눌러서 메뉴를 열거나 닫습니다. 기능 키(F1–F12)는 게임 전용입니다.";
		d["Hold the key to peek"] = "길게 눌러 빠르게 보기";
		d["Holding the menu key opens the menu until you let go."] = "메뉴 키를 누르고 있는 동안에만 메뉴가 열립니다.";
		d["Freeze movement while open"] = "메뉴가 열려 있을 때 이동 고정";
		d["Off: you can still walk with the menu open."] = "끄면 메뉴를 연 상태에서도 이동할 수 있습니다.";
		d["Reduce motion"] = "움직임 줄이기";
		d["Fades instead of movement; no glows or counting."] = "이동 애니메이션 대신 페이드를 사용하며 강조 효과와 숫자 카운팅을 끕니다.";
		d["Search settings"] = "설정 검색";
		d["Expand all"] = "모두 펼치기";
		d["Collapse all"] = "모두 접기";
		d["Reset all changed settings in this category, including those hidden by search?"] = "검색으로 숨겨진 항목을 포함하여 이 카테고리에서 변경한 모든 설정을 초기화하시겠습니까?";
		d["Language"] = "언어";
		d["Default language"] = "기본 언어";
		d["Menu language for admins who have not picked their own."] = "개별 언어를 선택하지 않은 관리자에게 적용되는 메뉴 언어입니다.";
		d["Audit"] = "감사";
		d["Days of audit log kept"] = "감사 로그 보관 일수";
		d["Ban evasion"] = "차단 우회";
		d["Days identities are kept"] = "식별 기록 보관 일수";
		d["Alert staff from score"] = "관리자 알림 기준 점수";
		d["Kick from score"] = "자동 추방 기준 점수";
		d["Join alerts"] = "접속 알림";
		d["Alert staff about returning offenders"] = "재방문 위반자 접속 시 관리자에게 알림";
		d["Look back days"] = "조회 기간 (일)";
		d["How to appeal a ban"] = "차단 이의 제기 안내";
	}

	static void Ranks( Dictionary<string, string> d )
	{
		d["New rank"] = "새 등급";
		d["Create rank"] = "등급 만들기";
		d["Delete rank"] = "등급 삭제";
		d["Give rank"] = "등급 부여";
		d["Change rank"] = "등급 변경";
		d["Remove from rank"] = "등급 제거";
		d["Immunity"] = "면역 등급";
		d["Inherits"] = "상속";
		d["Inherit a rank"] = "등급 상속";
		d["Members"] = "구성원";
		d["Permissions"] = "권한";
		d["Limits"] = "제한";
		d["Direct"] = "개별 권한";
		d["Check access"] = "권한 확인";
		d["Allow"] = "허용";
		d["Allowed"] = "허용됨";
		d["Deny"] = "거부";
		d["Denied"] = "거부됨";
		d["Granted"] = "부여됨";
		d["Not granted"] = "부여 안 됨";
		d["No limit"] = "제한 없음";
		d["Longest ban"] = "최대 차단 기간";
		d["Longest gag"] = "최대 음성 차단 기간";
		d["Search members"] = "구성원 검색";
		d["Search permissions"] = "권한 검색";
	}

	static void Logs( Dictionary<string, string> d )
	{
		d["Audit log"] = "감사 로그";
		d["Connections"] = "접속";
		d["Kills"] = "킬";
		d["Spawns"] = "스폰";
		d["Tools"] = "도구";
		d["Actor"] = "실행자";
		d["Target"] = "대상";
		d["Command"] = "명령어";
		d["Outcome"] = "결과";
		d["Details"] = "세부 정보";
		d["Range"] = "기간";
		d["Time (UTC)"] = "시간 (UTC)";
		d["Any command"] = "모든 명령어";
		d["Any outcome"] = "모든 결과";
		d["Last 24 hours"] = "최근 24시간";
		d["Last 7 days"] = "최근 7일";
		d["Last 30 days"] = "최근 30일";
		d["Everything kept"] = "보관된 전체";
		d["Success"] = "성공";
		d["Failed"] = "실패";
		d["Refused"] = "거부됨";
		d["No change"] = "변경 없음";
		d["Retention and export"] = "보관 및 내보내기";
	}

	static void Modules( Dictionary<string, string> d )
	{
		d["Module"] = "모듈";
		d["Source"] = "출처";
		d["Version"] = "버전";
		d["Author"] = "제작자";
		d["Added"] = "추가 기능";
		d["Bundled"] = "기본 탑재";
		d["Workshop"] = "창작마당";
		d["Running"] = "실행 중";
		d["On"] = "켜짐";
		d["Off"] = "꺼짐";
		d["Not installed"] = "미설치";
		d["Needs"] = "필수 모듈";
		d["Needed by"] = "의존 모듈";
		d["Documentation"] = "문서";
		d["Read its guide"] = "가이드 보기";
		d["Back to all modules"] = "전체 모듈로 돌아가기";
		d["Search modules"] = "모듈 검색";
		d["No modules are installed"] = "설치된 모듈이 없습니다";
	}

	static void CAnticheat( Dictionary<string, string> d )
	{
		d["Check"] = "검사 항목";
		d["Flags 24h"] = "24시간 감지";
		d["Last flag"] = "최근 감지";
		d["Recent flags"] = "최근 감지 내역";
		d["No flags yet"] = "아직 감지 내역이 없습니다";
		d["Evidence"] = "증거";
		d["Options"] = "옵션";
		d["CAnticheat options"] = "CAnticheat 옵션";
		d["Sensitivity"] = "민감도";
		d["Lenient"] = "느슨함";
		d["Standard"] = "표준";
		d["Strict"] = "엄격함";
		d["Custom"] = "사용자 지정";
		d["Action"] = "조치";
		d["Strikes"] = "누적 위반";
		d["Dry run"] = "테스트 모드";
		d["Silent"] = "무음 모드";
		d["Alerts"] = "알림";
		d["Advanced"] = "고급";
		d["Screenshots"] = "스크린샷";
		d["Open screenshot"] = "스크린샷 열기";
		d["Export and import"] = "내보내기 및 가져오기";
		d["Last 30 seconds"] = "최근 30초";
		d["Every check rests (CAnticheat off)."] = "모든 검사가 중지되었습니다 (CAnticheat 꺼짐).";
	}

	static void CAnticheatChecks( Dictionary<string, string> d )
	{
		d["Aimbot"] = "에임봇";
		d["pSilent"] = "pSilent";
		d["Silent aim"] = "사일런트 에임";
		d["Triggerbot"] = "트리거봇";
		d["ESP / wallhack"] = "ESP / 월핵";
		d["Ammo"] = "탄약 이상";
		d["Impossible angles"] = "비정상 시야각";
		d["Bait player"] = "미끼 플레이어";
		d["Floods"] = "요청 폭주";
		d["Heartbeat"] = "하트비트";
		d["Honeypots"] = "허니팟";
		d["Join floods"] = "접속 폭주";
		d["Lag blame"] = "렉 유발 감지";
		d["Names"] = "닉네임 검사";
		d["Shot validation"] = "사격 검증";
		d["No spread"] = "무반동/무탄퍼짐";
		d["Visual tampering"] = "화면 변조";
		d["Air jump"] = "공중 점프";
		d["Cameras"] = "카메라";
		d["Prop driving"] = "프롭 조종";
		d["Fake lag"] = "페이크 렉";
		d["Fly and noclip"] = "비행 및 노클립";
		d["Physgun and carry"] = "피즈건 및 운반";
		d["Ownership"] = "소유권 보호";
		d["Prop kills"] = "프롭 킬";
		d["Spawn and dupe guard"] = "스폰 및 복제 보호";
		d["Speed"] = "스피드핵";
		d["Prop surf"] = "프롭 서핑";
		d["Teleport"] = "텔레포트";
		d["Throw speed"] = "투척 속도";
		d["Out of world"] = "맵 이탈";
	}

	static void PrefixesAndMaps( Dictionary<string, string> d )
	{
		d["New prefix"] = "새 칭호";
		d["No prefix"] = "칭호 없음";
		d["Tag"] = "태그";
		d["Tag effect"] = "태그 효과";
		d["Name effect"] = "이름 효과";
		d["Effects"] = "효과";
		d["Presets"] = "프리셋";
		d["Preview as"] = "미리보기 대상";
		d["Custom code"] = "사용자 코드";
		d["Edit the code"] = "코드 편집";
		d["Body tag"] = "바디 태그";
		d["Display"] = "표시";
		d["Playing now"] = "현재 맵";
		d["Change map"] = "맵 변경";
		d["Change the map?"] = "맵을 변경할까요?";
		d["Restart"] = "재시작";
		d["Restart the map?"] = "맵을 재시작할까요?";
		d["Browse"] = "둘러보기";
		d["Favourites"] = "즐겨찾기";
		d["Recent"] = "최근";
		d["Popular"] = "인기";
		d["Trending"] = "급상승";
		d["Newest"] = "최신";
		d["Search sbox.game's maps"] = "sbox.game 맵 검색";
	}

	static void Common( Dictionary<string, string> d )
	{
		d["Loading"] = "불러오는 중";
		d["Loading…"] = "불러오는 중…";
		d["Saving"] = "저장 중";
		d["Saved"] = "저장됨";
		d["Working…"] = "처리 중…";
		d["Asking the server"] = "서버에 요청 중";
		d["None"] = "없음";
		d["Nothing"] = "없음";
		d["Nothing matches"] = "일치하는 항목 없음";
		d["Nothing here yet"] = "아직 항목이 없습니다";
		d["No results"] = "결과 없음";
		d["No players found"] = "플레이어를 찾을 수 없습니다";
		d["Previous page"] = "이전 페이지";
		d["Next page"] = "다음 페이지";
		d["Type to filter"] = "입력하여 필터링";
		d["Warning"] = "경고";
		d["VANISHED"] = "투명 상태";
		d["Press a key"] = "키를 누르세요";
		d["Language set to {0}."] = "언어가 {0}(으)로 설정되었습니다.";
		d["Language reset to server default ({0})."] = "언어가 서버 기본값({0})으로 초기화되었습니다.";
		d["Current language: {0} ({1}). Supported: {2}."] = "현재 언어: {0} ({1}). 지원 언어: {2}.";
		d["{0} of {1}"] = "{0} / {1}";
	}

	static void UiStrings1( Dictionary<string, string> d )
	{
		d["1 day"] = "1일";
		d["2 hours"] = "2시간";
		d["3 days"] = "3일";
		d["30 days"] = "30일";
		d["30 min"] = "30분";
		d["7 days"] = "7일";
		d["A map change is under way"] = "맵 변경이 진행 중입니다";
		d["A player name to try the prefix with."] = "접두사를 테스트할 플레이어 이름입니다.";
		d["Activity"] = "활동";
		d["Actor: name or Steam ID"] = "실행자: 이름 또는 Steam ID";
		d["Add an item, then Enter"] = "항목 입력 후 Enter";
		d["Add player"] = "플레이어 추가";
		d["Already allowed to this player."] = "이 플레이어에게 이미 허용되었습니다.";
		d["Already being lifted"] = "이미 해제 중입니다";
		d["Already denied to this player."] = "이 플레이어에게 이미 거부되었습니다.";
		d["Amend"] = "수정";
		d["An effect script, written in the code editor."] = "코드 편집기에서 작성한 효과 스크립트입니다.";
		d["Asking for their rank"] = "등급 조회 중";
		d["Backspace: understood"] = "Backspace: 확인";
		d["Balanced defaults for most servers."] = "대부분의 서버에 적합한 균형 잡힌 기본값입니다.";
		d["Banned"] = "차단됨";
		d["Block"] = "차단(동작)";
		d["Can't join the server"] = "서버에 참가할 수 없음";
		d["Can't use voice chat"] = "음성 채팅을 사용할 수 없음";
		d["Cancelled"] = "취소됨";
		d["Change it at once"] = "즉시 변경";
		d["Change length"] = "기간 변경";
		d["Change the length from when it was issued"] = "적용 시점 기준 기간 변경";
		d["Change the reason"] = "사유 변경";
		d["Checking..."] = "확인 중...";
		d["Click, then press a key. Escape cancels."] = "클릭한 뒤 키를 누르세요. Esc로 취소합니다.";
		d["Command failed."] = "명령 실행에 실패했습니다.";
		d["Conflict"] = "충돌";
		d["Copies stay on the server; they never travel with the addon."] = "사본은 서버에만 저장되며 애드온과 함께 배포되지 않습니다.";
		d["Couldn't reach sbox.game. Check the connection, then try again."] = "sbox.game에 연결할 수 없습니다. 연결을 확인한 뒤 다시 시도하세요.";
		d["Couldn't send request."] = "요청을 보낼 수 없습니다.";
		d["Countdown"] = "카운트다운";
		d["Days older than this are deleted at the next daily cleanup."] = "이 기간보다 오래된 기록은 다음 일일 정리 시 삭제됩니다.";
		d["Default"] = "기본값";
		d["Default ({0})"] = "기본값 ({0})";
		d["Default action: what a flag does when its check has none of its own."] = "검사에 개별 동작이 없을 때 적용되는 기본 동작입니다.";
		d["Denied by {0}"] = "{0}에서 거부됨";
		d["Disable all checks when off."] = "끄면 모든 검사를 비활성화합니다.";
		d["Disable all checks."] = "모든 검사를 비활성화합니다.";
		d["Display language for this admin menu."] = "이 관리자 메뉴의 표시 언어입니다.";
		d["Distance"] = "거리";
	}

	static void UiStrings2( Dictionary<string, string> d )
	{
		d["Double-click to reset"] = "더블 클릭하여 초기화";
		d["Each rank's immunity, members and permissions."] = "각 등급의 면역, 구성원 및 권한을 관리합니다.";
		d["Earlier"] = "이전";
		d["Effect"] = "효과";
		d["Ending"] = "만료 임박";
		d["Ends on its own after 30 days."] = "30일 후 자동으로 만료됩니다.";
		d["Ends on its own after a day."] = "1일 후 자동으로 만료됩니다.";
		d["Ends on its own after a week."] = "1주일 후 자동으로 만료됩니다.";
		d["Ends on its own after an hour."] = "1시간 후 자동으로 만료됩니다.";
		d["Every permission the server knows."] = "서버에 등록된 모든 권한입니다.";
		d["Everyone"] = "모두";
		d["Everyone on the server reloads into this map."] = "서버의 모든 플레이어가 이 맵으로 다시 로드됩니다.";
		d["Everyone on the server reloads, and the map starts over."] = "서버의 모든 플레이어가 다시 로드되고 맵이 처음부터 시작됩니다.";
		d["Everyone without a rank is a player: give a rank from that rank's members."] = "등급이 없는 모든 사용자는 일반 플레이어입니다. 해당 등급의 구성원 목록에서 부여하세요.";
		d["Exemptions"] = "예외";
		d["Favourite"] = "즐겨찾기";
		d["Find a permission to give or deny"] = "허용하거나 거부할 권한 검색";
		d["Flags are recorded and staff alerted; nothing is done to anyone."] = "감지를 기록하고 관리자에게 알리지만 플레이어에게 조치는 취하지 않습니다.";
		d["From {0}"] = "{0}에서 상속";
		d["Game lent by"] = "게임 공유자";
		d["Give it permissions and members once it exists."] = "생성한 뒤 권한과 구성원을 설정할 수 있습니다.";
		d["High limits: only blatant abuse is flagged."] = "높은 기준: 명백한 악용만 감지합니다.";
		d["Hit"] = "명중";
		d["Hits claimed"] = "보고된 명중";
		d["Hold key to peek"] = "키를 길게 눌러 미리 보기";
		d["Hold the menu key to keep the menu open until released."] = "메뉴 키를 누르고 있는 동안 메뉴를 열어 둡니다.";
		d["ID"] = "ID";
		d["IP"] = "IP";
		d["IP ban"] = "IP 차단";
		d["IP ban permanently"] = "영구 IP 차단";
		d["IP ban: also keeps out players joining from their network address."] = "IP 차단: 같은 네트워크 주소로 접속하는 플레이어도 차단합니다.";
		d["Immunity, inheritance and length limits."] = "면역, 상속 및 기간 제한을 설정합니다.";
		d["Intent only"] = "의도만 기록";
		d["Invalid"] = "잘못됨";
		d["Keep for"] = "보관 기간";
		d["Kept on the server"] = "서버에 보관됨";
		d["Keys this rank allows or denies, itself or through the ranks it inherits."] = "이 등급이 직접 또는 상속으로 허용하거나 거부하는 권한 키입니다.";
		d["Last known"] = "마지막 확인";
		d["Leave out"] = "생략";
		d["Left"] = "퇴장";
		d["Loading checks..."] = "검사 목록 불러오는 중...";
		d["Loading evidence..."] = "증거 불러오는 중...";
		d["Loading maps"] = "맵 불러오는 중";
		d["Loading rank..."] = "등급 불러오는 중...";
		d["Loading..."] = "불러오는 중...";
		d["Local preferences for this menu."] = "이 메뉴의 로컬 환경설정입니다.";
	}

	static void UiStrings3( Dictionary<string, string> d )
	{
		d["Lock player movement while the menu is open."] = "메뉴가 열려 있는 동안 플레이어 이동을 잠급니다.";
		d["Log only"] = "기록만";
		d["Low limits and lasting strikes: more flags, more false alarms."] = "낮은 기준과 긴 위반 유지: 감지가 늘지만 오탐도 늘어납니다.";
		d["Lowercase letters, digits, - or _; it can't change later."] = "소문자, 숫자, -, _만 가능하며 나중에 변경할 수 없습니다.";
		d["Lowercase, e.g. trusted or senior-mod"] = "소문자, 예: trusted 또는 senior-mod";
		d["Make and edit prefixes"] = "접두사 생성 및 편집";
		d["Maps isn't running on the server."] = "서버에서 맵 모듈이 실행 중이지 않습니다.";
		d["Name, e.g. weekend"] = "이름, 예: weekend";
		d["Needs attention"] = "확인 필요";
		d["New length (30m, 2h, 7d, perm)"] = "새 기간 (30m, 2h, 7d, perm)";
		d["New reason"] = "새 사유";
		d["No active issues"] = "활성 문제 없음";
		d["No address known."] = "알려진 주소가 없습니다.";
		d["No answer from the server yet."] = "서버로부터 아직 응답이 없습니다.";
		d["No favourite maps yet."] = "즐겨찾는 맵이 아직 없습니다.";
		d["No maps loaded yet."] = "아직 불러온 맵이 없습니다.";
		d["No maps match."] = "일치하는 맵이 없습니다.";
		d["No matches for \"{0}\""] = "\"{0}\"에 대한 검색 결과 없음";
		d["No modules match \"{0}\""] = "\"{0}\"과(와) 일치하는 모듈 없음";
		d["No movement was recorded"] = "기록된 이동이 없습니다";
		d["No name known"] = "알려진 이름 없음";
		d["No one is banned."] = "차단된 플레이어가 없습니다.";
		d["No one is gagged."] = "음성 차단된 플레이어가 없습니다.";
		d["No permissions match"] = "일치하는 권한 없음";
		d["No rank"] = "등급 없음";
		d["No ranks"] = "등급 없음";
		d["Nobody has a rank or permissions of their own yet"] = "등급이나 개별 권한이 있는 플레이어가 아직 없습니다";
		d["Nobody has this rank yet"] = "이 등급을 가진 플레이어가 아직 없습니다";
		d["Nobody matches \"{0}\""] = "\"{0}\"과(와) 일치하는 플레이어 없음";
		d["None yet"] = "아직 없음";
		d["Not found"] = "찾을 수 없음";
		d["Not saved"] = "저장되지 않음";
		d["Not set"] = "설정 안 됨";
		d["Note"] = "메모";
		d["Nothing given to this player directly: their rank decides. Find a permission above to give or deny it."] = "이 플레이어에게 직접 설정된 권한이 없습니다. 등급 권한이 적용됩니다. 위에서 권한을 검색해 허용하거나 거부하세요.";
		d["Nothing is set for this player."] = "이 플레이어에게 설정된 항목이 없습니다.";
		d["Nothing is set on this rank for it."] = "이 등급에 설정된 항목이 없습니다.";
		d["Nothing logged yet."] = "기록된 로그가 아직 없습니다.";
		d["Nothing matches these filters."] = "이 필터와 일치하는 항목이 없습니다.";
		d["Nothing to list."] = "표시할 항목이 없습니다.";
		d["Nothing yet. You see only your own actions."] = "아직 항목이 없습니다. 본인의 작업만 표시됩니다.";
		d["Now"] = "현재";
		d["Only staff with admin.players.ip see this."] = "admin.players.ip 권한이 있는 관리자만 볼 수 있습니다.";
		d["Open a player online, or paste a Steam ID"] = "온라인 플레이어를 열거나 Steam ID를 붙여넣으세요";
		d["Open {0}"] = "{0} 열기";
		d["Palette"] = "팔레트";
	}

	static void UiStrings4( Dictionary<string, string> d )
	{
		d["Permission"] = "권한";
		d["Permissions given to one player directly."] = "특정 플레이어에게 직접 부여된 권한입니다.";
		d["Pick a map to see it here."] = "맵을 선택하면 여기에 표시됩니다.";
		d["Pick a member first."] = "먼저 구성원을 선택하세요.";
		d["Pick a permission first."] = "먼저 권한을 선택하세요.";
		d["Pick a player first."] = "먼저 플레이어를 선택하세요.";
		d["Pin: keep it on screen while the menu is closed"] = "고정: 메뉴를 닫아도 화면에 유지";
		d["Pitch"] = "피치";
		d["Player: name or Steam ID"] = "플레이어: 이름 또는 Steam ID";
		d["Players aren't told why they were stopped, kicked or banned."] = "차단, 추방 또는 정지 사유를 플레이어에게 알리지 않습니다.";
		d["Players who left lately: ban, warn or note them by Steam ID"] = "최근 퇴장한 플레이어: Steam ID로 차단, 경고 또는 메모 작성";
		d["Players' own prefixes"] = "플레이어 개인 접두사";
		d["Pop out: this section in its own window"] = "새 창으로 분리";
		d["Prefix"] = "접두사";
		d["Preparing"] = "준비 중";
		d["Press Ctrl+C to copy"] = "Ctrl+C를 눌러 복사";
		d["Problems"] = "문제";
		d["Puts back every CAnticheat setting saved under this name (Undo restores the current ones)."] = "이 이름으로 저장된 모든 CAnticheat 설정을 복원합니다(실행 취소로 현재 설정 복구).";
		d["Rank ends"] = "등급 만료";
		d["Rank's prefix"] = "등급 접두사";
		d["Reason: they see it, and it stays in their history"] = "사유: 플레이어에게 표시되며 기록에 남습니다";
		d["Reasons you use are kept here (the last 8)."] = "최근 사용한 사유 8개가 여기에 보관됩니다.";
		d["Reset {0}"] = "{0} 초기화";
		d["Retention"] = "보관";
		d["Revoked"] = "철회됨";
		d["Rising now"] = "인기 급상승";
		d["Saves every CAnticheat setting under this name in the server's data folder."] = "모든 CAnticheat 설정을 이 이름으로 서버 데이터 폴더에 저장합니다.";
		d["Saving..."] = "저장 중...";
		d["Screenshot"] = "스크린샷";
		d["Screenshot captured"] = "스크린샷 캡처됨";
		d["Screenshot: capture failed"] = "스크린샷: 캡처 실패";
		d["Screenshot: no answer"] = "스크린샷: 응답 없음";
		d["Screenshot: no longer kept"] = "스크린샷: 보관 만료";
		d["Screenshot: player left first"] = "스크린샷: 플레이어가 먼저 퇴장함";
		d["Screenshot: waiting for player's game…"] = "스크린샷: 플레이어 게임 응답 대기 중…";
		d["Search by name or Steam ID (Ctrl+F). A full Steam ID opens that player, online or not."] = "이름 또는 Steam ID로 검색(Ctrl+F). 전체 Steam ID를 입력하면 오프라인 플레이어도 바로 엽니다.";
		d["Search name, Steam ID, ID, reason or issuer"] = "이름, Steam ID, ID, 사유 또는 실행자 검색";
		d["Search these players"] = "이 플레이어 검색";
		d["Searching…"] = "검색 중…";
		d["Section"] = "섹션";
		d["Sections"] = "섹션";
		d["Server default ({0})"] = "서버 기본값 ({0})";
		d["Settings differ from every preset; pick one to put them all back."] = "설정이 모든 프리셋과 다릅니다. 프리셋을 선택하면 초기화됩니다.";
		d["Shown on the body tag's type line and in lists."] = "바디 태그 유형 줄과 목록에 표시됩니다.";
		d["Shows whether a player has a permission, and which rank or entry decides it."] = "플레이어의 권한 보유 여부와 이를 결정하는 등급 또는 항목을 표시합니다.";
		d["Start with / to run a command: /kick, /ban …"] = "/로 시작해 명령을 실행하세요: /kick, /ban …";
	}

	static void UiStrings5( Dictionary<string, string> d )
	{
		d["Storage warning"] = "저장소 경고";
		d["Strikes, alerts, exemptions, export and import."] = "위반 횟수, 알림, 예외, 내보내기 및 가져오기.";
		d["Tap to open or close the menu. Function keys are reserved by the game."] = "눌러서 메뉴를 열거나 닫습니다. 기능 키는 게임에서 예약되어 있습니다.";
		d["Target: name or Steam ID"] = "대상: 이름 또는 Steam ID";
		d["Template"] = "템플릿";
		d["That command is empty or too long."] = "명령이 비어 있거나 너무 깁니다.";
		d["The last maps the server loaded"] = "서버가 최근 불러온 맵";
		d["The latest published first"] = "최신 게시순";
		d["The most played first"] = "최다 플레이순";
		d["The server couldn't send this list."] = "서버가 이 목록을 보낼 수 없습니다.";
		d["The server refused it."] = "서버가 요청을 거부했습니다.";
		d["The server's favourite maps"] = "서버의 즐겨찾는 맵";
		d["The text before the name, such as [VIP]."] = "이름 앞에 표시할 텍스트입니다(예: [VIP]).";
		d["This is the first page"] = "첫 번째 페이지입니다";
		d["This is the last page"] = "마지막 페이지입니다";
		d["This rank already allows it."] = "이 등급은 이미 허용하고 있습니다.";
		d["This rank already denies it."] = "이 등급은 이미 거부하고 있습니다.";
		d["This rank grants nothing yet: show All to allow one"] = "이 등급에 부여된 권한이 아직 없습니다. '모두'에서 허용하세요";
		d["Unban"] = "차단 해제";
		d["Unfavourite"] = "즐겨찾기 해제";
		d["Unknown"] = "알 수 없음";
		d["Unsupported"] = "지원되지 않음";
		d["Until someone takes it away."] = "누군가 해제할 때까지 유지됩니다.";
		d["Up to 16 colours like #ff3333, separated by commas; effects read them as palette[0], palette[1]…"] = "#ff3333 형식의 색상을 쉼표로 구분해 최대 16개까지 입력합니다. 효과에서 palette[0], palette[1]…로 읽습니다.";
		d["Use simple fades instead of slide animations."] = "슬라이드 애니메이션 대신 단순 페이드를 사용합니다.";
		d["Version {0}, by {1} ({2})"] = "버전 {0}, 제작 {1} ({2})";
		d["What happened"] = "내용";
		d["What this rank may do."] = "이 등급이 할 수 있는 작업입니다.";
		d["Where the tag and the name go: %prefix% %name%."] = "태그와 이름의 배치: %prefix% %name%.";
		d["Whether a player has a permission, and why."] = "플레이어의 권한 보유 여부와 이유를 확인합니다.";
		d["Which rank wears which prefix"] = "각 등급이 사용하는 접두사";
		d["Who holds this rank, and until when."] = "이 등급의 구성원과 만료 시점입니다.";
		d["Writes the entries as JSON to the server's data folder (superuser/exports)."] = "서버 데이터 폴더(superuser/exports)에 JSON으로 내보냅니다.";
		d["Yaw"] = "요";
		d["Your own"] = "사용자 지정";
		d["and {0} more"] = "외 {0}개";
		d["just now"] = "방금 전";
		d["never"] = "없음";
		d["reported by"] = "신고자:";
		d["sbox.game's maps"] = "sbox.game의 맵";
		d["temporary"] = "임시";
		d["{0} (current)"] = "{0} (현재)";
		d["{0} and {1} more"] = "{0} 외 {1}명";
		d["{0} is in its own window."] = "{0}이(가) 별도 창에서 열려 있습니다.";
		d["↑ ↓ to choose, Enter to pick, Esc to close"] = "↑ ↓ 선택, Enter 확인, Esc 닫기";
	}

	static void UiStrings6( Dictionary<string, string> d )
	{
		d["1 flag in 24 h"] = "24시간 내 감지 1건";
		d["{0} flags in 24 h"] = "24시간 내 감지 {0}건";
		d["Loading a preset needs admin.settings.presets."] = "프리셋을 불러오려면 admin.settings.presets 권한이 필요합니다.";
		d["{0} min ago"] = "{0}분 전";
		d["{0} h ago"] = "{0}시간 전";
		d["{0} d ago"] = "{0}일 전";
		d["Catches cheating and abuse with checks you tune, and keeps the evidence."] = "조정 가능한 검사로 치트와 악용을 감지하고 증거를 보관합니다.";
		d["Speeds, health, damage, weapons, tools, spawning and game speed per rank; protects higher ranks."] = "등급별 이동 속도, 체력, 피해, 무기, 도구, 소환 및 게임 속도를 설정하고 상위 등급을 보호합니다.";
		d["Translates the admin menu into 8 languages (English, Russian, Brazilian Portuguese, Simplified Chinese, German, French, Japanese, and Korean)."] = "관리자 메뉴를 8개 언어(영어, 러시아어, 브라질 포르투갈어, 중국어 간체, 독일어, 프랑스어, 일본어, 한국어)로 번역합니다.";
		d["Browse sbox.game's maps, keep favourites, see recent maps, and change the map with a countdown."] = "sbox.game 맵 탐색, 즐겨찾기, 최근 맵 확인 및 카운트다운 맵 변경을 지원합니다.";
		d["Slay, freeze, jail, teleport, spectate, god, health, cleanup, map change, server lock, announcements and scheduled actions."] = "처치, 동결, 수감, 텔레포트, 관전, 무적, 체력 설정, 정리, 맵 변경, 서버 잠금, 공지 및 예약 작업을 제공합니다.";
		d["Staff-set prefixes before names on the scoreboard, nameplates and a body tag, with animated effects."] = "점수판, 이름표 및 캐릭터 태그의 이름 앞에 애니메이션 효과가 적용된 관리자 지정 접두사를 표시합니다.";
		d["Only owners, their buddies and higher ranks may move, tool, damage or remove a prop."] = "소유자, 허용된 친구 및 상위 등급만 프롭을 이동, 도구 사용, 손상 또는 제거할 수 있습니다.";
	}
}
