#!/bin/bash
H=$(cd "$(dirname "$0")" && pwd)
# u.sh <log name> <method> [more]   runs one editor job; graphics on
P="$H/../SapuwaUnity"
S="$H/work"
L=$S/$1.log; M=$2; shift 2
~/Unity/Hub/Editor/6000.7.1f1/Editor/Unity -batchmode -projectPath "$P" -executeMethod Sapuwa.EditorTools.$M -quit -logFile $L "$@"
echo "exit $?"
grep -nE 'error CS|Shader error|^(CAST|DATA)|Exception|Aborting' $L | grep -v "kb	" | sort -u -t: -k2 | head -60
