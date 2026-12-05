#!/usr/bin/env bash
# (1491) 合流の腕 Z（m1491/identz.sh の写し・ident 段 2〔pc0 が計器の表 5 本を足す＝全ての表〕・PRUNE=0〔生を keep_1491/base_ins へ移す〕・木は予言・pc0・tr・sx を合わせた使い捨ての木 wt_m1491z〔7b24bf26f〕・作業は D:）。
#   宣言：--added-tables pcost,pstaple,ppower,pband,pclear（pc0）・--saveleak・--tests-delta 22（pc0 23＋tr 1＋sx −2）。tr の Transport.cs の行のずれは ident_check.py の行の写しで違い 0（前例 m843）。
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/m1491_work/identz.mark bash scripts/instruments/m1491/identz.sh   （run_in_background で起こす）
unset POB_INSTRUMENTS_TABLES
W=D:/PoB_work/m1491_work
export TEMP=D:/PoB_work/m1491z_tmp TMP=D:/PoB_work/m1491z_tmp
mkdir -p $TEMP
cd D:/PoB_work/wt_m1491z || exit 2
FREE=$(python -c "import shutil;print(round(shutil.disk_usage('D:/').free/1e9,2))")
echo "identZ start $(date '+%F %T') tree=$(git rev-parse --short=9 HEAD) Dfree=${FREE}GB armsfree=$(bash scripts/instruments/tools/arms.sh free)" >> $W/arms_start.txt
echo "m1491z $(date '+%F %T')" > D:/PoB_work/heavy_m1491z.run
PRUNE=0 bash scripts/instruments/ident/ident.sh run m1491z --tree D:/PoB_work/wt_m1491z --work D:/PoB_work/ident_m1491z --saveleak --ng --save 20261201 --stage2 --tests-delta ${TD:-22} --added-tables pcost,pstaple,ppower,pband,pclear
RC=$?
rm -f D:/PoB_work/heavy_m1491z.run
echo "identZ end $(date '+%F %T') rc=$RC" >> $W/arms_start.txt
exit $RC
