#!/usr/bin/env bash
# (1647) 壁時計（同じ機械・同じ時・同じビルド・A＝POB_PARDISC=0〔今の逐次と同じ道〕／B＝既定 1・交互）。使い捨て。
W=/d/PoB_work/c194pd_work; mkdir -p $W/wall
DLL=D:/PoB_work/c194pd_art/bin/PriceOfBread.Runner/release/PriceOfBread.Runner.dll
echo -e "arm\tk\twall_s" > $W/wall/wall1.tsv
for k in 1 2 3; do
  for arm in A B; do
    if [ $arm = A ]; then pd=0; else pd=1; fi
    s=$(date +%s.%N)
    ( cd /d/PoB_work/wt_c194pd/PriceOfBread.Runner && POB_PARDISC=$pd dotnet $DLL selfplay-batch 1 - 1 1 200 > $W/wall/${arm}$k.out 2>&1 )
    e=$(date +%s.%N)
    echo -e "$arm\t$k\t$(python -I -c "print(round($e-$s,2))")" >> $W/wall/wall1.tsv
  done
done
( cd /d/PoB_work/wt_c194pd && POB_PARDISC=0 SEEDS=5 bash measure.sh D:/PoB_work/c194pd_work/wall/b5_A.txt selfplay-batch )
( cd /d/PoB_work/wt_c194pd && POB_PARDISC=1 SEEDS=5 bash measure.sh D:/PoB_work/c194pd_work/wall/b5_B.txt selfplay-batch )
