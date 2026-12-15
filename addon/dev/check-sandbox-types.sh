#!/bin/bash
# Fails when a Sandbox game type is named outside the Sandbox adapters (Assets/Code/Sandbox/), the Sandbox-only
# modules and a module's own Sandbox folder (Assets/Modules/<Name>/Sandbox/: its Sandbox-only parts, e.g. CAnticheat's
# Sandbox checks), so Core, the generic engine layer and every other module stay usable without Sandbox. Comments and string
# literals are ignored. Player and Permissions are also common member names (SuperuserArguments.Player,
# SuperuserGroup.Permissions), so for those two only type-like uses count: Player p, <Player>, new Player, : Player,
# is/as Player, Permissions.Has/Admin/All/Allows/Refresh.
cd "$(dirname "$0")/.." || exit 2
sandbox_only_modules="Gameplay PropProtection PlayerCommands Prefixes"
strict='PlayerData|PlayerCarry|PlayerCarryEvent|PlayerInventory|PlayerDiedParams|PlayerDamageParams|ServerSettings|SandboxVoice|GameManager|BanSystem|ConnectingEvent|IConnectionEvents|ISpawnEvents|ISpawner|IPhysgunEvent|ICarryEvent|IToolActionEvents|IToolgunEvent|IAdminEvents|AdminActionEvent|IPlayerEvents|ICleanupEvents|CleanupSystem|IUndoEvents|UndoSystem|ISaveEvents|IControlEvents|IExplosionEvents|IContextMenuEvent|IMenuBarEvent|IHudEvents|Global|ToolMode|ToolInput|Physgun|BaseSandboxWeapon|Scoreboard|ScoreboardRow|Nameplate|SpawnMenuHost|UISheet|UIButton|UIDropdown|UIModal|UISlider|UICheckbox|DrivenProp|CameraEntity|GamePreferences'
both='Player|Permissions'
pattern="(^|[^.\w])($strict)\b|<\s*($both)\s*>|\b($both)\s+[a-z_]\w*\s*[=;,)]|[:,]\s*($both)\b(?!\s*\()|\bnew\s+($both)\b|\b(is|as)\s+($both)\b|(^|[^.\w])Permissions\s*\.\s*(Has|Admin|All|Allows|Refresh)\b"
excludes=( -not -path 'Assets/Code/Sandbox/*' -not -path 'Assets/Modules/*/Sandbox/*' )
for module in $sandbox_only_modules; do excludes+=( -not -path "Assets/Modules/$module/*" ); done
status=0
while IFS= read -r file; do
	hits=$(sed -E -e 's/"([^"\\]|\\.)*"/""/g' -e 's://.*$::' "$file" | grep -nP "$pattern")
	if [ -n "$hits" ]; then
		echo "$file names a Sandbox type:"
		echo "$hits" | sed 's/^/  /'
		status=1
	fi
done < <(find Assets -name '*.csx' "${excludes[@]}" | sort)
[ $status -eq 0 ] && echo "No Sandbox types outside Assets/Code/Sandbox/ and the Sandbox-only modules."
exit $status
