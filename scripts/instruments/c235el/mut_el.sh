#!/usr/bin/env bash
# (1789) c235el 突然変異の台本：使い捨ての木 <木> に突然変異を 1 本ずつ当て、ビルドして門の試験（ElecInfraRemovalHydroTests）を名指しで回し、門ごとの赤と緑を <出力> に書く。
# 使い方: bash mut_el.sh <使い捨ての木> <ビルドの置き場> <出力の表>
# 突然変異は python の 1 か所の置き換え（旧の字が 1 回だけあることを確かめる）。回した後は git checkout で戻す。
set -u
T="${1:?木}"; ART="${2:?置き場}"; OUT="${3:?出力}"
cd "$T" || exit 2
: > "$OUT"
mut() {   # mut <名> <ファイル> <旧> <新>
  local name="$1" f="$2" old="$3" new="$4"
  python -I -X utf8 - "$f" "$old" "$new" <<'EOF'
import sys
p, a, b = sys.argv[1], sys.argv[2], sys.argv[3]
t = open(p, 'rb').read().decode('utf-8')
assert t.count(a) == 1, ('旧の字の数', t.count(a))
open(p, 'wb').write(t.replace(a, b).encode('utf-8'))
EOF
  [ $? = 0 ] || { echo -e "$name\tMUT_FAILED（旧の字が 1 回でない＝当たっていない）" >> "$OUT"; return; }   # 追記 §11：当たらない突然変異を緑と読まない
  if ! dotnet build PriceOfBread.Tests/PriceOfBread.Tests.csproj -c Release --artifacts-path "$ART" -v q -nologo > "$ART.build_$name.log" 2>&1; then
    echo -e "$name\tBUILD_FAILED" >> "$OUT"
  else
    dotnet test PriceOfBread.Tests/PriceOfBread.Tests.csproj -c Release --artifacts-path "$ART" --no-build --filter "FullyQualifiedName~ElecInfraRemovalHydroTests" > "$ART.test_$name.log" 2>&1
    for g in G1_ G2_ G3_ G3b_ G3c_ G3d_ G4_ G5_ G6_; do
      if grep -q "失敗 PriceOfBread.Tests.ElecInfraRemovalHydroTests.$g" "$ART.test_$name.log"; then r=赤; else r=緑; fi
      echo -e "$name\t$g\t$r" >> "$OUT"
    done
    grep -E '合計' "$ART.test_$name.log" | sed "s/^/$name\t/" >> "$OUT"
  fi
  git checkout -q -- "$f"
}
mut base PriceOfBread.SimCore/Model.cs 'internal const double HydroMwPerSeat = 0.75;' 'internal const double HydroMwPerSeat = 0.75;'
mut mu1 PriceOfBread.SimCore/EconomyStep.cs 'double hydroEta = region.HydroEta();' 'double hydroEta = 1.0;'
mut mu1b PriceOfBread.SimCore/Model.cs 'internal static double HydroEtaOf(double h, double e, double dw) => h > 0 ? h / (h + e + dw) : 0.0;' 'internal static double HydroEtaOf(double h, double e, double dw) => 1.0;'
mut mu2 PriceOfBread.SimCore/Catalog.cs '        new("ガス灯", GasId, "", DiscoveryField.Product, 1810, Replaces: LampOilId),' ''
mut mu3 PriceOfBread.SimCore/Catalog.cs 'public const int SodaAshId = 90;' 'public const int SodaAshId = 128;'
mut mu4 PriceOfBread.SimCore/Model.cs 'PoliticalQuantities.Clamp01(InfraFill + c.SoapSanitationWeight * SoapFill);' 'PoliticalQuantities.Clamp01(InfraFill + c.SoapSanitationWeight * SoapFill + 0.2 * HousingFill);'
# 追記 §11（腕の前の反証役の高と中 1）
mut mu5 PriceOfBread.SimCore/EconomyStep.cs 'sum += Region.IsHydroRecipe(p) ? pf * p.LastInputFill * hydroEta : pf * p.LastInputFill;' 'sum += pf * p.LastInputFill;'
mut mu6 PriceOfBread.SimCore/EconomyStep.cs '{ s.Capacity *= hydroEta; s.HeadsLastMonth *= hydroEta; }' '{ s.Capacity *= hydroEta; }'
mut mu7 PriceOfBread.SimCore/places.json '"name": "琉球", "lat": 26.2, "lon": 127.7, "kind": "target", "culture": "琉球", "religion": "土着信仰", "hydro": 10}' '"name": "琉球", "lat": 26.2, "lon": 127.7, "kind": "target", "culture": "琉球", "religion": "土着信仰"}'
echo "END" >> "$OUT"
