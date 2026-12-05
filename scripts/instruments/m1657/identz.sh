#!/usr/bin/env bash
# (1657) 合流の腕 Z（m1653/identz.sh の写し・ident 段 2〔締めの並列の線 dp がある回＝全ての表・PRUNE=0・POB_PARCLOSE=1・POB_PARDIP=1〕・木は予言・tp・dp を合わせ dr を入れない使い捨ての木 wt_m1657z・作業は D:）。
#   宣言：--tests-delta 6（tp +2・dp +4）・--saveleak --ng --stage2。tp・dp の事前登録は他の宣言なし（--grown-ok・--added-tables・--cost-allow なし）。dr（+8・discstale_s）は腕 Z の外。
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/c196m_work/identz.mark bash scripts/instruments/m1657/identz.sh   （run_in_background で起こす）
unset POB_INSTRUMENTS_TABLES
export PRUNE=0 POB_PARCLOSE=1 POB_PARDIP=1
W=D:/PoB_work/c196m_work
export TEMP=D:/PoB_work/m1657z_tmp TMP=D:/PoB_work/m1657z_tmp
mkdir -p $TEMP
cd D:/PoB_work/wt_m1657z || exit 2
FREE=$(python -c "import shutil;print(round(shutil.disk_usage('D:/').free/1e9,2))")
echo "identZ start $(date '+%F %T') tree=$(git rev-parse --short=9 HEAD) Dfree=${FREE}GB armsfree=$(bash scripts/instruments/tools/arms.sh free) PARDIP=$POB_PARDIP PARCLOSE=$POB_PARCLOSE" >> $W/arms_start.txt
echo "m1657z $(date '+%F %T')" > D:/PoB_work/heavy_m1657z.run
bash scripts/instruments/ident/ident.sh run m1657z --tree D:/PoB_work/wt_m1657z --work D:/PoB_work/ident_m1657z --saveleak --ng --save 20261206 --stage2 --tests-delta ${TD:-6}
RC=$?
rm -f D:/PoB_work/heavy_m1657z.run
echo "identZ end $(date '+%F %T') rc=$RC" >> $W/arms_start.txt
exit $RC
