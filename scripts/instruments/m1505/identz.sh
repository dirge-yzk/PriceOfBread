#!/usr/bin/env bash
# (1505) 合流の腕 Z（m1487/identz.sh の写し・ident 段 2〔cg が計器 clsflow_s に列を足す＝全ての表〕・PRUNE=0〔lk を採らない時に INSRAW へ回せるように〕・木は cg・sf・zd・lk を合わせて TradeBuyFillsStockGap を 0 へ戻した使い捨ての木 wt_m1505z・作業は D:）。
#   宣言：--grown-ok clsflow_s（cg）・--tests-delta 13（cg 7・sf 1・zd 0・lk 5）・--saveleak（既定どおり）。--added-tables・--cost-allow・--removed-cols は無し。
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/m1505_work/identz.mark bash scripts/instruments/m1505/identz.sh   （run_in_background で起こす）
unset POB_INSTRUMENTS_TABLES
W=D:/PoB_work/m1505_work
export TEMP=D:/PoB_work/m1505z_tmp TMP=D:/PoB_work/m1505z_tmp PRUNE=0
mkdir -p $TEMP
cd D:/PoB_work/wt_m1505z || exit 2
FREE=$(python -c "import shutil;print(round(shutil.disk_usage('D:/').free/1e9,2))")
echo "identZ start $(date '+%F %T') tree=$(git rev-parse --short=9 HEAD) Dfree=${FREE}GB armsfree=$(bash scripts/instruments/tools/arms.sh free)" >> $W/arms_start.txt
echo "m1505z $(date '+%F %T')" > D:/PoB_work/heavy_m1505z.run
bash scripts/instruments/ident/ident.sh run m1505z --tree D:/PoB_work/wt_m1505z --work D:/PoB_work/ident_m1505z --saveleak --ng --save 20261201 --stage2 --tests-delta ${TD:-13} --grown-ok clsflow_s
RC=$?
rm -f D:/PoB_work/heavy_m1505z.run
echo "identZ end $(date '+%F %T') rc=$RC" >> $W/arms_start.txt
exit $RC
