cd D:/PoB_work/wt_c319mq
. scripts/instruments/suite/filters.sh
dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c319mq_art --filter "$(pob_filter fixed28)" 2>&1 | grep -E "^\s+失敗 |成功!|失敗!|error CS" | cut -c1-200 > D:/PoB_work/c319mq_work/scan.txt
echo done > D:/PoB_work/c319mq_work/scan.done
