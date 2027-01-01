#!/bin/bash
H=$(cd "$(dirname "$0")" && pwd)
# the editor tests
P="$H/../SapuwaUnity"
S="$H/work"
~/Unity/Hub/Editor/6000.7.1f1/Editor/Unity -batchmode -projectPath "$P" -runTests -testPlatform EditMode -testResults $S/edit.xml -logFile $S/edit.log
echo "exit $?"
python3 -I - "$S/edit.xml" <<'X'
import sys, xml.etree.ElementTree as E
r=E.parse(sys.argv[1]).getroot(); print({k:r.get(k) for k in('total','passed','failed','duration')})
for c in r.iter('test-case'):
    if c.get('result')!='Passed': print(c.get('result'),c.get('name'),(c.findtext('.//message') or '')[:500])
X
