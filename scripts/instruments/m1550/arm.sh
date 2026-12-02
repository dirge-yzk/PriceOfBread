#!/usr/bin/env bash
# (1550) 合流（m1533 の写し）の腕 1 本（m1515/arm.sh の写し・作業フォルダは WORKD で替えられる〔既定 D:/PoB_work/m1550_work・重い仕事の印は E: の腕でも D:/PoB_work に置く〕・計器つきの腕は D:/PoB_work/heavy_<腕>.run を置く）：bash arm.sh <腕の名> <木の sha> <種の数> <種の起点> <ins 1|0> [SupplySlope の値]
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/m1550_work/<腕>.mark bash scripts/instruments/m1550/arm.sh ...   （run_in_background で起こす）
#   POB_WORK＝D:/PoB_work/m1550_work。成績表 $W/b<N>_<腕>_<N>[_s<起点>].txt・生 $W/out_<TAG>/ins。
export POB_WORK=${WORKD:-D:/PoB_work/m1550_work}; HV=D:/PoB_work
export TEMP=$POB_WORK/tmp TMP=$POB_WORK/tmp
if [ -n "${ARM_TABLES:-}" ]; then export POB_INSTRUMENTS_TABLES="$ARM_TABLES"; else unset POB_INSTRUMENTS_TABLES; fi   # 表を絞る腕（S11・ヌル腕）は ARM_TABLES で渡す
mkdir -p $TEMP
A=${1:?腕}; T=${2:?木}; N=${3:?種の数}; SB=${4:?起点}; I=${5:?ins}; SS=${6:-}
S=D:/PoB_work/wt_m1550/scripts/instruments
if [ -n "${COEF:-}" ]; then echo "$COEF" > $POB_WORK/coef_$A.txt; elif [ -n "$SS" ]; then echo "SupplySlope=$SS" > $POB_WORK/coef_$A.txt; else rm -f $POB_WORK/coef_$A.txt; fi   # (1550) COEF＝旗の腕の POB_COEF（帰属の腕）
FREE=$(python -c "import shutil;print(round(shutil.disk_usage('${POB_WORK:0:2}/').free/1e9,2))")
echo "$A start $(date '+%F %T') tree=$T Dfree=${FREE}GB armsfree=$(bash $S/tools/arms.sh free) coef=$(cat $POB_WORK/coef_$A.txt 2>/dev/null)" >> $POB_WORK/arms_start.txt
[ "$I" = 1 ] && echo "$A $(date '+%F %T')" > $HV/heavy_m1550$A.run
POB_REPO=D:/PoB_work/wt_m1550 bash $S/batch.sh prep $A commit:$T plain || exit 5
if [ "$I" = 1 ]; then INS=1 bash $S/batch.sh run $A $N $SB; else bash $S/batch.sh run $A $N $SB; fi
RC=$?
rm -f $HV/heavy_m1550$A.run
echo "$A end $(date '+%F %T') rc=$RC" >> $POB_WORK/arms_start.txt
exit $RC
