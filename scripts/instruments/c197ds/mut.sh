#!/usr/bin/env bash
# (1659) 突然変異を 1 本ずつ当てて番人を回す（使い捨ての木 D:/PoB_work/c197ds_work/mt＝c197ds の頭の写し）。結果は $W/mut/<μ>.log と mut.tsv。呼び方：bash mut.sh mu0 mu1 ...
W=/d/PoB_work/c197ds_work; MT=$W/mt; mkdir -p $W/mut
F_ALL="FullyQualifiedName~DiscoveryParallelTests|FullyQualifiedName~DiplomacyParallelTests.P5|FullyQualifiedName~DiscoveredFollowsOwnerTests|FullyQualifiedName~DiscStaleInstrumentTests"
[ -f $W/mut/mut.tsv ] || echo -e "mu\tfilter\trc\tsummary" > $W/mut/mut.tsv
for m in "$@"; do
  case $m in
    mu0) f="$F_ALL" ;;
    mu1|mu4) f="FullyQualifiedName~DiscoveryParallelTests.P2" ;;
    mu2) f="FullyQualifiedName~DiscoveryParallelTests" ;;
    mu3) f="FullyQualifiedName~DiplomacyParallelTests.P5" ;;
  esac
  git -C $MT checkout -q -- .
  python -I -X utf8 D:/PoB_work/wt_c197ds/scripts/instruments/c197ds/mut.py D:/PoB_work/c197ds_work/mt $m > $W/mut/$m.log 2>&1 || { echo -e "$m\t$f\tapply-fail\t-" >> $W/mut/mut.tsv; continue; }
  dotnet test $MT/PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c197ds_work/mt_art --filter "$f" -v q >> $W/mut/$m.log 2>&1
  rc=$?
  red=$(grep -oE "(DiscoveryParallelTests|DiplomacyParallelTests|DiscoveredFollowsOwnerTests|DiscStaleInstrumentTests)\.[PTWI][0-9][^ (]*" $W/mut/$m.log | grep -v "^$" | sort -u | tr '\n' ',' | cut -c1-300)
  s=$(grep -E "合計:|Total tests|失敗!|成功!|Failed!|Passed!" $W/mut/$m.log | head -2 | tr '\n' ' ' | cut -c1-200)
  echo -e "$m\t$f\t$rc\t${red:-赤なし} $s" >> $W/mut/mut.tsv
done
git -C $MT checkout -q -- .
exit 0
