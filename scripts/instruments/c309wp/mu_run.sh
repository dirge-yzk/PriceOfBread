# (2087) c309wp 突然変異を順に回す（使い捨ての木 mainT＝origin/main＋この線の差分・boardP＝盤 P の木＋エンジンの差分）。
# 呼び方：bash scripts/instruments/c309wp/mu_run.sh  → D:/PoB_work/c309wp_work/t_mu*.{log,trx,done}・bp_mu*.txt・mu.done
W=D:/PoB_work/c309wp_work
S=D:/PoB_work/wt_c309wp/scripts/instruments/c309wp
M=$W/mainT; P=$W/boardP
rm -f $W/mu.done
for mu in mu1 mu2 mu3 mu4; do
  cd $M && git checkout -q -- . && git apply $W/line.patch && cp D:/PoB_work/wt_c309wp/PriceOfBread.Tests/HouseholdPaperTests.cs PriceOfBread.Tests/
  python -I -X utf8 $S/mutate_wp.py $M $mu >> $W/mu.log 2>&1
  bash $S/t.sh $M $mu
  if [ $mu = mu1 ] || [ $mu = mu2 ]; then
    cd $P && git checkout -q -- PriceOfBread.SimCore/Simulation.cs && git apply $W/sim.patch
    python -I -X utf8 $S/mutate_wp.py $P $mu >> $W/mu.log 2>&1
    bash $S/bp.sh $P $mu
    cd $P && git checkout -q -- PriceOfBread.SimCore/Simulation.cs && git apply $W/sim.patch
  fi
done
cd $M && git checkout -q -- . && rm -f PriceOfBread.Tests/HouseholdPaperTests.cs
echo "done $(date +%T)" > $W/mu.done
