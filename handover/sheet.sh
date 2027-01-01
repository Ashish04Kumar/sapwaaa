#!/bin/bash
# sheet.sh <out> <width> <columns> <pictures without .png ...>
o=$1; w=$2; c=$3; shift 3; n=$#; a=(); l=""; f=""; p=""
for x in "$@"; do a+=(-i $x.png); done
for ((i=0;i<n;i++)); do f+="[$i]scale=$w:-1[v$i];"; l+="[v$i]"; X=0; for ((k=0;k<i%c;k++)); do X+="+w0"; done; Y=0; for ((k=0;k<i/c;k++)); do Y+="+h0"; done; p+="${X}_${Y}|"; done
if [ $n = 1 ]; then cp $1.png $o; else ffmpeg -v error -y "${a[@]}" -filter_complex "$f${l}xstack=inputs=$n:layout=${p%|}:fill=black" $o; fi
