#!/bin/bash
# (1783) c233dh 突然変異の回し手：使い捨ての木 <木> で μ ごとに SimCore を書き換え、隔離ビルドし、名指しの --filter で門を回す。
# 使い方：bash mut_dh.sh <使い捨ての木> <出力フォルダ> <成果物の置き場>
# 出力：<出力>/<μ>.trx と <出力>/<μ>.log・最後に <出力>/mut.done
T=$1; O=$2; A=$3
mkdir -p "$O"
F="FullyQualifiedName~DiscoveryNationHalfTests|FullyQualifiedName~DiscoveryWorldShareTests|FullyQualifiedName~DiscoveryClockTests.技術力は70かけるSかけるCで_人口を読まず_産業の無い国は0"
for mu in ${MUS:-mu1 mu2 mu3 mu4 mu5 mu6}; do
  git -C "$T" checkout -q -- PriceOfBread.SimCore/Discovery.cs PriceOfBread.SimCore/MultiNationSim.cs
  python -I -X utf8 "$(dirname "$0")/mut_dh.py" "$T" $mu > "$O/$mu.log" 2>&1 || { echo "$mu 書き換え失敗" >> "$O/$mu.log"; continue; }
  dotnet build "$T/PriceOfBread.Tests" -c Release --artifacts-path "$A" >> "$O/$mu.log" 2>&1 || { echo "$mu ビルド失敗" >> "$O/$mu.log"; continue; }
  dotnet test "$T/PriceOfBread.Tests" -c Release --artifacts-path "$A" --no-build --filter "$F" --logger "trx;LogFileName=$mu.trx" --results-directory "$O" >> "$O/$mu.log" 2>&1
  echo "$mu rc=$?" >> "$O/$mu.log"
done
git -C "$T" checkout -q -- PriceOfBread.SimCore/Discovery.cs PriceOfBread.SimCore/MultiNationSim.cs
echo "rc=0 done" > "$O/mut.done"
