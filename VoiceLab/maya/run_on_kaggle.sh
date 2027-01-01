#!/bin/bash
# Waits for the login, makes the lines in a PRIVATE Kaggle notebook with a free T4, brings the sounds back. Nothing to click.
cd "$(dirname "$0")"; K="$PWD/../kaggle_tool/bin/kaggle"
k() { "$K" -W "$@" </dev/null 2>&1; }
for i in $(seq 360); do k quota >/dev/null && break; [ $i = 360 ] && { echo "no login after an hour"; exit 1; }; sleep 10; done
k quota
user=$(k config view | sed -n 's/.*username: *//p' | head -1); [ -n "$user" ] && [ "$user" != None ] || { echo "PROBLEM: no user name"; k config view | grep -vi key; exit 1; }
rm -rf kaggle_push; mkdir -p kaggle_push; cp sapuwa_kaggle.ipynb kaggle_push/
python3 - "$user" <<'P'
import json,sys
json.dump({"id":f"{sys.argv[1]}/sapuwa-lines","title":"sapuwa lines","code_file":"sapuwa_kaggle.ipynb","language":"python","kernel_type":"notebook","is_private":True,"enable_gpu":True,"enable_internet":True,"dataset_sources":[],"competition_sources":[],"kernel_sources":[],"model_sources":[]},open("kaggle_push/kernel-metadata.json","w"))
P
k kernels push -p kaggle_push --accelerator NvidiaTeslaT4 -t 5400 | tee kaggle.log; grep -qiE "successfully" kaggle.log || exit 1
for i in $(seq 300); do sleep 20; s=$(k kernels status "$user/sapuwa-lines"); [ "$s" != "$old" ] && echo "$(date +%T) $s"; old=$s; grep -qiE "complete|error|cancel" <<<"${s#*has status}" && break; done
rm -rf kaggle_out; k kernels output "$user/sapuwa-lines" -p kaggle_out | tail -3
[ -f kaggle_out/takes.zip ] && python3 -I -m zipfile -e kaggle_out/takes.zip takes && ls takes | wc -l
