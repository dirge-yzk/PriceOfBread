cd D:/PoB_work/wt_c278pb_mut
out=D:/PoB_work/wt_c278pb/measurements/m1955_20261216/mut_results.txt
: > $out
T=PriceOfBread.Tests/InstrumentsPricecostTests.cs
for pass in new old; do
  git checkout -q HEAD -- $T PriceOfBread.SimCore
  if [ $pass = old ]; then git show 04e1aa5e7:$T > $T; fi
  for m in M1 M2 M3 M4 M5; do
    python -I -X utf8 D:/PoB_work/c278pb_work/mut.py $m
    dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c278pb_art2 --filter "FullyQualifiedName~InstrumentsPricecostTests.T38|FullyQualifiedName~InstrumentsPricecostTests.T39" > D:/PoB_work/c278pb_work/mut_$pass$m.log 2>&1
    echo "$pass $m: $(grep -E '^(成功|失敗)!|^(Passed|Failed)!' D:/PoB_work/c278pb_work/mut_$pass$m.log | tail -1) | red: $(grep -E '^\s+(失敗|Failed) ' D:/PoB_work/c278pb_work/mut_$pass$m.log | sed 's/\[.*//' | tr '\n' ' ')" >> $out
    git checkout -q HEAD -- PriceOfBread.SimCore
  done
done
echo fin > D:/PoB_work/c278pb_work/mut.done
