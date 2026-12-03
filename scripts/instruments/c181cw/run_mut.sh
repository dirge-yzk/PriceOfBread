#!/bin/bash
# 使い捨ての木で突然変異を 1 本ずつ当て、新しい試験の結果を mutation.txt へ
T=D:/PoB_work/c181cw_work/mut; OUT=$1
: > $OUT
for m in mu1 mu2 mu3 mu4p; do
  git -C $T checkout -q -- PriceOfBread.SimCore
  python -I -X utf8 D:/PoB_work/wt_c181cw/scripts/instruments/c181cw/mutate.py $T $m >> $OUT
  dotnet test $T/PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c181cw_art_mut --filter "FullyQualifiedName~ColonyConservationWarTests" > $T/../mut_$m.log 2>&1
  echo "$m: $(grep -a '失敗:' $T/../mut_$m.log | cut -c1-120)" >> $OUT
  grep -a "\[FAIL\]" $T/../mut_$m.log | cut -c1-200 >> $OUT
done
git -C $T checkout -q -- PriceOfBread.SimCore
echo done >> $OUT
