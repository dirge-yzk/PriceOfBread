cd D:/PoB_work/wt_c319tc
rm -f D:/PoB_work/c319tc_work/mut_raw.tsv
mkdir -p D:/PoB_work/c319tc_work
for m in M1 M2 M3 M4 M5 M6; do
  python -I -X utf8 scripts/instruments/c319tc/mut.py $m
  r=$(dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c319tc_art --filter "FullyQualifiedName~TaxChainMechanismTests" 2>&1 | grep -E "^\s+失敗 |成功!|失敗!|error CS" | sed 's/ \[[0-9]* ms\]//' | cut -c1-120 | tr '\n' ' ')
  printf '%s\t%s\n' $m "$r" >> D:/PoB_work/c319tc_work/mut_raw.tsv
  git checkout -q -- PriceOfBread.SimCore/Fiscal.cs PriceOfBread.SimCore/Politics.cs PriceOfBread.SimCore/Coefficients.cs PriceOfBread.SimCore/EconomyStep.cs
done
# md の木（c318md の Catalog.cs・goods.json を写す）で緑か
git show origin/c318md:PriceOfBread.SimCore/Catalog.cs > PriceOfBread.SimCore/Catalog.cs
git show origin/c318md:PriceOfBread.SimCore/goods.json > PriceOfBread.SimCore/goods.json
r=$(dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c319tc_art --filter "FullyQualifiedName~TaxChainMechanismTests|FullyQualifiedName~PolicyPoliticsTests.実税が重い世界" 2>&1 | grep -E "^\s+失敗 |成功!|失敗!|error CS" | cut -c1-160 | tr '\n' ' ')
printf '%s\t%s\n' MD "$r" >> D:/PoB_work/c319tc_work/mut_raw.tsv
git checkout -q -- PriceOfBread.SimCore/Catalog.cs PriceOfBread.SimCore/goods.json
echo done > D:/PoB_work/c319tc_work/mut.done
