#!/usr/bin/env bash
# 本の回しの後：E の種 1・2 を回し直し（全期間の筋＝_seq のため・腕 E と同じ設定）
B=/tmp/claude-0/s/651320953502/scratchpad/band3
while [ ! -f $B/all_done ]; do sleep 20; done
$B/run_arm.sh E_r "WageClampMin=1e-9;WageClampMax=1e12;PriceFactorMin=0" 0 0 1 2 2
while [ ! -f $B/arm_E_r/rc ]; do sleep 5; done
PYTHONUTF8=1 nice -n 10 python3 -I /home/user/PriceOfBread/measurements/lx1215_bandprobe3/agg3.py $B/arm_E_r/ins $B/out/E_r > $B/out/E_r.agglog 2>&1 && touch $B/out/E_r.aggdone && rm -rf $B/arm_E_r/ins
touch $B/chain2_done
