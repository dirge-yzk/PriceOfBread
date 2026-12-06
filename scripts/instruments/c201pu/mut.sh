#!/usr/bin/env bash
# (1678) 突然変異を 1 本ずつ当てて番人を回す（使い捨ての木 D:/PoB_work/c201pu_work/mt＝線のコミットへ detach してから呼ぶ）。
# 結果は $W/mut/<μ>.log と mut.tsv（試験ごとの合否）。呼び方：bash mut.sh mu1 mu2 mu3
W=/d/PoB_work/c201pu_work; MT=$W/mt; mkdir -p $W/mut
[ -f $W/mut/mut.tsv ] || echo -e "mu\ttest\tresult" > $W/mut/mut.tsv
F="FullyQualifiedName~DiplomacyParallelTests.P1|FullyQualifiedName~DiplomacyParallelTests.P4|FullyQualifiedName~DiplomacyParallelTests.P6"
for m in "$@"; do
  git -C $MT checkout -q -- .
  python -I -X utf8 D:/PoB_work/wt_c201pu/scripts/instruments/c201pu/mut.py D:/PoB_work/c201pu_work/mt $m > $W/mut/$m.log 2>&1 || { echo -e "$m\t-\tapply-fail" >> $W/mut/mut.tsv; continue; }
  dotnet test $MT/PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c201pu_work/mt_art --filter "$F" --logger "trx;LogFileName=$m.trx" --results-directory D:/PoB_work/c201pu_work/mut >> $W/mut/$m.log 2>&1
  python -I -X utf8 - "$W/mut/$m.trx" "$m" >> $W/mut/mut.tsv <<'EOF'
import sys, re
t = open(sys.argv[1], encoding='utf-8').read()
for name, out in re.findall(r'testName="([^"]+)"[^>]*outcome="([^"]+)"', t):
    print(f'{sys.argv[2]}\t{name.split(".")[-1]}\t{out}')
EOF
done
git -C $MT checkout -q -- .
exit 0
