#!/usr/bin/env bash
# 使い方：run.sh <腕の名> <POB_SEWER> <POB_COEF（空可）> <種の起点> <種の数> <並列> [main]
set -u
ARM=$1; SW=$2; COEF=${3:-}; SB=$4; N=$5; PAR=$6; MAIN=${7:-}
B=/tmp/claude-0/s/651320953502/scratchpad/sewer
O=$B/arm_$ARM
rm -rf $O && mkdir -p $O/ins
T=cearn_s,fiscal_s,pop_s,bp3m_s,bp3lf_s,bp3w_s,bp3e_s,bp3g_s
if [ -n "$MAIN" ]; then cd /tmp/claude-0/s/651320953502/scratchpad/mainwt/PriceOfBread.Runner
else cd /home/user/PriceOfBread/PriceOfBread.Runner; fi
date -u +%FT%TZ > $O/start
if [ -n "$MAIN" ]; then unset POB_INSTRUMENTS; else export POB_INSTRUMENTS=$O/ins; fi
export POB_INSTRUMENTS_NATIONS=清,ロシア,オスマン,フランス,イギリス,プロイセン,オーストリア,日本,アメリカ
export POB_INSTRUMENTS_TABLES=$T
export POB_COST_OUT=$O/cost.txt
unset POB_BP3_EDU POB_BP3_S2
if [ -n "$COEF" ]; then export POB_COEF="$COEF"; else unset POB_COEF; fi
if [ "$SW" != 0 ]; then export POB_SEWER=$SW; else unset POB_SEWER; fi
S0=$(date +%s.%N)
dotnet run -c Release --no-build -- selfplay-batch $N x $PAR $SB ${8:-} > $O/report.txt 2> $O/stderr.txt
RC=$?
S1=$(date +%s.%N)
echo "rc=$RC" > $O/rc
echo "$S0 $S1" | awk '{printf "%.1f\n", $2-$1}' > $O/wall_sec
date -u +%FT%TZ > $O/end
du -sh $O/ins | cut -f1 > $O/ins_size
(cd $O/ins && ls *.tsv 2>/dev/null | xargs -r -P4 -n1 gzip -1)
du -sh $O/ins | cut -f1 > $O/ins_gz_size
