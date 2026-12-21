#!/usr/bin/env bash
# (2061) c303lb 突然変異を使い捨ての木で 1 本ずつ当て、単体の試験の赤と緑を表にする。
# 使い方：bash mut_lb.sh <使い捨ての木> <作業フォルダ> <表の出力> [名...]
# 印：<作業フォルダ>/mut.done（終わりに書く）。生のログは <作業フォルダ>/mut_<名>.log。
set -u
T=$1; W=$2; OUT=$3; shift 3
HERE=$(cd "$(dirname "$0")" && pwd)
NAMES="$*"; [ -z "$NAMES" ] && NAMES=$(python -I -X utf8 "$HERE/mut_lb.py" list)
FILTER="FullyQualifiedName~ProduceAtClearingTests|FullyQualifiedName~ProdGuardInstrumentTests|FullyQualifiedName~TargetStockByDemandTests.T3|FullyQualifiedName~SbBargainTests.前走査|FullyQualifiedName~SubsidyCleanupTests"
: > "$OUT"
echo "# (2061) c303lb 突然変異の表（使い捨ての木 $(git -C "$T" rev-parse --short HEAD)・赤＝失敗した試験の名）" >> "$OUT"
for N in $NAMES; do
  git -C "$T" checkout -q -- PriceOfBread.SimCore
  python -I -X utf8 "$HERE/mut_lb.py" apply "$T" "$N" > "$W/mut_$N.log" 2>&1 || { echo "$N 当てられない" >> "$OUT"; continue; }
  ( cd "$T" && dotnet build PriceOfBread.Tests/PriceOfBread.Tests.csproj -c Release >> "$W/mut_$N.log" 2>&1 ) || { echo "$N ビルドの失敗" >> "$OUT"; continue; }
  ( cd "$T" && dotnet test PriceOfBread.Tests/PriceOfBread.Tests.csproj -c Release --no-build --filter "$FILTER" --logger "console;verbosity=normal" >> "$W/mut_$N.log" 2>&1 )
  RED=$(grep -E '^\s+失敗 PriceOfBread' "$W/mut_$N.log" | sed -E 's/.*PriceOfBread\.Tests\.//; s/ \[.*//' | sort -u | tr '\n' ' ')
  TOT=$(grep -E 'テストの合計数' "$W/mut_$N.log" | tail -1 | sed -E 's/[^0-9]//g')
  echo "$N 赤=[${RED}] 合計=$TOT" >> "$OUT"
done
git -C "$T" checkout -q -- PriceOfBread.SimCore
echo done > "$W/mut.done"
