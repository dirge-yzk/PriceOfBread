#!/usr/bin/env bash
# (1523) 合流の腕 Z の 2 回目（gr を外した木・作業と生は E:・m1519/identz.sh の写し・ident 段 2〔g7 が計器 InstrumentsPop・InstrumentsRecipeout を触る＝全ての表〕・PRUNE=0〔挙動の線の無い合流＝生を keep_1523/base_ins へ移す〕・木は合わせた木の使い捨て wt_m1523z〔detached〕）
#   宣言：--tests-delta -5（g7 −5・zg 0・gr は外した）・--saveleak・--ng。--grown-ok・--added-tables・--cost-allow・--removed-cols は無し。
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/m1523_work/identz2.mark bash scripts/instruments/m1523/identz2.sh   （run_in_background で起こす）
unset POB_INSTRUMENTS_TABLES
W=D:/PoB_work/m1523_work
export TEMP=E:/PoB_work/m1523z2_tmp TMP=E:/PoB_work/m1523z2_tmp
mkdir -p $TEMP
cd D:/PoB_work/wt_m1523z || exit 2
FREE=$(python -c "import shutil;print(round(shutil.disk_usage('E:/').free/1e9,2))")
echo "identZ2 start $(date '+%F %T') tree=$(git rev-parse --short=9 HEAD) Efree=${FREE}GB armsfree=$(bash scripts/instruments/tools/arms.sh free)" >> $W/arms_start.txt
echo "m1523z2 $(date '+%F %T')" > D:/PoB_work/heavy_m1523z2.run
PRUNE=0 bash scripts/instruments/ident/ident.sh run m1523z2 --tree D:/PoB_work/wt_m1523z --work E:/PoB_work/ident_m1523z2 --saveleak --ng --save 20261202 --stage2 --tests-delta ${TD:--5}
RC=$?
rm -f D:/PoB_work/heavy_m1523z2.run
echo "identZ2 end $(date '+%F %T') rc=$RC" >> $W/arms_start.txt
exit $RC
