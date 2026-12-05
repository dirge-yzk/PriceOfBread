#!/usr/bin/env bash
# (1519) 合流の腕 Z（m1509/identz.sh の写し・ident 段 2〔g6 が計器 InstrumentsCpwd・InstrumentsLandsale・InstrumentsHabitlg を触る＝全ての表〕・PRUNE=0〔挙動の線の無い合流＝生を keep_1519/base_ins へ移す〕・木は合わせた木の使い捨て wt_m1519z〔detached〕）
#   宣言：--tests-delta -13（g6 −13・zk 0）・--saveleak・--ng。--grown-ok・--added-tables・--cost-allow・--removed-cols は無し。
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/m1519_work/identz.mark bash scripts/instruments/m1519/identz.sh   （run_in_background で起こす）
unset POB_INSTRUMENTS_TABLES
W=D:/PoB_work/m1519_work
export TEMP=D:/PoB_work/m1519z_tmp TMP=D:/PoB_work/m1519z_tmp
mkdir -p $TEMP
cd D:/PoB_work/wt_m1519z || exit 2
FREE=$(python -c "import shutil;print(round(shutil.disk_usage('D:/').free/1e9,2))")
echo "identZ start $(date '+%F %T') tree=$(git rev-parse --short=9 HEAD) Dfree=${FREE}GB armsfree=$(bash scripts/instruments/tools/arms.sh free)" >> $W/arms_start.txt
echo "m1519z $(date '+%F %T')" > D:/PoB_work/heavy_m1519z.run
PRUNE=0 bash scripts/instruments/ident/ident.sh run m1519z --tree D:/PoB_work/wt_m1519z --work D:/PoB_work/ident_m1519z --saveleak --ng --save 20261202 --stage2 --tests-delta ${TD:--13}
RC=$?
rm -f D:/PoB_work/heavy_m1519z.run
echo "identZ end $(date '+%F %T') rc=$RC" >> $W/arms_start.txt
exit $RC
