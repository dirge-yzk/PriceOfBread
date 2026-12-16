#!/usr/bin/env bash
# (1966) c281ss 突然変異：使い捨ての木で SelfPlay.cs を 1 か所ずつ壊し、StateBuildSignalTests（S1〜S5）が赤になるかを数える。
# 使い方: bash mutate.sh <使い捨ての木（git worktree・作ってある）> <出力ファイル> <印>
T="${1:?木}"; OUT="${2:?出力}"; MARK="${3:?印}"
F="$T/PriceOfBread.SimCore/SelfPlay.cs"
ART=D:/PoB_work/c281ss_mart
PY="python -I -X utf8"
R1="$T/scripts/instruments/tools/replace1.py"
: > "$OUT"
run() {
  local name="$1" old="$2" new="$3"
  git -C "$T" checkout -q -- PriceOfBread.SimCore/SelfPlay.cs
  if ! $PY "$R1" "$F" "$old" "$new" >> "$OUT.log" 2>&1; then echo "$name	置き換え失敗" >> "$OUT"; return; fi
  if ! dotnet build "$T/PriceOfBread.Tests" -c Release --artifacts-path "$ART" > "$OUT.$name.build" 2>&1; then echo "$name	ビルド失敗" >> "$OUT"; return; fi
  dotnet test "$T/PriceOfBread.Tests" -c Release --no-build --artifacts-path "$ART" --filter "FullyQualifiedName~StateBuildSignalTests" > "$OUT.$name.test" 2>&1
  local red; red=$(grep -o "失敗 PriceOfBread.Tests.StateBuildSignalTests.S[0-9]" "$OUT.$name.test" | sed 's/.*\.//' | sort | tr '\n' ' ')
  local sum; sum=$(grep -E "合計:" "$OUT.$name.test" | tail -1 | sed 's/ - .*//')
  echo "$name	赤: ${red:-なし}	$sum" >> "$OUT"
}
run m1 "        double sig = BuildSignalRate(w, rg, pr, in cell);" "        double sig = eff;"
run m2 "        double hMonth = Calendar.PerYearToPerMonth(w.GovBondRatePerYear.Value);
        double e = FactoryEquipment.SignalExcess" "        double hMonth = 0.0;
        double e = FactoryEquipment.SignalExcess"
run m3 "        if (!double.IsNaN(e)) return e / (cell.Seats * seatP);" "        if (double.IsNaN(e)) return 0.0;
        return e / (cell.Seats * seatP);"
run m4 "        double eq = q.Scale * FactoryEquipment.SeatsOfBundles(c, c.FactoryMaterialFrac.Value * Catalog.FactorySpec(q.GoodId).Cost / EconomyStep.BundleRef(c)) / FactoryEquipment.UnitSeats(q, c, placed);" "        double eq = q.Scale;"
run m5 "                        double us = BuildSignalRate(w, rg, upstream, in sigCells[starved]) * (1.0 + (1.0 - minFill));" "                        double us = val.Signal * (1.0 + (1.0 - minFill));"
git -C "$T" checkout -q -- PriceOfBread.SimCore/SelfPlay.cs
echo "rc=0 $(date +%H:%M)" > "$MARK"
