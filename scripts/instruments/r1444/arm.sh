#!/usr/bin/env bash
# (1444) c155kp の腕 1 本（sd の 3 旗を 0）：bash arm.sh <腕の名> <木の sha>
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/r1444_work/<腕>.mark bash D:/PoB_work/r1444_work/r1444/arm.sh ...（run_in_background で起こす）
export POB_WORK=D:/PoB_work/r1444_work
export TEMP=$POB_WORK/tmp TMP=$POB_WORK/tmp
export POB_INSTRUMENTS_TABLES="sbu_s,dcont_s,facfloor2_s,region_s,pop_s,nation_s"
mkdir -p $TEMP
A=${1:?腕}; T=${2:?木}
R=C:/Users/dirge/Documents/PriceOfBread
S=$R/scripts/instruments
echo "FactionFloorByRegion=0;FactionStrengthByMilitancy=0;SatReadersToDiscontent=0" > $POB_WORK/coef_$A.txt
FREE=$(python -c "import shutil;print(round(shutil.disk_usage('D:/').free/1e9,2))")
HV=$(ls D:/PoB_work/heavy_*.run 2>/dev/null | wc -l)
echo "$A start $(date '+%F %T') tree=$T Dfree=${FREE}GB heavy=$HV armsfree=$(bash $S/tools/arms.sh free)" >> $POB_WORK/arms_start.txt
python -c "import sys;sys.exit(0 if $FREE>=38 else 1)" || { echo "DFREE_SHORT ${FREE}GB" >> $POB_WORK/arms_start.txt; exit 6; }
[ "$HV" -ge 2 ] && { echo "HEAVY_BUSY $HV" >> $POB_WORK/arms_start.txt; exit 7; }
echo "r1444 $A $(date '+%F %T')" > D:/PoB_work/heavy_r1444.run
POB_REPO=$R bash $S/batch.sh prep $A commit:$T plain || { rm -f D:/PoB_work/heavy_r1444.run; exit 5; }
INS=1 bash $S/batch.sh run $A 10 1
RC=$?
rm -f D:/PoB_work/heavy_r1444.run
echo "$A end $(date '+%F %T') rc=$RC" >> $POB_WORK/arms_start.txt
exit $RC
