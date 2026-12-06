#!/usr/bin/env bash
# (1666) 合流の腕 Z（m1661/identz.sh の写し・ident 段 2〔全ての表・PRUNE=0・POB_PARCLOSE=1・POB_PARDIP=1・POB_PARDISC=1〕・木は予言・tq・mx を合わせ rm・cp を入れない使い捨ての木 wt_m1666z・作業は D:）。
#   宣言：--tests-delta 5（tq +7・mx −2）・--saveleak --ng --stage2。tq・mx の事前登録は他の宣言なし（--grown-ok・--added-tables・--cost-allow なし）。rm（+5・merch_s の 14 列）と cp（+2）は腕 Z の外。
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/c198m_work/identz.mark bash scripts/instruments/m1666/identz.sh   （run_in_background で起こす）
unset POB_INSTRUMENTS_TABLES
export PRUNE=0 POB_PARCLOSE=1 POB_PARDIP=1 POB_PARDISC=1
W=D:/PoB_work/c198m_work
export TEMP=D:/PoB_work/m1666z_tmp TMP=D:/PoB_work/m1666z_tmp
mkdir -p $TEMP
cd D:/PoB_work/wt_m1666z || exit 2
FREE=$(python -c "import shutil;print(round(shutil.disk_usage('D:/').free/1e9,2))")
echo "identZ start $(date '+%F %T') tree=$(git rev-parse --short=9 HEAD) Dfree=${FREE}GB armsfree=$(bash scripts/instruments/tools/arms.sh free) PARDIP=$POB_PARDIP PARCLOSE=$POB_PARCLOSE PARDISC=$POB_PARDISC" >> $W/arms_start.txt
echo "m1666z $(date '+%F %T')" > D:/PoB_work/heavy_m1666z.run
bash scripts/instruments/ident/ident.sh run m1666z --tree D:/PoB_work/wt_m1666z --work D:/PoB_work/ident_m1666z --saveleak --ng --save 20261206 --stage2 --tests-delta ${TD:-5}
RC=$?
rm -f D:/PoB_work/heavy_m1666z.run
echo "identZ end $(date '+%F %T') rc=$RC" >> $W/arms_start.txt
exit $RC
