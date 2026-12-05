#!/usr/bin/env bash
# (1476) 合流の腕 Z（m1470/identz.sh の写し・ident 段 2〔fin が計器に触る＝全ての表〕・木は ml・fin・zs・pr を合わせて RailPairedBuy を 0 へ戻した使い捨ての木 wt_m1476z〔qc は入れない＝旗の器が無いデータの線〕・作業は D:）。
#   宣言：--added-tables invfin,invfinr（fin）・--grown-ok trrail（pr）・--tests-delta 16（ml 1・fin 7・pr 8・zs 0）。
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/m1476_work/identz.mark bash scripts/instruments/m1476/identz.sh   （run_in_background で起こす）
unset POB_INSTRUMENTS_TABLES
W=D:/PoB_work/m1476_work
export TEMP=D:/PoB_work/m1476z_tmp TMP=D:/PoB_work/m1476z_tmp
mkdir -p $TEMP
cd D:/PoB_work/wt_m1476z || exit 2
FREE=$(python -c "import shutil;print(round(shutil.disk_usage('D:/').free/1e9,2))")
echo "identZ start $(date '+%F %T') tree=$(git rev-parse --short=9 HEAD) Dfree=${FREE}GB armsfree=$(bash scripts/instruments/tools/arms.sh free)" >> $W/arms_start.txt
echo "m1476z $(date '+%F %T')" > D:/PoB_work/heavy_m1476z.run
bash scripts/instruments/ident/ident.sh run m1476z --tree D:/PoB_work/wt_m1476z --work D:/PoB_work/ident_m1476z --saveleak --ng --save 20261130 --stage2 --tests-delta ${TD:-16} --added-tables invfin,invfinr --grown-ok trrail
RC=$?
rm -f D:/PoB_work/heavy_m1476z.run
echo "identZ end $(date '+%F %T') rc=$RC" >> $W/arms_start.txt
exit $RC
