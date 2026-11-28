#!/usr/bin/env bash
# Runs a static editor method headless. Usage: tools/unity-exec.sh Namespace.Class.Method [extra args]
UNITY="/d/Unity/6000.3.29f1/Editor/Unity.exe"
PROJ="D:\BunnyTrail\Game\BunnyTrail\BunnyTrail"
mkdir -p /d/BunnyTrail/Game/BunnyTrail/tools/out
M="$1"; shift
"$UNITY" -batchmode -quit -projectPath "$PROJ" -executeMethod "$M" -logFile "D:\BunnyTrail\Game\BunnyTrail\tools\out\exec.log" "$@"
code=$?
grep -E "error CS|Exception|\[BT\]|Error:" /d/BunnyTrail/Game/BunnyTrail/tools/out/exec.log | grep -v "^UnityEngine" | head -60
echo "exit=$code"
exit $code
