#!/usr/bin/env bash
# (1482) 合流の腕 Z（m1476/identz.sh の写し・ident 段 2〔tw・lw が計器に触る＝全ての表〕・木は tw・lw・zh・sx を合わせて ForcedExitToEmptyRecruitPop を 0 へ戻した使い捨ての木 wt_m1482z・作業は D:）。
#   宣言：--rewritten-tables trrail_s@scripts/instruments/c160tw/trrail_check.py（tw）・--grown-ok trnation_s（tw）・--tests-delta 15（tw 5・lw 3・sx 7・zh 0）。
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/m1482_work/identz.mark bash scripts/instruments/m1482/identz.sh   （run_in_background で起こす）
unset POB_INSTRUMENTS_TABLES
W=D:/PoB_work/m1482_work
export TEMP=D:/PoB_work/m1482z_tmp TMP=D:/PoB_work/m1482z_tmp
mkdir -p $TEMP
cd D:/PoB_work/wt_m1482z || exit 2
FREE=$(python -c "import shutil;print(round(shutil.disk_usage('D:/').free/1e9,2))")
echo "identZ start $(date '+%F %T') tree=$(git rev-parse --short=9 HEAD) Dfree=${FREE}GB armsfree=$(bash scripts/instruments/tools/arms.sh free)" >> $W/arms_start.txt
echo "m1482z $(date '+%F %T')" > D:/PoB_work/heavy_m1482z.run
bash scripts/instruments/ident/ident.sh run m1482z --tree D:/PoB_work/wt_m1482z --work D:/PoB_work/ident_m1482z --saveleak --ng --save 20261201 --stage2 --tests-delta ${TD:-15} --rewritten-tables trrail_s@scripts/instruments/c160tw/trrail_check.py --grown-ok trnation_s
RC=$?
rm -f D:/PoB_work/heavy_m1482z.run
echo "identZ end $(date '+%F %T') rc=$RC" >> $W/arms_start.txt
exit $RC
