#!/usr/bin/env bash
# (1655) 突然変異を 1 本ずつ当てて番人を回す（使い捨ての木 D:/PoB_work/c196dp_work/mt）。結果は $W/mut/<μ>.log と mut.tsv。呼び方：bash mut.sh mu1 mu2 ...
W=/d/PoB_work/c196dp_work; MT=$W/mt; mkdir -p $W/mut
[ -f $W/mut/mut.tsv ] || echo -e "mu\tfilter\trc\tsummary" > $W/mut/mut.tsv
for m in "$@"; do
  case $m in
    mu1) f="FullyQualifiedName~DiplomacyParallelTests.P4|FullyQualifiedName~DiplomacyParallelTests.P1" ;;
    mu3) f="FullyQualifiedName~DiplomacyParallelTests.P1|FullyQualifiedName~DiplomacyParallelTests.P4" ;;
    mu4) f="FullyQualifiedName~DiplomacyParallelTests.P3" ;;
    *)   f="FullyQualifiedName~DiplomacyParallelTests.P4" ;;
  esac
  git -C $MT checkout -q -- .
  python -I -X utf8 D:/PoB_work/wt_c196dp/scripts/instruments/c196dp/mut.py D:/PoB_work/c196dp_work/mt $m > $W/mut/$m.log 2>&1 || { echo -e "$m\t$f\tapply-fail\t-" >> $W/mut/mut.tsv; continue; }
  dotnet test $MT/PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c196dp_work/mt_art --filter "$f" >> $W/mut/$m.log 2>&1
  rc=$?
  s=$(grep -E "合計:|成功:|失敗:|Assert|前提|違う" $W/mut/$m.log | grep -v "^--" | head -8 | tr '\n' ' ' | cut -c1-500)
  echo -e "$m\t$f\t$rc\t$s" >> $W/mut/mut.tsv
done
git -C $MT checkout -q -- .
exit 0
