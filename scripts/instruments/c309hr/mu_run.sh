# (2089) c309hr 突然変異を使い捨ての木で順に回す（盤 1・HouseholdProductionTests）。
# 呼び方：bash scripts/instruments/c309hr/mu_run.sh <使い捨ての木> <作業フォルダ> <線の木> <変異の名...>
T=$1; W=$2; L=$3; shift 3
F="FullyQualifiedName~HouseholdLumberRingTests|FullyQualifiedName~HouseholdProductionTests"
for k in "$@"; do
  cd $T && git checkout -q -- PriceOfBread.SimCore/Simulation.cs PriceOfBread.SimCore/EconomyStep.cs PriceOfBread.Tests/HouseholdLumberRingTests.cs
  [ -n "$TESTSRC" ] && cp "$TESTSRC" $T/PriceOfBread.Tests/HouseholdLumberRingTests.cs
  if [ "$k" = none ]; then echo none > $W/$k.apply; else
  : > $W/$k.apply; for m in $(echo $k | tr + ' '); do python -I -X utf8 $L/scripts/instruments/c309hr/mutate_hr.py $T $m >> $W/$k.apply 2>&1; done; fi
  W=$W TREE=$T ART=D:/PoB_work/c309hr_art_mu TAG=$(echo $k | tr + _) F="$F" bash $L/scripts/instruments/c309hr/t1.sh
done
cd $T && git checkout -q -- PriceOfBread.SimCore/Simulation.cs PriceOfBread.SimCore/EconomyStep.cs PriceOfBread.Tests/HouseholdLumberRingTests.cs
echo "rc=0 $(date +%T)" > $W/muall.done
