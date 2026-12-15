#!/usr/bin/env bash
B=/tmp/claude-0/s/651320953502/scratchpad/band2
ARM=$1
until [ -f $B/arm_$ARM/rc ]; do sleep 20; done
cd /home/user/PriceOfBread/measurements/lx1215_bandprobe2
S=$(date +%s)
PYTHONUTF8=1 nice -n 10 python3 -I agg2.py $B/arm_$ARM/ins $B/out/$ARM > $B/out/$ARM.agglog 2>&1
echo "agg rc=$? sec=$(( $(date +%s) - S ))" >> $B/out/$ARM.agglog
cat $B/arm_$ARM/rc $B/arm_$ARM/wall_sec $B/arm_$ARM/ins_size; tail -3 $B/arm_$ARM/stderr.txt | cut -c1-300; tail -1 $B/out/$ARM.agglog
