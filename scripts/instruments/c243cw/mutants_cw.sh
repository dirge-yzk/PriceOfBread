#!/usr/bin/env bash
# (1817) c243cw 突然変異の腕：使い捨ての木で元の形（m0）と μ1〜μ4 を順にビルドし、門のクラスを回す（名指しの --filter）。
# 呼び方: bash mutants_cw.sh <使い捨ての木> <成果物の道> <出力フォルダ>   （木は実装のコミットで切る・出力フォルダの名に木のコミットを入れる）
set -u
TREE=$1; ART=$2; OUT=$3
mkdir -p "$OUT"
HERE=$(cd "$(dirname "$0")" && pwd)
FILTER="FullyQualifiedName~CapitalistSeatWorthPlaceTests|FullyQualifiedName~MeritRiseRatioTests"
for m in ${MUTS:-m0 m1 m2 m3 m4}; do
  git -C "$TREE" checkout -q -- PriceOfBread.SimCore/Meritocracy.cs PriceOfBread.SimCore/FactoryEquipment.cs
  if [ "$m" != m0 ]; then python -I -X utf8 "$HERE/mutants_cw.py" "$TREE" "$m" > "$OUT/$m.apply.txt" 2>&1 || { echo "$m apply-failed" >> "$OUT/summary.txt"; continue; }; fi
  dotnet build "$TREE/PriceOfBread.Tests" -c Release --artifacts-path "$ART" -v q -nologo > "$OUT/$m.build.txt" 2>&1 || { echo "$m build-failed" >> "$OUT/summary.txt"; continue; }
  dotnet test "$TREE/PriceOfBread.Tests" -c Release --artifacts-path "$ART" --no-build --filter "$FILTER" --logger "trx;LogFileName=$m.trx" --results-directory "$OUT" > "$OUT/$m.test.txt" 2>&1
  echo "$m exit=$?" >> "$OUT/summary.txt"
done
git -C "$TREE" checkout -q -- PriceOfBread.SimCore/Meritocracy.cs PriceOfBread.SimCore/FactoryEquipment.cs
echo done > "$OUT/all.done"
