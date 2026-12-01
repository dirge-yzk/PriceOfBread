#!/usr/bin/env bash
# (1509) 合流の腕 Z（m1500/identz.sh の写し・ident 段 2〔cu が clsflow_s に列を足し fb が pinit_s の列を消す＝全ての表〕・PRUNE=0〔生を keep_1509/base_ins へ移す〕・木は合わせた木の使い捨て wt_m1509z〔detached〕）
#   宣言：--grown-ok clsflow_s（cu）・--removed-cols pinit_s:moTrendInitNeedsGdpFlag（fb）・--saveleak・--tests-delta 0（cu 2＋fb −2＋za 0）。--added-tables・--cost-allow は無し。
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/m1509_work/identz.mark bash scripts/instruments/m1509/identz.sh   （run_in_background で起こす）
unset POB_INSTRUMENTS_TABLES
W=D:/PoB_work/m1509_work
export TEMP=D:/PoB_work/m1509z_tmp TMP=D:/PoB_work/m1509z_tmp
mkdir -p $TEMP
cd D:/PoB_work/wt_m1509z || exit 2
FREE=$(python -c "import shutil;print(round(shutil.disk_usage('D:/').free/1e9,2))")
echo "identZ start $(date '+%F %T') tree=$(git rev-parse --short=9 HEAD) Dfree=${FREE}GB armsfree=$(bash scripts/instruments/tools/arms.sh free)" >> $W/arms_start.txt
echo "m1509z $(date '+%F %T')" > D:/PoB_work/heavy_m1509z.run
PRUNE=0 bash scripts/instruments/ident/ident.sh run m1509z --tree D:/PoB_work/wt_m1509z --work D:/PoB_work/ident_m1509z --saveleak --ng --save 20261201 --stage2 --tests-delta ${TD:-0} --grown-ok clsflow_s --removed-cols pinit_s:moTrendInitNeedsGdpFlag
RC=$?
rm -f D:/PoB_work/heavy_m1509z.run
echo "identZ end $(date '+%F %T') rc=$RC" >> $W/arms_start.txt
exit $RC
