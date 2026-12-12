#!/usr/bin/env bash
# (1829) c247hy 突然変異の台本（c235el/mut_el.sh を写して試験と門の名を替えた）：使い捨ての木 <木> に突然変異を 1 本ずつ当て、ビルドして門の試験（HydroMachineMidLifeTests と ElecInfraRemovalHydroTests）を名指しで回し、門ごとの赤と緑を <出力> に書く。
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
    dotnet test PriceOfBread.Tests/PriceOfBread.Tests.csproj -c Release --artifacts-path "$ART" --no-build --filter "FullyQualifiedName~HydroMachineMidLifeTests|FullyQualifiedName~ElecInfraRemovalHydroTests" > "$ART.test_$name.log" 2>&1
    for g in HydroMachineMidLifeTests.G1_ HydroMachineMidLifeTests.G2_ HydroMachineMidLifeTests.G3_ HydroMachineMidLifeTests.G4_ ElecInfraRemovalHydroTests.G3_ ElecInfraRemovalHydroTests.G3b_ ElecInfraRemovalHydroTests.G3c_ ElecInfraRemovalHydroTests.G3d_ ElecInfraRemovalHydroTests.G4_; do
      if grep -q "失敗 PriceOfBread.Tests.$g" "$ART.test_$name.log"; then r=赤; else r=緑; fi
      echo -e "$name\t$g\t$r" >> "$OUT"
    done
    grep -E '合計' "$ART.test_$name.log" | sed "s/^/$name\t/" >> "$OUT"
  fi
  git checkout -q -- "$f"
}
mut base PriceOfBread.SimCore/Model.cs 'internal const double HydroMwPerSeat = 0.75;' 'internal const double HydroMwPerSeat = 0.75;'
mut mu1 PriceOfBread.SimCore/Simulation.cs 'producers.Add(new Producer { GoodId = Catalog.ElectricityId, RecipeName = "水力発電", Productivity = 1.4 * FullChainProductivityScale, Output = 0.5, Scale = 0.05, MarginalCost = Catalog.FactoryVa, LaborPopIndex = workerIdx, OwnerPopIndex = ownerIdx, RentShare = new Share(1.0), BuysLabor = true,
            Inputs = [new Input(Catalog.MachineryId, 0.302)' 'producers.Add(new Producer { GoodId = Catalog.ElectricityId, RecipeName = "水力発電", Productivity = 1.4 * FullChainProductivityScale, Output = 0.5, Scale = 0.05, MarginalCost = Catalog.FactoryVa, LaborPopIndex = workerIdx, OwnerPopIndex = ownerIdx, RentShare = new Share(1.0), BuysLabor = true,
            Inputs = [new Input(Catalog.MachineryId, 0.647)'
mut mu2 PriceOfBread.SimCore/Simulation.cs 'producers.Add(new Producer { GoodId = Catalog.ElectricityId, RecipeName = "水力発電", Productivity = 1.4 * FullChainProductivityScale, Output = 0.5, Scale = 0.05, MarginalCost = Catalog.FactoryVa, LaborPopIndex = 1, OwnerPopIndex = 2, RentShare = new Share(1.0), BuysLabor = true,
            Inputs = [new Input(Catalog.MachineryId, 0.302)' 'producers.Add(new Producer { GoodId = Catalog.ElectricityId, RecipeName = "水力発電", Productivity = 1.4 * FullChainProductivityScale, Output = 0.5, Scale = 0.05, MarginalCost = Catalog.FactoryVa, LaborPopIndex = 1, OwnerPopIndex = 2, RentShare = new Share(1.0), BuysLabor = true,
            Inputs = [new Input(Catalog.MachineryId, 0.647)'
mut mu3 PriceOfBread.SimCore/EconomyStep.cs 'if (!(coef.FactorySlots > 0 && coef.RecipeEquipment > 0 && FactoryEquipment.Eligible(s))) s.HeadsLastMonth *= hydroEta;' 's.HeadsLastMonth *= hydroEta;'
# (1829) 追記 §12：μ4＝条件を前の形（Eligible だけ）に戻す→G4 が赤
mut mu4 PriceOfBread.SimCore/EconomyStep.cs 'if (!(coef.FactorySlots > 0 && coef.RecipeEquipment > 0 && FactoryEquipment.Eligible(s))) s.HeadsLastMonth *= hydroEta;' 'if (!FactoryEquipment.Eligible(s)) s.HeadsLastMonth *= hydroEta;'
