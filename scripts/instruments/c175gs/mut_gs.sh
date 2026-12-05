#!/usr/bin/env bash
# (1557) c175gs 突然変異の台本：使い捨ての木（引数 1）に突然変異を 1 つずつ入れ、GridShareIntoElecFillTests の 3 本を回して緑と赤を書く。
#   呼び方：bash mut_gs.sh <使い捨ての木> <成果物の置き場> <出力>   （例：D:/PoB_work/wt_c175gs_mut D:/PoB_work/c175gs_work/mut_art D:/PoB_work/c175gs_work/mutation.txt）
T="$1"; ART="$2"; OUT="$3"; HERE="$(cd "$(dirname "$0")" && pwd)"
E=PriceOfBread.SimCore/EconomyStep.cs; TS=PriceOfBread.Tests/GridShareIntoElecFillTests.cs
cd "$T" || exit 1
echo "# mut_gs $(date +%F_%T) tree=$(git rev-parse --short HEAD)" > "$OUT"
for m in none mu0 mu1 mu2 mu3 mu4 mu5; do
  git checkout -q -- $E $TS
  python "$HERE/mut_apply.py" "$T" $m || { echo "$m APPLYFAIL" >> "$OUT"; continue; }
  if ! dotnet build PriceOfBread.Tests/PriceOfBread.Tests.csproj -c Release --artifacts-path "$ART" > "$ART.build_$m.log" 2>&1; then echo "$m BUILDFAIL" >> "$OUT"; continue; fi
  dotnet test PriceOfBread.Tests/PriceOfBread.Tests.csproj -c Release --no-build --artifacts-path "$ART" --filter "FullyQualifiedName~GridShareIntoElecFillTests" --logger "console;verbosity=normal" > "$ART.test_$m.log" 2>&1
  for t in T1_ T2_ T3_; do
    if grep -Eq "(Passed|成功) .*GridShareIntoElecFillTests\.$t" "$ART.test_$m.log"; then r=緑; elif grep -Eq "(Failed|失敗) .*GridShareIntoElecFillTests\.$t" "$ART.test_$m.log"; then r=赤; else r=無し; fi   # dotnet test の出力は日本語（成功・失敗）
    echo "$m	$t	$r" >> "$OUT"
  done
  grep -E "≠ 期待|旗 [01] の電化率|容量 0 の州で電化率" "$ART.test_$m.log" | head -2 | sed "s/^ */$m\t/" >> "$OUT"
done
git checkout -q -- $E $TS
