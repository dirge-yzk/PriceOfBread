#!/usr/bin/env bash
# (1487) 合流の腕 Z（m1482/identz.sh の写し・ident 段 2〔tb が計器 portch_s に触る＝全ての表〕・木は予言・ob・tb を合わせ cp を入れない使い捨ての木 wt_m1487z〔de3414064〕・作業は D:）。
#   宣言：--cost-allow 輸送：・--rewritten-tables portch_s@scripts/instruments/c161tb/portch_check.py（tb）・--tests-delta -4（ob −5・tb 1）・--saveleak（既定どおり）。pc0 はフルスイートの走査の番人 2 本が赤で外した＝宣言に入れない。
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/m1487_work/identz.mark bash scripts/instruments/m1487/identz.sh   （run_in_background で起こす）
unset POB_INSTRUMENTS_TABLES
W=D:/PoB_work/m1487_work
export TEMP=D:/PoB_work/m1487z_tmp TMP=D:/PoB_work/m1487z_tmp
mkdir -p $TEMP
cd D:/PoB_work/wt_m1487z || exit 2
FREE=$(python -c "import shutil;print(round(shutil.disk_usage('D:/').free/1e9,2))")
echo "identZ start $(date '+%F %T') tree=$(git rev-parse --short=9 HEAD) Dfree=${FREE}GB armsfree=$(bash scripts/instruments/tools/arms.sh free)" >> $W/arms_start.txt
echo "m1487z $(date '+%F %T')" > D:/PoB_work/heavy_m1487z.run
bash scripts/instruments/ident/ident.sh run m1487z --tree D:/PoB_work/wt_m1487z --work D:/PoB_work/ident_m1487z --saveleak --ng --save 20261201 --stage2 --tests-delta ${TD:--4} --cost-allow 輸送： --rewritten-tables portch_s@scripts/instruments/c161tb/portch_check.py
RC=$?
rm -f D:/PoB_work/heavy_m1487z.run
echo "identZ end $(date '+%F %T') rc=$RC" >> $W/arms_start.txt
exit $RC
