#!/usr/bin/env bash
# 使い捨て：突然変異ごとに mut の木を戻して当て、ビルドして EventRecordTests を回す。結果は mutrun/<名>.txt と .trx
T=D:/PoB_work/c191ev_work/mut; O=D:/PoB_work/c191ev_work/mutrun; mkdir -p $O
for M in "$@"; do
  git -C $T checkout -q -- . 
  python -I -X utf8 D:/PoB_work/c191ev_work/mut.py $T $M > $O/$M.txt 2>&1 || { echo "apply-fail" >> $O/$M.txt; continue; }
  git -C $T diff > $O/$M.diff
  ( cd $T && dotnet build PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c191ev_work/art_mut -v q -nologo > $O/$M.build.txt 2>&1 ) || { echo "build-fail" >> $O/$M.txt; continue; }
  ( cd $T && dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c191ev_work/art_mut --no-build --filter "FullyQualifiedName~EventRecordTests" --logger "trx;LogFileName=$O/$M.trx" >> $O/$M.txt 2>&1 ) || true
done
git -C $T checkout -q -- .
