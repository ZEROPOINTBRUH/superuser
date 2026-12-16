#!/bin/bash
# Run with this project's editor open. A working play session can still have an incomplete Workshop manifest.
set -euo pipefail
cd "$(dirname "$0")/.."
export LC_ALL=C
engine=${FACEPUNCH_ENGINE:-}
if [[ ! -f "$engine/bin/managed/sbox-cli.dll" && ! -x "$engine/bin/managed/sbox-cli" ]]; then
	engine="$HOME/.local/share/Steam/steamapps/common/sbox"
fi
cli=("$engine/bin/managed/sbox-cli")
if [[ ! -x ${cli[0]} ]]; then
	cli=("$(command -v dotnet || echo "$HOME/.dotnet/dotnet")" "${cli[0]}.dll")
fi
preview=$("${cli[@]}" --call publishing_preview)
report=$(jq -er '.ReportPath' <<<"$preview")
jq -e 'if (.Errors | length) > 0 then error(.Errors | join("\n")) else .IncludedCount > 0 end' "$report" >/dev/null

# Workshop lowercases paths. Check sizes too: an older file with the same name can otherwise look current.
expected=$(find Assets -type f \( -iname '*.csx' -o -iname '*.scss' \) -printf '%P\t%s\n' | tr '[:upper:]' '[:lower:]' | sort)
included=$(jq -r '.Included[] | select(.Path | test("\\.(csx|scss)$"; "i")) | [(.Path | ascii_downcase), .Bytes] | @tsv' "$report" | sort)
if ! diff -u --label 'local scripts and styles' --label 'publish preview' <(printf '%s\n' "$expected") <(printf '%s\n' "$included"); then
	echo 'Do not publish. Restart the editor to rebuild its asset list, then check again.' >&2
	exit 1
fi
echo "Publish preview matches all $(wc -l <<<"$expected") scripts and styles."
