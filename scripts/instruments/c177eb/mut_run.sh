#!/bin/bash
# (1571) c177eb 突然変異を 1 つずつ入れて ElecFillLockOffTests・GridShareIntoElecFillTests を回し、テストごとの赤緑を表へ書く
# 使い方：bash mut_run.sh <使い捨ての木> <出力 tsv>
T=$1; OUT=$2; : > "$OUT"
cd "$T" || exit 1
for m in mu0 mu1 mu2 mu3 mu4 mu5; do
  git checkout -q -- PriceOfBread.SimCore/EconomyStep.cs
  [ "$m" != mu0 ] && python -I -X utf8 "$(dirname "$0")/mut.py" "$T" $m
  dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c177eb_work/mut_art --filter "FullyQualifiedName~ElecFillLockOffTests|FullyQualifiedName~GridShareIntoElecFillTests" --logger "console;verbosity=normal" > D:/PoB_work/c177eb_work/mut_$m.log 2>&1
  row="$m"
  for t in ElecFillLockOffTests.T1 ElecFillLockOffTests.T2 ElecFillLockOffTests.T3 ElecFillLockOffTests.T4 ElecFillLockOffTests.T5 GridShareIntoElecFillTests.T1 GridShareIntoElecFillTests.T2 GridShareIntoElecFillTests.T3; do
    if grep -Eq "(Failed|失敗) $t" D:/PoB_work/c177eb_work/mut_$m.log; then r=赤; elif grep -Eq "(Passed|成功) $t" D:/PoB_work/c177eb_work/mut_$m.log; then r=緑; else r=不明; fi
    row="$row	$t=$r"
  done
  echo "$row" >> "$OUT"
done
git checkout -q -- PriceOfBread.SimCore/EconomyStep.cs
touch D:/PoB_work/c177eb_work/mut.done
