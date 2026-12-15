#!/usr/bin/env bash
# 腕が終わったら抜き出し（agg3.py）を走らせ、成功したら生の表を消す
B=/tmp/claude-0/s/651320953502/scratchpad/band3
A=/home/user/PriceOfBread/measurements/lx1215_bandprobe3/agg3.py
for P in E_1 E1_1 E_5 E1_5 E_9 E1_9 C12a C12b S1 S2; do
  while [ ! -f $B/arm_$P/rc ]; do sleep 20; done
  if [ ! -f $B/out/$P.aggdone ]; then
    S0=$(date +%s)
    PYTHONUTF8=1 nice -n 10 python3 -I $A $B/arm_$P/ins $B/out/$P > $B/out/$P.agglog 2>&1
    RC=$?
    echo "rc=$RC sec=$(( $(date +%s)-S0 ))" >> $B/out/$P.agglog
    if [ $RC = 0 ]; then touch $B/out/$P.aggdone; du -sh $B/arm_$P/ins > $B/arm_$P/ins_size_final; rm -rf $B/arm_$P/ins; fi
  fi
done
touch $B/watch_done
