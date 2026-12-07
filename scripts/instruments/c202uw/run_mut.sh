#!/usr/bin/env bash
# (1681) c202uw 突然変異を順に回す（使い捨ての木 <木>＝git worktree・隔離ビルド <art>）。μ ごとに置き換え、門の試験を回し、赤の試験の名を <出力>/mut_<μ>.txt に書く。
# 呼び方：bash run_mut.sh <木> <art> <出力のフォルダ> <印> [μ…]（既定 base m0 m1 m2 m3 m4 m5）。base＝置き換えなし（全て緑の対照）。
T="$1"; A="$2"; O="$3"; MK="$4"; shift 4
MUS="${*:-base m0 m1 m2 m3 m4 m5}"
HERE="$(cd "$(dirname "$0")" && pwd)"
F="FullyQualifiedName~UnificationWarOutlook"
mkdir -p "$O"
for mu in $MUS; do
  git -C "$T" checkout -q -- PriceOfBread.SimCore/Formations.cs PriceOfBread.SimCore/World.cs
  if [ "$mu" != base ]; then python -I -X utf8 "$HERE/mutants.py" "$T" "$mu" || { echo "rc=2 $mu" > "$MK"; exit 2; }; fi
  (cd "$T" && dotnet test PriceOfBread.Tests -c Release --artifacts-path "$A" --filter "$F" > "$O/mut_${mu}.log" 2>&1)
  rc=$?
  { echo "μ=$mu rc=$rc"; grep -E "^\s+(Failed|失敗) " "$O/mut_${mu}.log" | sed -E 's/^\s+//; s/ \[.*$//' | sort -u; grep -E "(Passed!|Failed!|成功!|失敗!)" "$O/mut_${mu}.log" | tail -1; } > "$O/mut_${mu}.txt"
done
git -C "$T" checkout -q -- PriceOfBread.SimCore/Formations.cs PriceOfBread.SimCore/World.cs
echo "rc=0 mut $MUS" > "$MK"
