# 清の直接税と年 GDP を別々に出す（基線と md を写した木）。使い方：bash qing_split.sh
W=D:/PoB_work/c319mq_work
F=PriceOfBread.Tests/StartWarmupTests.cs
for t in base md; do
  cd $W/t_$t || exit 1
  python -I -X utf8 D:/PoB_work/wt_c319mq/scripts/instruments/tools/replace1.py $F 'Assert.InRange(Direct(names.IndexOf("清")), 0.005, 0.03);' 'var wq = sim.Nations[names.IndexOf("清")].World; double monq = 0; foreach (var r in wq.Regions) monq -= r.StateSpent[(int)TreasuryCat.StateMonopoly]; Assert.Fail($"QSPLIT rev={wq.LastRevenuePerMonth.Value:R} mon={monq:R} tar={System.Math.Max(0, wq.LastTariffRevenuePerClearing):R} gdp={wq.NominalGdpPerMonth.Value:R} direct={Direct(names.IndexOf("清")):R}");'
  dotnet test PriceOfBread.Tests -c Release --artifacts-path $W/art_$t --filter "FullyQualifiedName~StartWarmupTests3.開幕の歳入は所得税なし" > $W/qs_$t.log 2>&1
  echo "$t $(grep -o 'QSPLIT [^"]*' $W/qs_$t.log | head -1)" >> $W/qs_raw.txt
  git checkout -q -- $F
done
echo done > $W/qs.done
