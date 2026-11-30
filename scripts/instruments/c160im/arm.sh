#!/usr/bin/env bash
# (1479) c160im 腕 B（c159pr/arm.sh の写し・作業フォルダと表と印の名だけ替えた）：bash arm.sh <腕の名> <木の sha>
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/c160im_work/<腕>.mark bash scripts/instruments/c160im/arm.sh ...   （run_in_background で起こす）
#   計器つき 10 種・種 1〜10・9 国・表を絞る。起こす直前に D: の空き 45GB 以上（35GB＋腕の量 約 10GB〈推〉）を測り、heavy_c160im.run を書いて終わりに消す。
export POB_WORK=D:/PoB_work/c160im_work
export TEMP=$POB_WORK/tmp TMP=$POB_WORK/tmp
export POB_INSTRUMENTS_NATIONS=清,ロシア,オスマン,フランス,イギリス,プロイセン,オーストリア,日本,アメリカ
export POB_INSTRUMENTS_TABLES="nationgood_s,mongood_s,monlaw_s,monai_s,satneeds_s,s7staple_s,pxgoods_s,goods_s,nation_s,region_s,migration_s,xmig_s,subst_s,sellr_s,pxmonth_s,stock_s,wars_s,wexit_s,casualty_s,scalars_s,fiscal_s,class_s,disc_s,disccontact_s,trnation_s"
mkdir -p $TEMP
A=${1:?腕}; T=${2:?木}
S=D:/PoB_work/wt_c160im/scripts/instruments
FREE=$(python -c "import shutil;print(round(shutil.disk_usage('D:/').free/1e9,2))")
HV=$(ls D:/PoB_work/heavy_*.run 2>/dev/null | wc -l)
echo "$A start $(date '+%F %T') tree=$T Dfree=${FREE}GB heavy=$HV armsfree=$(bash $S/tools/arms.sh free)" >> $POB_WORK/arms_start.txt
python -c "import sys;sys.exit(0 if $FREE>=45 else 1)" || { echo "DFREE_SHORT ${FREE}GB" >> $POB_WORK/arms_start.txt; exit 6; }
[ "$HV" -ge 2 ] && { echo "HEAVY_BUSY $HV" >> $POB_WORK/arms_start.txt; exit 7; }
echo "c160im $A $(date '+%F %T')" > D:/PoB_work/heavy_c160im.run
POB_REPO=D:/PoB_work/wt_c160im bash $S/batch.sh prep $A commit:$T plain || { rm -f D:/PoB_work/heavy_c160im.run; exit 5; }
INS=1 bash $S/batch.sh run $A 10 1
RC=$?
rm -f D:/PoB_work/heavy_c160im.run
echo "$A end $(date '+%F %T') rc=$RC" >> $POB_WORK/arms_start.txt
exit $RC
