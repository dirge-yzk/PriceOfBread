# (2080) c308lm 突然変異 μ1〜μ4 を使い捨ての木で順に回す（盤 1・HouseholdProductionTests・FullChainTests・LiquorFoldTests・MeatPriceDataTests）。
# 呼び方：bash scripts/instruments/c308lm/mu_run.sh <使い捨ての木> <作業フォルダ> <線の木>
T=$1; W=$2; L=$3
F="FullyQualifiedName~HouseholdLumberRingTests|FullyQualifiedName~HouseholdProductionTests|FullyQualifiedName~FullChainTests|FullyQualifiedName~LiquorFoldTests|FullyQualifiedName~MeatPriceDataTests"
for k in mu1 mu2 mu3 mu4; do
  cd $T && git checkout -q -- PriceOfBread.SimCore/Simulation.cs PriceOfBread.SimCore/EconomyStep.cs
  python -I -X utf8 $L/scripts/instruments/c308lm/mutate_lm.py $T $k > $W/$k.apply 2>&1
  W=$W TREE=$T ART=D:/PoB_work/c308lm_art_mu TAG=$k F="$F" bash $L/scripts/instruments/c308lm/t1.sh
done
cd $T && git checkout -q -- PriceOfBread.SimCore/Simulation.cs PriceOfBread.SimCore/EconomyStep.cs
echo "rc=0 $(date +%T)" > $W/muall.done
