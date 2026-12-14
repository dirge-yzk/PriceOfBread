#!/bin/bash
# (1873) c258dg 突然変異 4 本（使い捨ての木 D:/PoB_work/c258dg_work/mut）。結果と差分は measurements/m1873_20261214_mutations/ へ。
M=D:/PoB_work/c258dg_work/mut
OUT=D:/PoB_work/wt_c258dg/measurements/m1873_20261214_mutations
BASE=4464f088d9
cd $M || exit 1
run() {
  local id=$1
  git diff HEAD > $OUT/$id.diff
  dotnet build PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c258dg_mutart > D:/PoB_work/c258dg_work/mut_$id.build.txt 2>&1
  dotnet test PriceOfBread.Tests -c Release --no-build --artifacts-path D:/PoB_work/c258dg_mutart --filter "FullyQualifiedName~RemovalGammaTests" > D:/PoB_work/c258dg_work/mut_$id.test.txt 2>&1
  { echo "$id $(date +%H:%M)"; grep -E '^\s+(失敗|合格) PriceOfBread' D:/PoB_work/c258dg_work/mut_$id.test.txt | sed 's/ \[.*//'; grep -E '失敗!|成功!|エラー' D:/PoB_work/c258dg_work/mut_$id.test.txt | head -3; grep -cE ' error ' D:/PoB_work/c258dg_work/mut_$id.build.txt | sed 's/^/build_errors=/'; } > $OUT/$id.result
  git checkout -q HEAD -- .
}
git checkout -q HEAD -- .
git checkout -q $BASE -- PriceOfBread.SimCore/BilateralMarket.cs PriceOfBread.SimCore/Coefficients.p05_port_insurance.cs && run M2
git checkout -q $BASE -- PriceOfBread.SimCore/MultiNationSim.cs PriceOfBread.SimCore/Diplomacy.cs PriceOfBread.SimCore/Coefficients.p08_audit_soldiers.cs && run M3
python -I -X utf8 D:/PoB_work/c258dg_work/rep.py PriceOfBread.SimCore/Simulation.cs D:/PoB_work/c258dg_work/m4.py && run M4
git status --short > $OUT/clean_after.txt
echo done > D:/PoB_work/c258dg_work/mut2.done
