cd D:/PoB_work/wt_c274wn
out=D:/PoB_work/c274wn_work/mut_result.txt
: > $out
for k in M1 M2 M3 M4 M5 M6; do
  python -I -X utf8 D:/PoB_work/c274wn_work/mut.py $k
  dotnet test PriceOfBread.Tests.Ui -c Release --artifacts-path D:/PoB_work/c274wn_art --filter "FullyQualifiedName~NationBriefCacheTests" > D:/PoB_work/c274wn_work/mut_$k.txt 2>&1
  echo "$k: $(grep -E '^(成功|失敗)!' D:/PoB_work/c274wn_work/mut_$k.txt | head -1) | $(grep -E '^\s+(失敗|X|Failed) ' D:/PoB_work/c274wn_work/mut_$k.txt | head -3 | tr '\n' ';')" >> $out
  git checkout -- PriceOfBread.App/SimFactory.cs
done
echo done > D:/PoB_work/c274wn_work/mut.done
