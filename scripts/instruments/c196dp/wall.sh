#!/usr/bin/env bash
# (1655) 壁時計（同じ機械・同じ時・同じビルド・A＝POB_PARDIP=0〔組の順の逐次〕／B＝既定 1〔並列〕・交互・POB_TIME=1 で段の秒も取る）。使い捨て。
# 呼び方：bash wall.sh <Runner.exe> <出力フォルダ>
EXE=${1:?Runner.exe}; W=${2:?出力フォルダ}; mkdir -p $W
echo -e "arm\tk\twall_s\tdip_s\ttension_s\ttail_s" > $W/wall1.tsv
for k in 1 2 3; do
  for arm in A B; do
    if [ $arm = A ]; then pd=0; else pd=1; fi
    s=$(date +%s.%N)
    ( cd $W && POB_TIME=1 POB_PARDIP=$pd $EXE selfplay-batch 1 - 1 1 200 > $W/${arm}$k.out 2>&1 )
    e=$(date +%s.%N)
    dip=$(grep -P "^POB_TIME段\tDiplomacy.Step" $W/${arm}$k.out | cut -f4)
    ten=$(grep -P "^POB_TIME段\t外交:緊張の各本" $W/${arm}$k.out | cut -f4)
    tl=$(grep -P "^POB_TIME段\t外交:漂流・軍の形" $W/${arm}$k.out | cut -f4)
    echo -e "$arm\t$k\t$(python -I -c "print(round($e-$s,2))")\t$dip\t$ten\t$tl" >> $W/wall1.tsv
  done
done
grep -v "^POB_TIME段" $W/A1.out > $W/A1.rep; for f in $W/[AB][123].out; do grep -v "^POB_TIME段" $f | cmp -s - $W/A1.rep && echo "same $(basename $f)" || echo "DIFF $(basename $f)"; done > $W/repcmp.txt
exit 0
