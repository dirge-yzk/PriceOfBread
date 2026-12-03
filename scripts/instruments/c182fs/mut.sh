#!/usr/bin/env bash
# (1598) c182fs 突然変異：使い捨ての木（旗 1 のコミット）に μ0〜μ6 を 1 本ずつ当て、門の試験の赤と緑を表にする。
# 呼び方：bash scripts/instruments/c182fs/mut.sh <使い捨ての木> <出力の txt> <作業フォルダ>
# 木は git worktree（旗 1 のコミット）。変異ごとに対象のファイルを git checkout で戻す。
set -u
T="${1:?木}"; OUT="${2:?出力}"; W="${3:?作業}"
HERE="$(cd "$(dirname "$0")" && pwd)"
mkdir -p "$W"
FILTER="FullyQualifiedName~FactorySlotTests|FullyQualifiedName~FactorySlotLinkTests|FullyQualifiedName~InstrumentsFslotTests.T6"
FILES="PriceOfBread.SimCore/FactoryEquipment.cs PriceOfBread.SimCore/EconomyStep.cs PriceOfBread.SimCore/Coefficients.p04_trade.cs PriceOfBread.Tests/FactorySlotTests.cs"
: > "$W/mut_rows.tsv"
for M in m0 m1 m2 m3 m4 m5 m6; do
  git -C "$T" checkout -- $FILES
  python -I -X utf8 "$HERE/mut_apply.py" "$T" "$M" || { echo "$M	APPLY-FAILED" >> "$W/mut_rows.tsv"; continue; }
  ( cd "$T" && dotnet test PriceOfBread.Tests/PriceOfBread.Tests.csproj -c Release --artifacts-path "$W/art" --filter "$FILTER" --logger "trx;LogFileName=$W/$M.trx" > "$W/$M.log" 2>&1 )
  echo "$M	rc=$?" >> "$W/mut_rows.tsv"
done
git -C "$T" checkout -- $FILES
python -I -X utf8 "$HERE/mut_table.py" "$W" > "$OUT"
