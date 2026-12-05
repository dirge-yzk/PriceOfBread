#!/usr/bin/env bash
# (1449) c156mp 腕 B（c156mp/arm.sh の写し・作業フォルダと木と表だけ替えた）：bash arm.sh <腕の名> <木の sha>
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/c156mp_work/<腕>.mark bash scripts/instruments/c156mp/arm.sh ...   （run_in_background で起こす）
#   計器つき 10 種・種 1〜10・表を絞る。起こす直前に D: の空き 38GB 以上を測り、heavy_c156mp.run を書いて終わりに消す。
export POB_WORK=D:/PoB_work/c156mp_work
export TEMP=$POB_WORK/tmp TMP=$POB_WORK/tmp
export POB_INSTRUMENTS_TABLES="nation_s,wars_s,wexit_s,region_s,popclose_s,migration_s,migcap_s,pop_s,xmig_s,stock_s,scalars_s,fiscal_s,pxmonth_s,lawstep_s,lawdir_s,monlaw_s"
mkdir -p $TEMP
A=${1:?腕}; T=${2:?木}
S=D:/PoB_work/wt_c156mp/scripts/instruments
FREE=$(python -c "import shutil;print(round(shutil.disk_usage('D:/').free/1e9,2))")
HV=$(ls D:/PoB_work/heavy_*.run 2>/dev/null | wc -l)
echo "$A start $(date '+%F %T') tree=$T Dfree=${FREE}GB heavy=$HV armsfree=$(bash $S/tools/arms.sh free)" >> $POB_WORK/arms_start.txt
python -c "import sys;sys.exit(0 if $FREE>=38 else 1)" || { echo "DFREE_SHORT ${FREE}GB" >> $POB_WORK/arms_start.txt; exit 6; }
[ "$HV" -ge 2 ] && { echo "HEAVY_BUSY $HV" >> $POB_WORK/arms_start.txt; exit 7; }
echo "c156mp $A $(date '+%F %T')" > D:/PoB_work/heavy_c156mp.run
POB_REPO=D:/PoB_work/wt_c156mp bash $S/batch.sh prep $A commit:$T plain || { rm -f D:/PoB_work/heavy_c156mp.run; exit 5; }
INS=1 bash $S/batch.sh run $A 10 1
RC=$?
rm -f D:/PoB_work/heavy_c156mp.run
echo "$A end $(date '+%F %T') rc=$RC" >> $POB_WORK/arms_start.txt
exit $RC
