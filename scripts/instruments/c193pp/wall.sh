#!/usr/bin/env bash
# 壁時計（同じ機械・同じ時・A＝基線 5b34f66c3／B＝線・交互）。使い捨て。
W=/d/PoB_work/c193pp_work; mkdir -p $W/wall
A=D:/PoB_work/c193pp_work/base_art/bin/PriceOfBread.Runner/release/PriceOfBread.Runner.dll
B=D:/PoB_work/c193pp_art/bin/PriceOfBread.Runner/release/PriceOfBread.Runner.dll
echo -e "arm\tk\twall_s" > $W/wall/wall1.tsv
for k in 1 2 3; do
  for arm in A B; do
    if [ $arm = A ]; then dll=$A; d=$W/base; else dll=$B; d=/d/PoB_work/wt_c193pp; fi
    s=$(date +%s.%N)
    ( cd $d/PriceOfBread.Runner && dotnet $dll selfplay-batch 1 - 1 1 200 > $W/wall/${arm}$k.out 2>&1 )
    e=$(date +%s.%N)
    echo -e "$arm\t$k\t$(python -I -c "print(round($e-$s,2))")" >> $W/wall/wall1.tsv
  done
done
( cd $W/base && SEEDS=5 bash measure.sh $W/wall/b5_A.txt selfplay-batch )
( cd /d/PoB_work/wt_c193pp && SEEDS=5 bash measure.sh $W/wall/b5_B.txt selfplay-batch )
