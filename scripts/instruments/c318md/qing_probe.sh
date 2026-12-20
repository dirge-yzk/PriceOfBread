T=D:/PoB_work/c318md_work/mut
cd D:/PoB_work/wt_c318md
for m in μ0 none; do
  python -I -X utf8 scripts/instruments/c318md/mutate.py $T reset
  git -C $T checkout -- PriceOfBread.Tests/StartWarmupTests.cs
  [ "$m" != none ] && python -I -X utf8 scripts/instruments/c318md/mutate.py $T $m
  python -I -X utf8 scripts/instruments/tools/replace1.py $T/PriceOfBread.Tests/StartWarmupTests.cs 'Assert.InRange(Direct(names.IndexOf("清")), 0.005, 0.03);' 'Assert.Fail($"QDIRECT {Direct(names.IndexOf("清")):R}");'
  dotnet test $T/PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c318md_work/mut_art --filter "FullyQualifiedName~StartWarmupTests3.開幕の歳入は所得税なし" > D:/PoB_work/c318md_work/qing_$m.log 2>&1
  echo "$m $(grep -o 'QDIRECT [0-9.E-]*' D:/PoB_work/c318md_work/qing_$m.log | head -1)"
done
git -C $T checkout -- PriceOfBread.Tests/StartWarmupTests.cs
python -I -X utf8 scripts/instruments/c318md/mutate.py $T reset
