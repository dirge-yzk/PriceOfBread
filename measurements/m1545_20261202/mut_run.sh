#!/usr/bin/env bash
# 使い捨て：突然変異ごとに当てて、絞ったクラスを回し、trx の失敗の名を書く
T=D:/PoB_work/c173un_work/mut; O=D:/PoB_work/c173un_work/mut_out; mkdir -p $O
PY=D:/PoB_work/wt_c173un/measurements/m1545_20261202/mut_un.py
FILT="FullyQualifiedName~UnificationScope|FullyQualifiedName~NationalismUnification|FullyQualifiedName~UnificationSkipFormed"
for K in base μ1 μ2 μ3 μ4; do
  (cd $T && git checkout -q -- PriceOfBread.SimCore/Formations.cs PriceOfBread.SimCore/Instruments/InstrumentsUnif.cs)
  [ "$K" != base ] && PYTHONIOENCODING=utf-8 python $PY $T $K
  (cd $T && dotnet test PriceOfBread.Tests/PriceOfBread.Tests.csproj -c Release --artifacts-path D:/PoB_work/c173un_work/art_mut --filter "$FILT" --logger "trx;LogFileName=$O/$K.trx" > $O/$K.log 2>&1)
  echo "== $K rc=$? $(grep -o '合計: *[0-9]*\|失敗: *[0-9]*\|合格: *[0-9]*' $O/$K.log | tr '\n' ' ')" >> $O/summary.txt
  grep -o 'testName="[^"]*"[^>]*outcome="Failed"' $O/$K.trx | sed -E 's/^testName="([^"]*)".*/\1/' | sed "s/^/  $K 赤: /" >> $O/summary.txt
done
(cd $T && git checkout -q -- PriceOfBread.SimCore/Formations.cs PriceOfBread.SimCore/Instruments/InstrumentsUnif.cs)
