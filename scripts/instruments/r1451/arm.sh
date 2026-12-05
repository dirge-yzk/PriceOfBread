#!/usr/bin/env bash
# (1451) 読む線 lo の腕 F0（c155ri/arm.sh の型）：bash arm.sh <腕の名> <木の sha> <種の数> <種の起点>
#   旗 0（POB_COEF RailInfraViaTransport=0）を main の木で回す。bg.sh で run_in_background。
export POB_WORK=D:/PoB_work/r1451_work
export TEMP=$POB_WORK/tmp TMP=$POB_WORK/tmp
export POB_INSTRUMENTS_TABLES="disc_s,disccontact_s,discflow_s,trrail_s,railspend_s,trnation_s,nation_s,pxmonth_s,stock_s,engineer_s,clock_s,nationgood_s,goods_s"
mkdir -p $TEMP
A=${1:?腕}; T=${2:?木}; N=${3:-10}; SB=${4:-1}
R=C:/Users/dirge/Documents/PriceOfBread
S=$R/scripts/instruments
echo "RailInfraViaTransport=0" > $POB_WORK/coef_$A.txt
FREE=$(python -c "import shutil;print(round(shutil.disk_usage('D:/').free/1e9,2))")
HV=$(ls D:/PoB_work/heavy_*.run 2>/dev/null | wc -l)
echo "$A start $(date '+%F %T') tree=$T Dfree=${FREE}GB heavy=$HV armsfree=$(bash $S/tools/arms.sh free) coef=$(cat $POB_WORK/coef_$A.txt)" >> $POB_WORK/arms_start.txt
python -c "import sys;sys.exit(0 if $FREE>=39 else 1)" || { echo "DFREE_SHORT ${FREE}GB" >> $POB_WORK/arms_start.txt; exit 6; }
[ "$HV" -ge 2 ] && { echo "HEAVY_BUSY $HV" >> $POB_WORK/arms_start.txt; exit 7; }
echo "c156lo $A $(date '+%F %T')" > D:/PoB_work/heavy_lo.run
POB_REPO=$R bash $S/batch.sh prep $A commit:$T plain || { rm -f D:/PoB_work/heavy_lo.run; exit 5; }
INS=1 bash $S/batch.sh run $A $N $SB
RC=$?
rm -f D:/PoB_work/heavy_lo.run
echo "$A end $(date '+%F %T') rc=$RC" >> $POB_WORK/arms_start.txt
exit $RC
