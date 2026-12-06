#!/usr/bin/env bash
# (1669) c199dt：突然変異を 1 本ずつ当て、ビルドして絞った試験を回し、木を戻す。呼び方：bash mut.sh <木> <出力の表> <μ...>
T="$1"; OUT="$2"; shift 2
F="FullyQualifiedName~DriftTensionTableTests|FullyQualifiedName~HyenaBranchTests|FullyQualifiedName~RetiredNameRosterTests|FullyQualifiedName~FlagLifeTableTests"
D="$(dirname "$0")"
for m in "$@"; do
  git -C "$T" checkout -q -- .
  python -I -X utf8 "$D/mut.py" "$T" "$m" || { echo -e "$m\tAPPLYFAIL" >> "$OUT"; continue; }
  L="$D/mut_$m.log"
  dotnet test "$T/PriceOfBread.Tests/PriceOfBread.Tests.csproj" -c Release --artifacts-path D:/PoB_work/c199dt_mart --filter "$F" > "$L" 2>&1
  rc=$?
  fails=$(grep -oE "^ *(失敗|Failed) [A-Za-z0-9_.]+" "$L" | sed -E 's/^ *(失敗|Failed) //' | sed -E 's/.*\.//' | sort -u | tr '\n' ',')
  summ=$(grep -E "失敗:|Failed:" "$L" | tail -1 | tr -s ' ')
  echo -e "$m\trc=$rc\t$fails\t$summ" >> "$OUT"
done
git -C "$T" checkout -q -- .
