#!/usr/bin/env bash
# Runs EditMode tests headless. Usage: tools/unity-tests.sh
UNITY="/d/Unity/6000.3.29f1/Editor/Unity.exe"
PROJ="D:\BunnyTrail\Game\BunnyTrail\BunnyTrail"
OUT="D:\BunnyTrail\Game\BunnyTrail\tools\out"
mkdir -p /d/BunnyTrail/Game/BunnyTrail/tools/out
"$UNITY" -batchmode -projectPath "$PROJ" -runTests -testPlatform EditMode -testResults "$OUT\test-results.xml" -logFile "$OUT\test.log"
code=$?
python - <<'PY'
import re
x=open(r'D:\BunnyTrail\Game\BunnyTrail\tools\out\test-results.xml',encoding='utf-8').read() if __import__('os').path.exists(r'D:\BunnyTrail\Game\BunnyTrail\tools\out\test-results.xml') else ''
m=re.search(r'<test-run[^>]*total="(\d+)"[^>]*passed="(\d+)"[^>]*failed="(\d+)"',x)
print("TESTS total=%s passed=%s failed=%s"%m.groups() if m else "no results")
for f in re.finditer(r'<test-case[^>]*name="([^"]+)"[^>]*result="Failed".*?<message><!\[CDATA\[(.*?)\]\]>',x,re.S): print("FAILED",f.group(1),":",f.group(2)[:300])
PY
exit $code
