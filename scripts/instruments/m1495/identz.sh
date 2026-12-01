#!/usr/bin/env bash
# (1495) 合流の腕 Z（m1495/identz.sh の写し・ident 段 2〔rb2 が計器 dcont の列を消す＝全ての表〕・PRUNE=0〔生を keep_1495/base_ins へ移す〕・木は予言・rb2・pn を合わせた使い捨ての木 wt_m1495z・作業は D:）。
#   宣言：--removed-cols dcont:factionsMutatedCount（rb2）・--saveleak・--tests-delta 1（rb2 2＋pn −1）。pn の Transport.cs・rb2 の Diplomacy.cs ほかの行のずれは ident_check.py の行の写しで違い 0（前例 m843・(1489)）。
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/m1495_work/identz.mark bash scripts/instruments/m1495/identz.sh   （run_in_background で起こす）
unset POB_INSTRUMENTS_TABLES
W=D:/PoB_work/m1495_work
export TEMP=D:/PoB_work/m1495z_tmp TMP=D:/PoB_work/m1495z_tmp
mkdir -p $TEMP
cd D:/PoB_work/wt_m1495z || exit 2
FREE=$(python -c "import shutil;print(round(shutil.disk_usage('D:/').free/1e9,2))")
echo "identZ start $(date '+%F %T') tree=$(git rev-parse --short=9 HEAD) Dfree=${FREE}GB armsfree=$(bash scripts/instruments/tools/arms.sh free)" >> $W/arms_start.txt
echo "m1495z $(date '+%F %T')" > D:/PoB_work/heavy_m1495z.run
PRUNE=0 bash scripts/instruments/ident/ident.sh run m1495z --tree D:/PoB_work/wt_m1495z --work D:/PoB_work/ident_m1495z --saveleak --ng --save 20261201 --stage2 --tests-delta ${TD:-1} --removed-cols dcont:factionsMutatedCount
RC=$?
rm -f D:/PoB_work/heavy_m1495z.run
echo "identZ end $(date '+%F %T') rc=$RC" >> $W/arms_start.txt
exit $RC
