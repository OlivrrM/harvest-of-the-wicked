#!/usr/bin/env bash
# Runs a static editor method of this project in Unity 5.4 batch mode.
#   tools/unity-batch.sh HotW.EditorTools.ProjectSetup.Run [logfile]
#   tools/unity-batch.sh HotW.EditorTools.BuildTools.BuildWindows
# Unity 5.4.1's web services crash the editor on modern Windows; a dead proxy keeps them offline.
set -u
HERE="$(cd "$(dirname "$0")/.." && pwd)"
UNITY="${UNITY:-C:/Program Files/Unity/Editor/Unity.exe}"
LOG="${2:-$HERE/Temp/unity-batch.log}"
export HTTP_PROXY=http://127.0.0.1:9 HTTPS_PROXY=http://127.0.0.1:9
"$UNITY" -batchmode -nographics -quit -projectPath "$HERE" -executeMethod "$1" -logFile "$LOG"
code=$?
grep -E "error CS|Exception|HotW:" "$LOG" | head -40
exit $code
