#!/usr/bin/env bash
# Copies the .meta files that Unity made in the test copy back to the project, for files that have none yet.
# Run it after build.sh, and before committing new files:  bash tools/test-app/metas.sh
set -euo pipefail
unity=$(cd "$(dirname "$0")/../../unity/Assets" && pwd)
copy="$(cygpath -u "$TEMP")/ProjectAwesomeTest/copy/Assets"
cd "$unity"
find App App/* Core Core/* Editor Editor/* Resources Resources/* StreamingAssets/tracks/* ! -name '*.meta' | sort -u | while read -r file; do
    [ -f "$file.meta" ] && continue
    if [ -f "$copy/$file.meta" ]; then cp "$copy/$file.meta" "$file.meta"; echo "Added $file.meta"
    else echo "No .meta for $file yet: run build.sh first"; fi
done
