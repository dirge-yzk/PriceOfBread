#!/usr/bin/env bash
# (1806) c240cr 突然変異の腕：使い捨ての木で元の形（m0）と μ1〜μ4 を順にビルドし、門のクラスを回す。
# 呼び方: bash mutants_cr.sh <使い捨ての木> <成果物の道> <出力フォルダ>   （木は回す前の HEAD に戻して使う）
set -u
TREE=$1; ART=$2; OUT=$3
mkdir -p "$OUT"
HERE=$(cd "$(dirname "$0")" && pwd)
FILTER="FullyQualifiedName~MeritRiseRatioTests|FullyQualifiedName~FallAnchorCommonerMeanTests|FullyQualifiedName~MobilityTests.蓄財|FullyQualifiedName~ClsflowInstrumentTests.資本家への昇格|FullyQualifiedName~ClearingFillInstrumentTests.T4_"
for m in ${MUTS:-m0 m1 m2 m3 m4}; do   # MUTS＝回す変異の並び（(1806) 反証の反映で m5〜m7 を足した）
  git -C "$TREE" checkout -q -- PriceOfBread.SimCore/Meritocracy.cs
  if [ "$m" != m0 ]; then python -I -X utf8 "$HERE/mutants_cr.py" "$TREE" "$m" > "$OUT/$m.apply.txt" 2>&1 || { echo "$m apply-failed" >> "$OUT/summary.txt"; continue; }; fi
  dotnet build "$TREE/PriceOfBread.Tests" -c Release --artifacts-path "$ART" -v q -nologo > "$OUT/$m.build.txt" 2>&1 || { echo "$m build-failed" >> "$OUT/summary.txt"; continue; }
  dotnet test "$TREE/PriceOfBread.Tests" -c Release --artifacts-path "$ART" --no-build --filter "$FILTER" --logger "trx;LogFileName=$m.trx" --results-directory "$OUT" > "$OUT/$m.test.txt" 2>&1
  echo "$m exit=$?" >> "$OUT/summary.txt"
done
git -C "$TREE" checkout -q -- PriceOfBread.SimCore/Meritocracy.cs
echo done > "$OUT/all.done"
