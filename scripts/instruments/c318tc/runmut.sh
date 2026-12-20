cd D:/PoB_work/c318tc_work
for m in M1 M2 M3; do
  python -I -X utf8 mut1.py $m
  r=$(cd t_base && dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c318tc_art_base --filter "FullyQualifiedName~TaxChainMechanismTests" 2>&1 | grep -E "^\s+失敗 |成功!|失敗!|error CS" | cut -c1-200 | tr '\n' ' ')
  echo -e "$m\t$r" >> mut_tc_raw.tsv
  (cd t_base && git checkout -q -- PriceOfBread.SimCore/Fiscal.cs PriceOfBread.SimCore/Model.cs PriceOfBread.SimCore/Politics.cs)
done
echo done > mut.done
