#!/usr/bin/env bash
# (1647) 突然変異を 1 本ずつ当てて番人を回す（使い捨ての木 D:/PoB_work/c194pd_work/mt）。結果は $W/mut/<μ>.log と mut.tsv。
W=/d/PoB_work/c194pd_work; MT=$W/mt; mkdir -p $W/mut
echo -e "mu\tfilter\trc\tsummary" > $W/mut/mut.tsv
for m in "$@"; do
  case $m in mu1|mu2|mu3|mu3b|mu4) f="FullyQualifiedName~DiscoveryParallelTests.P1" ;; *) f="FullyQualifiedName~DiscoveryParallelTests.P2|FullyQualifiedName~DiscoveryParallelTests.P3" ;; esac
  git -C $MT checkout -q -- .
  python -I -X utf8 $W/scr/mut.py D:/PoB_work/c194pd_work/mt $m > $W/mut/$m.log 2>&1 || { echo -e "$m\t$f\tapply-fail\t-" >> $W/mut/mut.tsv; continue; }
  dotnet test $MT/PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c194pd_work/mt_art --filter "$f" >> $W/mut/$m.log 2>&1
  rc=$?
  s=$(grep -E "合計:|エラー メッセージ" -A1 $W/mut/$m.log | grep -v "^--" | grep -vE "^\s*$" | tr '\n' ' ' | cut -c1-400)
  echo -e "$m\t$f\t$rc\t$s" >> $W/mut/mut.tsv
done
git -C $MT checkout -q -- .
