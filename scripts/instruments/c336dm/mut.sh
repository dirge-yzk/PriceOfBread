#!/usr/bin/env bash
# (2188) c336dm 突然変異の台本（事前登録 m2188 [5]）：使い捨ての木で 1 つずつ当て、ビルドして需要の記帳の試験を回し、赤の試験の名を並べる。
# 使い方: bash mut.sh <使い捨ての木（git worktree）> <出力の txt> [突然変異 ...]
set -u
T=$1; OUT=$2; shift 2
HERE=$(cd "$(dirname "$0")" && pwd)
F='FullyQualifiedName~RailPairedBuyTests|FullyQualifiedName~RailBuyGateWorldTests|FullyQualifiedName~StateProcureLedgerTests|FullyQualifiedName~DustBoundaryTests|FullyQualifiedName~RailProcureNationalTests|FullyQualifiedName~ColonialPopTests'
echo "(2188) c336dm 突然変異の結果  木 $(git -C "$T" rev-parse --short HEAD)" > "$OUT"
for mu in ${*:-base M0 M1 M2 M3 M3a M4 M5 M6 M7}; do
  git -C "$T" checkout -q HEAD -- . || exit 2
  L="$OUT.$mu.log"
  python -I -X utf8 "$HERE/mutate.py" "$T" "$mu" > "$L" 2>&1 || { echo "== $mu 当てられない" >> "$OUT"; continue; }
  dotnet build "$T/PriceOfBread.Tests" -c Release >> "$L" 2>&1 || { echo "== $mu ビルドの失敗" >> "$OUT"; continue; }
  dotnet test "$T/PriceOfBread.Tests" -c Release --no-build --filter "Category!=FullLength&($F)" >> "$L" 2>&1
  echo "== $mu  $(grep -aE '合格:' "$L" | tail -1 | sed 's/、期間.*//')" >> "$OUT"
  grep -aA2 -E '^ *失敗 PriceOfBread' "$L" | grep -vE '^--|エラー メッセージ' | sed 's/PriceOfBread.Tests.//; s/ \[[0-9]* m\?s\]//' | cut -c1-260 >> "$OUT"
done
git -C "$T" checkout -q HEAD -- .
