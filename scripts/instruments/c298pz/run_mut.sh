# 使い捨ての木（D:/PoB_work/c298pz_work/mt）で μ0〜μ5 を回す：bash run_mut.sh <本線の StateBuildSignalTests.cs> <出力>
src=$1; out=$2; mt=D:/PoB_work/c298pz_work/mt
: > $out
for m in 0 cnt 1 2 3 4 5; do
  cp "$src" $mt/PriceOfBread.Tests/StateBuildSignalTests.cs
  python -I -X utf8 scripts/instruments/c298pz/mutate.py $mt/PriceOfBread.Tests/StateBuildSignalTests.cs $m
  echo "== m$m" >> $out
  (cd $mt && dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c298pz_mtart --filter "FullyQualifiedName~StateBuildSignalTests|FullyQualifiedName~StateBuildOrderTests|FullyQualifiedName~StateFractionalBuildTests|FullyQualifiedName~StatePendingBuildTests|FullyQualifiedName~NonSeatInputFillTests|FullyQualifiedName~AiBuildOutlayGateTests|FullyQualifiedName~BuildFillOutsideTests|FullyQualifiedName~BuildSeesVacancyTests|FullyQualifiedName~InstrumentsViTests|FullyQualifiedName~NsrateV1FillTests|FullyQualifiedName~OpeningFiscalAlignTests|FullyQualifiedName~SteelMarketAiTests" 2>&1 | grep -E "^  失敗|^   置ける|^   前提|^   CNT|^   .*が置かれ|成功!|失敗!|error" | cut -c1-260 >> $out)
done
touch $out.done
