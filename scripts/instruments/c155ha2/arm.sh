#!/usr/bin/env bash
# (1443) c155ha2 腕 B（c155ha2/arm.sh の写し・作業フォルダと木だけ替えた）：bash arm.sh <腕の名> <木の sha>
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/c155ha2_work/<腕>.mark bash scripts/instruments/c155ha2/arm.sh ...   （run_in_background で起こす）
#   計器つき 10 種・種 1〜10・表を絞る。起こす直前に D: の空き 38GB 以上を測り、heavy_c155ha2.run を書いて終わりに消す。
export POB_WORK=D:/PoB_work/c155ha2_work
export TEMP=$POB_WORK/tmp TMP=$POB_WORK/tmp
export POB_INSTRUMENTS_TABLES="nation_s,wars_s,wexit_s,region_s,popclose_s,migration_s,migcap_s,pop_s,xmig_s,stock_s,scalars_s,fiscal_s,pxmonth_s"
mkdir -p $TEMP
A=${1:?腕}; T=${2:?木}
S=D:/PoB_work/wt_c155ha2/scripts/instruments
FREE=$(python -c "import shutil;print(round(shutil.disk_usage('D:/').free/1e9,2))")
HV=$(ls D:/PoB_work/heavy_*.run 2>/dev/null | wc -l)
echo "$A start $(date '+%F %T') tree=$T Dfree=${FREE}GB heavy=$HV armsfree=$(bash $S/tools/arms.sh free)" >> $POB_WORK/arms_start.txt
python -c "import sys;sys.exit(0 if $FREE>=38 else 1)" || { echo "DFREE_SHORT ${FREE}GB" >> $POB_WORK/arms_start.txt; exit 6; }
[ "$HV" -ge 2 ] && { echo "HEAVY_BUSY $HV" >> $POB_WORK/arms_start.txt; exit 7; }
echo "c155ha2 $A $(date '+%F %T')" > D:/PoB_work/heavy_c155ha2.run
POB_REPO=D:/PoB_work/wt_c155ha2 bash $S/batch.sh prep $A commit:$T plain || { rm -f D:/PoB_work/heavy_c155ha2.run; exit 5; }
INS=1 bash $S/batch.sh run $A 10 1
RC=$?
rm -f D:/PoB_work/heavy_c155ha2.run
echo "$A end $(date '+%F %T') rc=$RC" >> $POB_WORK/arms_start.txt
exit $RC
