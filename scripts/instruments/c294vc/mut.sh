# 木 D:/PoB_work/wt_c294vc_mut で μ1・μ2 を順に試す（生のログ D:/PoB_work/c294vc_work/mu*.log）
F="FullyQualifiedName~BuildSeesVacancyTests|FullyQualifiedName~InstrumentsViTests|FullyQualifiedName~BuildFillOutsideTests"
T=D:/PoB_work/wt_c294vc_mut
for m in 1 2; do
  git -C $T checkout -q -- PriceOfBread.SimCore/SelfPlay.cs
  python -I -X utf8 D:/PoB_work/wt_c294vc/scripts/instruments/c294vc/mut.py $T $m
  dotnet test $T/PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c294vc_mut_art --filter "$F" > D:/PoB_work/c294vc_work/mu$m.log 2>&1
  grep -E "^  失敗 |合格:" D:/PoB_work/c294vc_work/mu$m.log
done
git -C $T checkout -q -- PriceOfBread.SimCore/SelfPlay.cs
