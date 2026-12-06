#!/usr/bin/env bash
# (1678) 壁時計（(1655) c196dp/wall.sh の写し）：同じ機械・同じ時・A＝前（4ce6a5d02 のビルド）／B＝後（この線のビルド）を交互に 3 組・種 1・200 四半期・
# どちらも既定の口（POB_PARDIP 1＝並列）・POB_TIME=1 で段の秒も取る。使い捨て。最後に印 $W/wall.done（rc=0 …）を書く。
# 呼び方：bash wall.sh <前の Runner.exe> <後の Runner.exe> <出力フォルダ>
EA=${1:?前の Runner.exe}; EB=${2:?後の Runner.exe}; W=${3:?出力フォルダ}; mkdir -p $W
echo -e "arm\tk\twall_s\tdip_s\ttension_s\ttail_s" > $W/wall1.tsv
for k in 1 2 3; do
  for arm in A B; do
    if [ $arm = A ]; then EXE=$EA; else EXE=$EB; fi
    s=$(date +%s.%N)
    ( cd $W && POB_TIME=1 $EXE selfplay-batch 1 - 1 1 200 > $W/${arm}$k.out 2>&1 )
    e=$(date +%s.%N)
    dip=$(grep -P "^POB_TIME段\tDiplomacy.Step" $W/${arm}$k.out | cut -f4)
    ten=$(grep -P "^POB_TIME段\t外交:緊張の各本" $W/${arm}$k.out | cut -f4)
    tl=$(grep -P "^POB_TIME段\t外交:漂流・軍の形" $W/${arm}$k.out | cut -f4)
    echo -e "$arm\t$k\t$(python -I -c "print(round($e-$s,2))")\t$dip\t$ten\t$tl" >> $W/wall1.tsv
  done
done
grep -v "^POB_TIME段" $W/A1.out > $W/A1.rep; for f in $W/[AB][123].out; do grep -v "^POB_TIME段" $f | cmp -s - $W/A1.rep && echo "same $(basename $f)" || echo "DIFF $(basename $f)"; done > $W/repcmp.txt
echo "rc=0 wall" > $W/wall.done
exit 0
