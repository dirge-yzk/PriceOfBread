#!/usr/bin/env bash
# (2174) c333lg 突然変異の台本：使い捨ての木に 1 つずつかけ、門の試験を回して赤か緑かを書く。
# 使い方：bash mut_lg.sh <使い捨ての木（git worktree）> <成果物の置き場> <出力ファイル>
set -u
TREE=$1; ART=$2; OUT=$3
HERE=$(cd "$(dirname "$0")" && pwd)
F_G1="FullyQualifiedName~LegitimacyWriterSitesTests"
F_G2="FullyQualifiedName~RetiredNameRosterTests"
F_TP="FullyQualifiedName~TensionPoliticsTests"
F_CM="FullyQualifiedName~CurrencyMemoryFadeTests.T4"
: > "$OUT"
run() {   # $1=変異 $2=名 $3=フィルタ
  ( cd "$TREE" && dotnet test PriceOfBread.Tests -c Release --no-build --artifacts-path "$ART" --filter "$3" ) > "$ART/../mut_$1_$2.log" 2>&1
  local r=$?
  local sum; sum=$(grep -E '失敗!|成功!' "$ART/../mut_$1_$2.log" | head -1 | sed 's/ - .*//')
  if [ $r -eq 0 ]; then echo "$1	$2	緑	$sum" >> "$OUT"; else echo "$1	$2	赤	$sum" >> "$OUT"; fi
}
for M in M1 M2 M3 M4 M5; do
  ( cd "$TREE" && git checkout -q -- . )
  python -I -X utf8 "$HERE/mut_apply.py" "$TREE" "$M" >> "$OUT" 2>&1
  if ! ( cd "$TREE" && dotnet build PriceOfBread.Tests -c Release --artifacts-path "$ART" ) > "$ART/../mut_${M}_build.log" 2>&1; then echo "$M	build	失敗" >> "$OUT"; continue; fi
  run "$M" G1 "$F_G1"
  case $M in
    M2) run "$M" G2 "$F_G2" ;;
    M3) run "$M" TP "$F_TP" ;;
    M4) run "$M" CM "$F_CM" ;;
  esac
done
( cd "$TREE" && git checkout -q -- . )
# 対照：変異なしで同じ試験が緑
( cd "$TREE" && dotnet build PriceOfBread.Tests -c Release --artifacts-path "$ART" ) > "$ART/../mut_M0_build.log" 2>&1
run M0 ALL "$F_G1|$F_G2|$F_TP|$F_CM"
echo "done" >> "$OUT"
