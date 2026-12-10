#!/usr/bin/env bash
# (1766) c227mw 突然変異を 1 つずつ当てて名指しの試験を回し、表を <出力> に書く。呼び方：bash mut_mw.sh <worktree> <作業フォルダ> <出力>
WT="$1"; WK="$2"; OUT="$3"; cd "$WT" || exit 2
PY="python -I -X utf8 scripts/instruments/c227mw/mut_mw.py"
echo "# (1766) c227mw 突然変異の表（名指しの --filter FullyQualifiedName~LaborCapacityAlignTests・木 $(git rev-parse --short HEAD)・$(date '+%F %T')）" > "$OUT"
for m in base $($PY list); do
  if [ "$m" != base ]; then $PY apply "$m" || { echo "$m 当てられない" >> "$OUT"; continue; }; fi
  if dotnet build PriceOfBread.Tests -c Release --artifacts-path "$WK/../c227mw_art" -v q -nologo > "$WK/mut_$m.build.log" 2>&1; then
    dotnet test PriceOfBread.Tests -c Release --artifacts-path "$WK/../c227mw_art" --no-build --filter "FullyQualifiedName~LaborCapacityAlignTests" --logger "trx;LogFileName=$WK/mut_$m.trx" > "$WK/mut_$m.test.log" 2>&1
    echo "$m $($PY trx "$WK/mut_$m.trx")" >> "$OUT"
  else echo "$m ビルド失敗" >> "$OUT"; fi
  git checkout -q -- PriceOfBread.SimCore/Territory.cs PriceOfBread.SimCore/MinimumWageFloor.cs
done
git status --short PriceOfBread.SimCore >> "$OUT"
