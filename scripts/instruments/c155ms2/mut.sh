#!/usr/bin/env bash
# (1440) c155ms2：突然変異 4 本を順に（使い捨ての木 D:/PoB_work/wt_c155ms2_mut・足した試験と積の番人だけ）。出力＝D:/PoB_work/c155ms2_work/mut_<μ>.txt と trx
T=D:/PoB_work/wt_c155ms2_mut; W=D:/PoB_work/c155ms2_work
for M in μ1 μ2 μ3 μ4; do
  git -C $T checkout -q -- .
  python -X utf8 -I D:/PoB_work/wt_c155ms2/scripts/instruments/c155ms2/mut.py $T $M || exit 1
  (cd $T && dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/wt_c155ms2_mut_art --logger "trx;LogFileName=mut_$M.trx" --results-directory $W/trx --filter "FullyQualifiedName~MilitarismBonusRemovalTests|FullyQualifiedName~InstrumentsArmsTests" > $W/mut_$M.txt 2>&1)
done
git -C $T checkout -q -- .
