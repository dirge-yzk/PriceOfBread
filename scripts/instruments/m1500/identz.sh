#!/usr/bin/env bash
# (1500) 合流の腕 Z（m1495/identz.sh の写し・ident 段 2〔cf が表 clsflow_s を足し dm が dcont の列を消す＝全ての表〕・PRUNE=0〔生を keep_1500/base_ins へ移す〕・木は予言と 4 線を合わせた使い捨ての木 wt_m1500z・作業は D:）。
#   宣言：--added-tables clsflow_s（cf）・--removed-cols dcont:facCohMutCount（dm）・--saveleak・--tests-delta 8（cf 7＋sg 1）。Meritocracy.cs・MultiNationSim.cs・World.cs・Catalog.cs の行のずれは ident_check.py の行の写しで違い 0 の見込み。
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/m1500_work/identz.mark bash scripts/instruments/m1500/identz.sh   （run_in_background で起こす）
unset POB_INSTRUMENTS_TABLES
W=D:/PoB_work/m1500_work
export TEMP=D:/PoB_work/m1500z_tmp TMP=D:/PoB_work/m1500z_tmp
mkdir -p $TEMP
cd D:/PoB_work/wt_m1500z || exit 2
FREE=$(python -c "import shutil;print(round(shutil.disk_usage('D:/').free/1e9,2))")
echo "identZ start $(date '+%F %T') tree=$(git rev-parse --short=9 HEAD) Dfree=${FREE}GB armsfree=$(bash scripts/instruments/tools/arms.sh free)" >> $W/arms_start.txt
echo "m1500z $(date '+%F %T')" > D:/PoB_work/heavy_m1500z.run
PRUNE=0 bash scripts/instruments/ident/ident.sh run m1500z --tree D:/PoB_work/wt_m1500z --work D:/PoB_work/ident_m1500z --saveleak --ng --save 20261201 --stage2 --tests-delta ${TD:-8} --added-tables clsflow_s --removed-cols dcont:facCohMutCount
RC=$?
rm -f D:/PoB_work/heavy_m1500z.run
echo "identZ end $(date '+%F %T') rc=$RC" >> $W/arms_start.txt
exit $RC
