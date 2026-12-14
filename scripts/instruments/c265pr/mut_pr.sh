#!/bin/bash
# (1902) c265pr 突然変異の台本：使い捨ての worktree（引数 1）で M1〜M6 を 1 つずつ当て、名指しの --filter で門を回し、差分と赤緑を出力フォルダ（引数 2）へ書く。
# 呼び方：bash mut_pr.sh <使い捨ての木> <出力フォルダ> <隔離ビルドの道> [rec23|rec2]（rec23＝034e595d6 の推奨 2＋3 の木・rec2＝9f8b1f86a 以後の推奨 2 だけの木）
T="$1"; O="$2"; A="$3"; MODE="${4:-rec23}"
R="python -I -X utf8 $T/scripts/instruments/tools/replace1.py"
F="FullyQualifiedName~PriceOfBread.Tests.PriceRoundTripTests.|FullyQualifiedName~PriceOfBread.Tests.InstrumentsImcapTests."
[ "$MODE" = rec2 ] && F="$F|FullyQualifiedName~PriceOfBread.Tests.PriceSupplyImportOnceImTests."
mkdir -p "$O"
mf=PriceOfBread.SimCore/MarketFlow.cs; sm=PriceOfBread.SimCore/Simulation.cs; im=PriceOfBread.SimCore/Instruments/InstrumentsImcap.cs
run() {
  name="$1"; file="$2"; old="$3"; new="$4"
  ( cd "$T" && $R "$file" "$old" "$new" ) > "$O/$name.apply.txt" 2>&1
  ( cd "$T" && git diff -- "$file" ) > "$O/$name.diff"
  ( cd "$T" && dotnet test PriceOfBread.Tests/PriceOfBread.Tests.csproj -c Release --artifacts-path "$A" --filter "$F" --logger "trx;LogFileName=$O/$name.trx" ) > "$O/$name.log" 2>&1
  python -I -X utf8 -c "
import re,sys
t=open(sys.argv[1],'rb').read().decode('utf-8')
for m in re.finditer(r'<UnitTestResult [^>]*testName=\"([^\"]+)\"[^>]*outcome=\"(\w+)\"',t): print(sys.argv[2]+'\t'+m.group(2)+'\t'+m.group(1).replace('PriceOfBread.Tests.',''))
" "$O/$name.trx" "$name" >> "$O/result.tsv"
  ( cd "$T" && git checkout -q -- "$file" )
}
: > "$O/result.tsv"
if [ "$MODE" = rec23 ]; then
run M0 $mf "double flowIn = m.LastProduced;" "double flowIn = m.LastProduced;"
run M1 $mf "double flowIn = m.LastProduced;" "double flowIn = m.LastProduced + m.LastImport;"
run M2 $mf "coef.TargetStockBuffer * demand * DetMath.Pow(priceOverRef, coef.PriceElasticity);" "coef.TargetStockBuffer * demand;"
run M3 $mf "DetMath.Pow(priceOverRef, coef.PriceElasticity)" "DetMath.Pow(priceOverRef, -coef.PriceElasticity)"
run M4 $sm "MarketFlow.PriceOverRef(m.Price, gd.RefPrice, World.PriceLevel) : 1.0);   // (1902) c265pr 月の歩と同じ比（州の物価は" "1.0 : 1.0);   // (1902) c265pr 月の歩と同じ比（州の物価は"
run M5 $mf "if (monthStart) m.TargetStock = TargetStockOf(" "m.TargetStock = TargetStockOf("
run M6 $im "a.SumOld += oldS; a.SumNew += newS;" "a.SumOld += newS; a.SumNew += oldS;"
else
run M0 $mf "double flowIn = m.LastProduced;" "double flowIn = m.LastProduced;"
run M1 $mf "double flowIn = m.LastProduced;" "double flowIn = m.LastProduced + m.LastImport;"
run M6 $im "a.SumOld += oldS; a.SumNew += newS;" "a.SumOld += newS; a.SumNew += oldS;"
fi
echo done > "$O/mut.done"
