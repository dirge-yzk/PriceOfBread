#!/usr/bin/env bash
# (2339) 合流（波366）の腕 1 本（m2335/arm.sh の写し・道だけ m2339 へ）。M は WORKD 既定 D:/PoB_work/m2339M_work・素の 5 種は WORKD=D:/PoB_work/m2339B_work。S11 は WORKD=D:/PoB_work/m2339S_work と ARM_TABLES に measurements/m2339_20261227/s11_tables.txt〔132＝m2335 の 131＋relief_s〕の中身。
# 呼び方：bash scripts/instruments/tools/bg.sh <作業>/<腕>.mark bash scripts/instruments/m2339/arm.sh <腕の名> <木の sha> <種の数> <種の起点> <ins 1|0>
#   bash scripts/instruments/tools/bg.sh <作業>/<腕>.mark bash scripts/instruments/m1856/arm.sh ...   （run_in_background で起こす）
#   成績表 $W/b<N>_<腕>_<N>[_s<起点>].txt・生 $W/out_<TAG>/ins。表を絞る腕（S11）は ARM_TABLES で渡す。
export POB_WORK=${WORKD:-D:/PoB_work/m2339M_work}; HV=$(dirname $POB_WORK)
export TEMP=$POB_WORK/tmp TMP=$POB_WORK/tmp
if [ -n "${ARM_TABLES:-}" ]; then export POB_INSTRUMENTS_TABLES="$ARM_TABLES"; else unset POB_INSTRUMENTS_TABLES; fi
mkdir -p $TEMP
A=${1:?腕}; T=${2:?木}; N=${3:?種の数}; SB=${4:?起点}; I=${5:?ins}
S=D:/PoB_work/wt_m2339/scripts/instruments
rm -f $POB_WORK/coef_$A.txt
FREE=$(python -c "import shutil;print(round(shutil.disk_usage('${POB_WORK:0:2}/').free/1e9,2))")
echo "$A start $(date '+%F %T') tree=$T free=${FREE}GB armsfree=$(bash $S/tools/arms.sh free)" >> $POB_WORK/arms_start.txt
[ "$I" = 1 ] && echo "$A $(date '+%F %T')" > $HV/heavy_m2339$A.run
POB_REPO=D:/PoB_work/wt_m2339 bash $S/batch.sh prep $A commit:$T plain || exit 5
if [ "$I" = 1 ]; then INS=1 bash $S/batch.sh run $A $N $SB; else bash $S/batch.sh run $A $N $SB; fi
RC=$?
rm -f $HV/heavy_m2339$A.run
echo "$A end $(date '+%F %T') rc=$RC" >> $POB_WORK/arms_start.txt
exit $RC
