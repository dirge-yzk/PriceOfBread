#!/usr/bin/env bash
# (2208) c340bf 突然変異の台本。使い方: bash mut.sh <使い捨ての木> <成果物のフォルダ> <出力> [突然変異 ...]（木の SimCore だけを毎回戻す＝試験の書き換えは残す）
set -u
T=$1; ART=$2; OUT=$3; shift 3
HERE=$(cd "$(dirname "$0")" && pwd)
: > "$OUT"
for mu in ${*:-base M1 M2 M2b M3}; do
  git -C "$T" checkout -q HEAD -- PriceOfBread.SimCore || exit 2
  if [ "$mu" != base ]; then python -I -X utf8 "$HERE/mutate.py" "$T" "$mu" > "$OUT.$mu.log" 2>&1 || { echo "== $mu 当てられない" >> "$OUT"; continue; }; fi
  echo "== $mu  差分 $(git -C "$T" diff --shortstat HEAD -- PriceOfBread.SimCore)" >> "$OUT"
  dotnet test "$T/PriceOfBread.Tests/PriceOfBread.Tests.csproj" -c Release --artifacts-path "$ART" --filter "FullyQualifiedName~BuildFillSignalTests|FullyQualifiedName~DiscoveryClockTests" --logger "console;verbosity=normal" > "$OUT.$mu.log" 2>&1
  grep -A2 -E "^  失敗 |error CS" "$OUT.$mu.log" | grep -v "^--" | cut -c1-420 >> "$OUT"
  grep -E "テストの合計数|     成功:|     失敗:" "$OUT.$mu.log" | tr -d '\r\n' >> "$OUT"; echo >> "$OUT"
done
git -C "$T" checkout -q HEAD -- PriceOfBread.SimCore
