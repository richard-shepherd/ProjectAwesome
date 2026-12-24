#!/usr/bin/env bash
# Runs the test app once for each list of steps named, side by side. See README.md.
#   bash tools/test-app/run.sh paint love
# A name stands for steps/<name>.txt here. A path to a list kept elsewhere works too.
# To measure frame rates, run one list alone.
set -uo pipefail
here=$(cd "$(dirname "$0")" && pwd)
work="$(cygpath -u "$TEMP")/ProjectAwesomeTest"
[ $# -gt 0 ] || { echo "Which steps? There are: $(cd "$here/steps" && ls | sed 's/\.txt$//' | tr '\n' ' ')"; exit 1; }
[ -f "$work/app/test.exe" ] || { echo "Run build.sh first"; exit 1; }

run() {
    local steps="$here/steps/$1.txt" name code=0
    [ -f "$steps" ] || steps="$1"
    [ -f "$steps" ] || { echo "$1: no such steps"; return 1; }
    name=$(basename "$steps" .txt)
    local out="$work/out/$name" shown
    shown=$(cygpath -m "$out")
    mkdir -p "$out"
    rm -f "$out"/*.png "$out"/*.raw "$out/fps.txt" "$out/log.txt"
    timeout 180 "$work/app/test.exe" -screen-fullscreen 0 -screen-width "${WIDTH:-1280}" -screen-height "${HEIGHT:-720}" \
        -steps "$(cygpath -w "$steps")" -out "$(cygpath -w "$out")" -logFile "$(cygpath -w "$out/log.txt")" >/dev/null 2>&1 || code=$?
    python "$(cygpath -w "$here/png.py")" "$(cygpath -w "$out")" || code=1
    case $code in
        0) echo "$name: fine. $shown" ;;
        124) echo "$name: STOPPED after 180 s. $shown" ;;
        *) echo "$name: FAILED ($code). $shown" ;;
    esac
    [ -f "$out/fps.txt" ] && cat "$out/fps.txt"
    [ $code = 0 ] || grep -E 'Exception|^TEST' "$out/log.txt" | sort | uniq -c | head -5
    return $code
}

jobs=()
for name in "$@"; do run "$name" & jobs+=($!); done
failed=0
for job in "${jobs[@]}"; do wait "$job" || failed=1; done
exit $failed
