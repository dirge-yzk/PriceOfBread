# (2076) c307lm 突然変異 μ1〜μ3 を使い捨ての木で順に回す（盤 1・HouseholdProductionTests・FullChainTests）。
# 呼び方：bash scripts/instruments/c307lm/mu_run.sh <使い捨ての木> <作業フォルダ> <線の木>
T=$1; W=$2; L=$3
F="FullyQualifiedName~HouseholdLumberRingTests|FullyQualifiedName~HouseholdProductionTests|FullyQualifiedName~FullChainTests"
for k in mu1 mu2 mu3; do
  cd $T && git checkout -q -- PriceOfBread.SimCore/Simulation.cs
  python -I -X utf8 $L/scripts/instruments/c307lm/mutate_lm.py $T/PriceOfBread.SimCore/Simulation.cs $k > $W/$k.apply 2>&1
  TREE=$T ART=D:/PoB_work/c307lm_art_mu TAG=$k F="$F" bash $W/t1.sh
done
cd $T && git checkout -q -- PriceOfBread.SimCore/Simulation.cs
echo "rc=0 $(date +%T)" > $W/muall.done
