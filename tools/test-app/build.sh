#!/usr/bin/env bash
# Builds a copy of the app that a made-up dancer uses instead of the webcam. See README.md.
# Run it in Git Bash:  bash tools/test-app/build.sh
set -euo pipefail
here=$(cd "$(dirname "$0")" && pwd)
unity=$(cd "$here/../../unity" && pwd)
work="$(cygpath -u "$TEMP")/ProjectAwesomeTest"
copy="$work/copy"
version=$(sed -n 's/^m_EditorVersion: //p' "$unity/ProjectSettings/ProjectVersion.txt" | tr -d '\r')
editor="/c/Program Files/Unity $version/Editor/Unity.exe"
[ -f "$editor" ] || { echo "Unity is not at $editor"; exit 1; }
[ -d "$unity/Packages/com.github.homuler.mediapipe" ] || { echo "Run tools/get-mediapipe.ps1 first"; exit 1; }

# The big parts, which hardly ever change, are copied only once.
mkdir -p "$copy/Assets"
[ -d "$copy/Packages" ] || cp -r "$unity/Packages" "$copy/"
[ -d "$copy/Assets/StreamingAssets" ] || cp -r "$unity/Assets/StreamingAssets" "$copy/Assets/"
cp "$unity"/Packages/*.json "$copy/Packages/"
cp -r "$unity/ProjectSettings" "$copy/"
cp "$unity/Assets/StreamingAssets/settings.json" "$copy/Assets/StreamingAssets/"
cp -r "$unity/Assets/StreamingAssets/tracks" "$copy/Assets/StreamingAssets/"
for part in App Core Editor Resources; do
    mkdir -p "$copy/Assets/$part"
    # What has gone from the project must go from the copy too. (Its .meta files are kept, for metas.sh.)
    (cd "$copy/Assets/$part" && find . -type f ! -name '*.meta') | while read -r file; do
        [ -f "$unity/Assets/$part/$file" ] || rm "$copy/Assets/$part/$file"
    done
    cp -r "$unity/Assets/$part/." "$copy/Assets/$part/"
done
cp "$here/Dancer.cs" "$copy/Assets/App/"

# Never open the real webcam.
app="$copy/Assets/App/App.cs"
sed -i 's|^\( *\)_webcam\.Begin(settings);|\1// The test app has no webcam.|' "$app"
if ! grep -q '// The test app has no webcam' "$app" || grep -q '\.Begin(' "$app"; then
    echo "Stopped: could not take the webcam out of App.cs. Has the line that starts it changed?"; exit 1
fi
# A name of its own, so that test recordings are not saved among the user's.
settings="$copy/ProjectSettings/ProjectSettings.asset"
sed -i 's/^\( *productName:\).*/\1 Project Awesome Test/' "$settings"
grep -q 'productName: Project Awesome Test' "$settings" || { echo "Stopped: could not rename the test app"; exit 1; }

code=0
"$editor" -batchmode -projectPath "$(cygpath -w "$copy")" -executeMethod ProjectAwesome.Editor.BuildApp.Build \
    -buildTo "$(cygpath -w "$work/app/test.exe")" -logFile "$(cygpath -w "$work/build.log")" || code=$?
grep -E 'error CS|warning CS|Shader error|Shader warning|^Build (Succeeded|Failed)|Exception' "$work/build.log" | grep -v mediapipe | sort -u | head -30 || true
[ $code = 0 ] || echo "The build failed ($code). See $(cygpath -m "$work/build.log")"
exit $code
