#!/usr/bin/env bash
# (1523) 合流の腕 Z（m1519/identz.sh の写し・ident 段 2〔g7 が計器 InstrumentsPop・InstrumentsRecipeout を触る＝全ての表〕・PRUNE=0〔挙動の線の無い合流＝生を keep_1523/base_ins へ移す〕・木は合わせた木の使い捨て wt_m1523z〔detached〕）
#   宣言：--tests-delta -5（gr 0・g7 −5・zg 0）・--saveleak・--ng。--grown-ok・--added-tables・--cost-allow・--removed-cols は無し。
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/m1523_work/identz.mark bash scripts/instruments/m1523/identz.sh   （run_in_background で起こす）
unset POB_INSTRUMENTS_TABLES
W=D:/PoB_work/m1523_work
export TEMP=D:/PoB_work/m1523z_tmp TMP=D:/PoB_work/m1523z_tmp
mkdir -p $TEMP
cd D:/PoB_work/wt_m1523z || exit 2
FREE=$(python -c "import shutil;print(round(shutil.disk_usage('D:/').free/1e9,2))")
echo "identZ start $(date '+%F %T') tree=$(git rev-parse --short=9 HEAD) Dfree=${FREE}GB armsfree=$(bash scripts/instruments/tools/arms.sh free)" >> $W/arms_start.txt
echo "m1523z $(date '+%F %T')" > D:/PoB_work/heavy_m1523z.run
PRUNE=0 bash scripts/instruments/ident/ident.sh run m1523z --tree D:/PoB_work/wt_m1523z --work D:/PoB_work/ident_m1523z --saveleak --ng --save 20261202 --stage2 --tests-delta ${TD:--5}
RC=$?
rm -f D:/PoB_work/heavy_m1523z.run
echo "identZ end $(date '+%F %T') rc=$RC" >> $W/arms_start.txt
exit $RC
