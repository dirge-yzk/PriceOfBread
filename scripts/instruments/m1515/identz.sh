#!/usr/bin/env bash
# (1515) 合流の腕 Z（m1505/identz.sh の写し・ident 段 2〔sm が InstrumentsUrx・tf が InstrumentsBuyShadow を触る＝全ての表〕・PRUNE は既定〔この回は計器の列を足す線が無い＝INSRAW は採れば M の生・採らなければ keep_1509 のまま〕・木は cb・sm・pt・zl・tf を合わせて TargetStockByDemand を 0 へ戻した使い捨ての木 wt_m1515z・作業は D:）。
#   宣言：--tests-delta 12（cb 0・sm 3・pt 4・zl 0・tf 5）・--saveleak・--ng。--grown-ok・--added-tables・--cost-allow・--removed-cols は無し。
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/m1515_work/identz.mark bash scripts/instruments/m1515/identz.sh   （run_in_background で起こす）
unset POB_INSTRUMENTS_TABLES
W=D:/PoB_work/m1515_work
export TEMP=D:/PoB_work/m1515z_tmp TMP=D:/PoB_work/m1515z_tmp
mkdir -p $TEMP
cd D:/PoB_work/wt_m1515z || exit 2
FREE=$(python -c "import shutil;print(round(shutil.disk_usage('D:/').free/1e9,2))")
echo "identZ start $(date '+%F %T') tree=$(git rev-parse --short=9 HEAD) Dfree=${FREE}GB armsfree=$(bash scripts/instruments/tools/arms.sh free)" >> $W/arms_start.txt
echo "m1515z $(date '+%F %T')" > D:/PoB_work/heavy_m1515z.run
bash scripts/instruments/ident/ident.sh run m1515z --tree D:/PoB_work/wt_m1515z --work D:/PoB_work/ident_m1515z --saveleak --ng --save 20261202 --stage2 --tests-delta ${TD:-12}
RC=$?
rm -f D:/PoB_work/heavy_m1515z.run
echo "identZ end $(date '+%F %T') rc=$RC" >> $W/arms_start.txt
exit $RC
