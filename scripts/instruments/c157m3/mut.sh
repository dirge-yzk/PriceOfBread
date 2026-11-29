#!/usr/bin/env bash
# (1456) c157m3：突然変異 4 本を順に（使い捨ての木 D:/PoB_work/wt_c157m3_mut・足した試験と積の番人だけ）。出力＝D:/PoB_work/c157m3_work/mut_<μ>.txt と trx
T=D:/PoB_work/wt_c157m3_mut; W=D:/PoB_work/c157m3_work
for M in 無 μ1 μ2 μ3 μ5; do
  git -C $T checkout -q -- .
  if [ $M != 無 ]; then python -X utf8 -I D:/PoB_work/wt_c157m3/scripts/instruments/c157m3/mut.py $T $M || exit 1; fi
  (cd $T && dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/wt_c157m3_mut_art --logger "trx;LogFileName=mut_$M.trx" --results-directory $W/trx --filter "FullyQualifiedName~MilitarismBonusRemovalTests|FullyQualifiedName~TechLevelRemovalTests|FullyQualifiedName~InstrumentsArmsTests" > $W/mut_$M.txt 2>&1)
done
git -C $T checkout -q -- .
