#!/usr/bin/env bash
# (1464) c158fb：突然変異 3 本を順に（使い捨ての木 D:/PoB_work/wt_c158fb_mut・FxPolicyRateTests と CapitalReturnPolicyRateTests だけ）。出力＝D:/PoB_work/c158fb_work/mut_<μ>.txt と trx
T=D:/PoB_work/wt_c158fb_mut; W=D:/PoB_work/c158fb_work
for M in μ1 μ2 μ3; do
  git -C $T checkout -q -- .
  python -X utf8 -I D:/PoB_work/wt_c158fb/scripts/instruments/c158fb/mut.py $T $M || exit 1
  (cd $T && dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/wt_c158fb_mut_art --logger "trx;LogFileName=mut_$M.trx" --results-directory $W/trx --filter "FullyQualifiedName~FxPolicyRateTests|FullyQualifiedName~CapitalReturnPolicyRateTests" > $W/mut_$M.txt 2>&1)
done
git -C $T checkout -q -- .
exit 0
