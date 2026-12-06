#!/usr/bin/env bash
# (1659) 壁時計（記録・使い捨て）：同じ機械・同じ時・A＝前（48996e560 の Runner）／B＝後（c197ds の Runner）を交互に 3 組・種 1・200 四半期。報告の全行（POB_TIME の段を除く）を A1 と突き合わせる。
# 呼び方：bash wall.sh <A の Runner.exe> <B の Runner.exe> <出力フォルダ>
EA=${1:?A}; EB=${2:?B}; W=${3:?出力フォルダ}; mkdir -p $W
echo -e "arm\tk\twall_s" > $W/wall1.tsv
for k in 1 2 3; do
  for arm in A B; do
    if [ $arm = A ]; then EXE=$EA; else EXE=$EB; fi
    s=$(date +%s.%N)
    ( cd $W && $EXE selfplay-batch 1 - 1 1 200 > $W/${arm}$k.out 2>&1 )
    e=$(date +%s.%N)
    echo -e "$arm\t$k\t$(python -I -c "print(round($e-$s,2))")" >> $W/wall1.tsv
  done
done
grep -v "^POB_TIME段" $W/A1.out > $W/A1.rep; for f in $W/[AB][123].out; do grep -v "^POB_TIME段" $f | cmp -s - $W/A1.rep && echo "same $(basename $f)" || echo "DIFF $(basename $f)"; done > $W/repcmp.txt
exit 0
