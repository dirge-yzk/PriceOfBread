# (2065) c304lb2 突然変異の台本：使い捨ての木で 1 つずつ入れて、予言の試験を回す。使い方: mut.sh <使い捨ての木> <出力の表>
T=$1; OUT=$2
cd "$T" || exit 1
P=scripts/instruments/c304lb2/mut_patch.py
run() { # 名 フィルタ
  git checkout -q -- PriceOfBread.SimCore PriceOfBread.Tests
  python -I -X utf8 $P "$1" || { echo "$1 PATCHFAIL" >> "$OUT"; return; }
  dotnet build PriceOfBread.Tests -c Release > "$OUT.$1.build" 2>&1 || { echo "$1 BUILDFAIL" >> "$OUT"; return; }
  dotnet test PriceOfBread.Tests -c Release --no-build --filter "$2" --logger "trx;LogFileName=$OUT.$1.trx" > "$OUT.$1.log" 2>&1
  echo "$1 rc=$? $(grep -E '合計|Total' "$OUT.$1.log" | tail -1)" >> "$OUT"
}
B=PriceOfBread.Tests
run M1 "FullyQualifiedName~$B.ProduceAtClearingTests.U1_"
F6="FullyQualifiedName~$B.TradeBilateralInstrumentTests.T2_|FullyQualifiedName~$B.TradeBilateralInstrumentTests.T4_|FullyQualifiedName~$B.TradeBilateralInstrumentTests.T7_|FullyQualifiedName~$B.BuyShadowInstrumentTests.T1_|FullyQualifiedName~$B.InstrumentsBuyShadowGateTests.T1_|FullyQualifiedName~$B.InstrumentsBuyShadowGateTests.T2_"
run M2 "$F6"
F3="FullyQualifiedName~$B.ProdcapInstrumentTests.P1_|FullyQualifiedName~$B.RecipeoutInstrumentTests.T1_|FullyQualifiedName~$B.NationgoodOutputEventTests.G1G2_"
run M3 "$F3"
run M3b "$F3"
git checkout -q -- PriceOfBread.SimCore PriceOfBread.Tests
echo done > "$OUT.done"
