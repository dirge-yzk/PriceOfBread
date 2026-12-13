#!/usr/bin/env bash
# (1853) c253lb 突然変異を使い捨ての木で 1 本ずつ回す。呼び方: bash run_mut.sh <使い捨ての木> <出力のフォルダ> <印>
# 木ごとに SimCore を HEAD に戻し、mut_lb.py で 1 本だけ当て、試験だけを隔離ビルドして BundleBetaRemovalTests を回す。
set -u
W=${1:?木}; OUT=${2:?出力}; MARK=${3:?印}
D0="$(cd "$(dirname "$0")" && pwd)"
mkdir -p "$OUT"
for mu in none mu1 mu2 mu3; do
  git -C "$W" checkout -q -- PriceOfBread.SimCore
  python -I -X utf8 "$D0/mut_lb.py" "$W" "$mu" > "$OUT/$mu.apply.txt" 2>&1 || { echo "apply $mu failed" >> "$OUT/summary.txt"; continue; }
  git -C "$W" diff -- PriceOfBread.SimCore > "$OUT/$mu.diff"
  dotnet build "$W/PriceOfBread.Tests" -c Release --artifacts-path "${W}_art" > "$OUT/$mu.build.log" 2>&1 || { echo "$mu BUILDFAIL" >> "$OUT/summary.txt"; continue; }
  dotnet test "$W/PriceOfBread.Tests" -c Release --no-build --artifacts-path "${W}_art" --filter "FullyQualifiedName~BundleBetaRemovalTests" > "$OUT/$mu.test.log" 2>&1
  for g in G1 G2 G3 G4; do
    if grep -q "失敗 PriceOfBread.Tests.BundleBetaRemovalTests.${g}_" "$OUT/$mu.test.log"; then r=赤; elif grep -q "成功\|合格" "$OUT/$mu.test.log"; then r=緑; else r=不明; fi
    echo -e "$mu\t$g\t$r" >> "$OUT/summary.txt"
  done
done
git -C "$W" checkout -q -- PriceOfBread.SimCore
echo "rc=0 done" > "$MARK"
