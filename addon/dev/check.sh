#!/bin/bash
# Every offline check, in order: the engine-free tests (Tools/SuperuserTests), the compile of every script against the
# installed s&box with the Breen lint (Tools/SuperuserCompile, Fixtures/ included as on the VM) and the Sandbox-type
# layering check. Runs them all and exits 1 if any failed. Options go to the compile check (e.g. --no-lint).
cd "$(dirname "$0")/.." || exit 2
dotnet=$(command -v dotnet || echo "$HOME/.dotnet/dotnet")
status=0

echo "== Engine-free tests"
tests=$(cd Tools/SuperuserTests && "$dotnet" run 2>&1) || status=1
grep -v '^pass ' <<<"$tests"

echo "== Compile against the installed s&box"
(cd Tools/SuperuserCompile && "$dotnet" run -- --fixtures "$@") || status=1

echo "== Sandbox types"
bash dev/check-sandbox-types.sh || status=1

[ $status -eq 0 ] && echo "All checks passed." || echo "Some checks failed."
exit $status
