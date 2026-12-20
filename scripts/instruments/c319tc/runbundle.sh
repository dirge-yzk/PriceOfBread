cd D:/PoB_work/wt_c319tc
source scripts/instruments/suite/filters.sh
f="$(pob_filter fixed28 scan)"
dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c319tc_art --filter "$f|FullyQualifiedName~PolicyPoliticsTests|FullyQualifiedName~TaxChainMechanismTests" 2>&1 | grep -E "^\s+失敗 |成功!|失敗!|error CS" | cut -c1-200 > D:/PoB_work/c319tc_work/bundle.log
echo done > D:/PoB_work/c319tc_work/bundle.done
