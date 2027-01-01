#!/bin/bash
H=$(cd "$(dirname "$0")" && pwd)
# play.sh <seconds at most> <test[:seed[:shots]]> ...   runs tests at the same time, prints failures and totals
S="$H/work"; B=$H/../SapuwaUnity/Builds/Test/Sapuwa_Test.x86_64
T=$1; shift; mkdir -p $S/play
for a in "$@"; do IFS=: read n seed shot <<< "$a"; seed=${seed:-3}; x=(); [ -n "$shot" ] && x=(-shots $S/play/pics_$n)
 ( timeout $T $B -batchmode -playtest $n -seed $seed "${x[@]}" -logFile $S/play/$n.$seed.log > /dev/null 2>&1; echo "exit $?" > $S/play/$n.$seed.exit ) & done
wait
for a in "$@"; do IFS=: read n seed shot <<< "$a"; f=$S/play/$n.${seed:-3}; echo "== $n ${seed:-3}: $(grep -c 'TEST ok' $f.log) ok, $(grep -c 'TEST FAIL' $f.log) failed, $(cat $f.exit)"; grep -A3 "TEST FAIL\|Exception" $f.log | grep -v "TEST ok\|^--\|^$" | cut -c1-260 | head -${LINES_MAX:-24}; grep "TEST note\|TEST $n [0-9]" $f.log | cut -c1-260 | head -20; done
