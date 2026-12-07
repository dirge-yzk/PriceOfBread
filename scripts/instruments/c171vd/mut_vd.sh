#!/usr/bin/env bash
# (1690) c204fj 注：旗 DepositInitFromCapacity は (1690) で焼き込んだ（定義と旗 0 の道は消えた）＝この台本は過去の記録で、今の木では当てる字が無い。字は変えていない。
# (1530) c171vd 突然変異の台本：使い捨ての木（引数 1）で Simulation.cs に突然変異を 1 つずつ入れ、DepositInitFromCapacityTests の 4 本を回して緑と赤を書く。
#   呼び方：bash mut_vd.sh <使い捨ての木> <成果物の置き場> <出力>   （例：D:/PoB_work/wt_c171vd_mut D:/PoB_work/c171vd_work/mut_art D:/PoB_work/c171vd_work/mutation.txt）
T="$1"; ART="$2"; OUT="$3"; F=PriceOfBread.SimCore/Simulation.cs; HERE="$(cd "$(dirname "$0")" && pwd)"
cd "$T" || exit 1
echo "# mut_vd $(date +%F_%T) tree=$(git rev-parse --short HEAD)" > "$OUT"
for m in none mu1 mu2 mu3 mu4; do
  git checkout -q -- $F
  python "$HERE/mut_apply.py" $F $m || { echo "$m APPLYFAIL" >> "$OUT"; continue; }
  if ! dotnet build PriceOfBread.Tests/PriceOfBread.Tests.csproj -c Release --artifacts-path "$ART" > "$ART.build_$m.log" 2>&1; then echo "$m BUILDFAIL" >> "$OUT"; continue; fi
  dotnet test PriceOfBread.Tests/PriceOfBread.Tests.csproj -c Release --no-build --artifacts-path "$ART" --filter "FullyQualifiedName~DepositInitFromCapacityTests" --logger "console;verbosity=normal" > "$ART.test_$m.log" 2>&1
  for t in 旗1の鉱脈の初めの量は寄せの途中でも目標の年率に年数を掛けた量で大鉱脈もそれに比例する 旗0の鉱脈の初めの量は最初の月の産出の年率に年数を掛けた量 旗1で目標が0なら初めの量は0のまま次の月に捕捉し品位は1のまま 産出が目標に寄り切った月の捕捉では旗1と旗0の初めの量が同じ; do
    if grep -Eq "(Passed|成功) .*$t" "$ART.test_$m.log"; then r=緑; elif grep -Eq "(Failed|失敗) .*$t" "$ART.test_$m.log"; then r=赤; else r=無し; fi   # dotnet test の出力は日本語（成功・失敗）
    echo "$m	$t	$r" >> "$OUT"
  done
  grep -E "初めの量 [0-9.]+・期待|旗 [01] の初めの量 [0-9.]+|捕捉 [0-9.]+・期待" "$ART.test_$m.log" | sed "s/^/$m\t/" | sort -u >> "$OUT"
done
git checkout -q -- $F
