cd D:/PoB_work/wt_c286rn
for m in M1 M2 M3 M4; do
  python -I -X utf8 D:/PoB_work/c286rn_work/mut.py $m
  dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c286rn_art --filter "FullyQualifiedName~RecipeLabelTests|FullyQualifiedName~BreakDetectionTests" > D:/PoB_work/c286rn_work/mut_$m.log 2>&1
  git checkout -- PriceOfBread.SimCore
done
echo done > D:/PoB_work/c286rn_work/mut.done
