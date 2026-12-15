#!/usr/bin/env bash
# 使い方：run_arm.sh <腕の名> <POB_COEF（空可）> <POB_BP3_EDU 0/1> <POB_BP3_S2 0/1> <種の起点> <種の数> <並列>
set -u
ARM=$1; COEF=${2:-}; EDU=$3; S2=$4; SB=$5; N=$6; PAR=$7
B=/tmp/claude-0/s/651320953502/scratchpad/band3
O=$B/arm_$ARM
rm -rf $O && mkdir -p $O/ins
cd /home/user/PriceOfBread/PriceOfBread.Runner
date -u +%FT%TZ > $O/start
df -BG --output=avail / | tail -1 > $O/disk_before
export POB_INSTRUMENTS=$O/ins
export POB_INSTRUMENTS_NATIONS=清,ロシア,オスマン,フランス,イギリス,プロイセン,オーストリア,日本,アメリカ
export POB_INSTRUMENTS_TABLES=sellr_s,cearn_s,cpop_s,class_s,pband_s,fiscal_s,capvan_s,pop_s,prodcap_s,fsx_s,pclamp_s,devcap_s,bp3m_s,bp3lf_s,bp3hi_s,bp3w_s,bp3e_s
export POB_COST_OUT=$O/cost.txt
if [ -n "$COEF" ]; then export POB_COEF="$COEF"; else unset POB_COEF; fi
if [ "$EDU" = 1 ]; then export POB_BP3_EDU=1; else unset POB_BP3_EDU; fi
if [ "$S2" = 1 ]; then export POB_BP3_S2=1; else unset POB_BP3_S2; fi
S0=$(date +%s.%N)
dotnet run -c Release --no-build -- selfplay-batch $N x $PAR $SB > $O/report.txt 2> $O/stderr.txt
RC=$?
S1=$(date +%s.%N)
echo "rc=$RC" > $O/rc
echo "$S0 $S1" | awk '{printf "%.1f\n", $2-$1}' > $O/wall_sec
date -u +%FT%TZ > $O/end
du -sh $O/ins | cut -f1 > $O/ins_size
df -BG --output=avail / | tail -1 > $O/disk_after
