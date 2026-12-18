#!/usr/bin/env bash
# (2053) c301cw 突然変異：使い捨ての木で EconomyStep.cs を 1 か所ずつ壊し、ConstructionLaborPerBundleTests の緑と赤を表にする。
# 使い方：bash mut_cw.sh <使い捨ての木> <出力のフォルダ>（木は git archive で作った写し・出力は試験の名ごとの合否）
set -u
T="$1"; O="$2"; mkdir -p "$O"
F="$T/PriceOfBread.SimCore/EconomyStep.cs"; cp "$F" "$O/EconomyStep.orig"
mut() {  # $1=名 $2=旧 $3=新
  cp "$O/EconomyStep.orig" "$F"
  if [ -n "$2" ]; then python -I -X utf8 "$T/scripts/instruments/tools/replace1.py" "$F" "$2" "$3" > "$O/$1.replace.txt" 2>&1 || { echo "$1 置き換え失敗" >> "$O/table.txt"; return; }; fi
  ( cd "$T" && dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c301cw_mut_art --filter "FullyQualifiedName~ConstructionLaborPerBundleTests" --logger "trx;LogFileName=$1.trx" --results-directory "$O" > "$O/$1.log" 2>&1 )
  echo "== $1" >> "$O/table.txt"
  grep -E "^\s+(失敗|合格) PriceOfBread" "$O/$1.log" | sed -E 's/^\s+//; s/ \[.*$//' >> "$O/table.txt"
  grep -E "合計:" "$O/$1.log" >> "$O/table.txt"
}
mut none "" ""
mut mu1 "conLaborUnits = conLaborPerUnit * construction;" "conLaborUnits = coef.ConstructionLaborWageFrac * buildCostPerUnit * construction / Math.Max(region.Markets[Catalog.LaborId].Price, Eps);"
mut mu2 "budget / conUnitMoney);" "budget / (buildCostPerUnit * (1.0 + coef.ConstructionLaborWageFrac)));"
mut mu3 "coef.ConstructionLaborWageFrac * BundleRef(coef) / Catalog.RefPrices[Catalog.LaborId];" "coef.ConstructionLaborWageFrac * buildCostPerUnit / Catalog.RefPrices[Catalog.LaborId];"
mut mu4 "coef.ConstructionLaborWageFrac * BundleRef(coef) / Catalog.RefPrices[Catalog.LaborId];" "coef.ConstructionLaborWageFrac * BundleRef(coef) / 1.0;"
cp "$O/EconomyStep.orig" "$F"
echo done > "$O/mut.done"
