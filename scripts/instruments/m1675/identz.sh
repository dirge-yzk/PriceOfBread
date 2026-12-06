#!/usr/bin/env bash
# (1675) 合流の腕 Z（m1675/identz.sh の写し・ident 段 2〔全ての表・PRUNE=0・POB_PARCLOSE=1・POB_PARDIP=1・POB_PARDISC=1〕・木は予言・tp・fb を合わせ pl を入れない使い捨ての木 wt_m1675z・作業は D:）。
#   宣言：--tests-delta 6（tp +10・fb −4）・--saveleak --ng --stage2。tp・fb の事前登録は他の宣言なし（--grown-ok・--added-tables・--cost-allow なし）。pl（+6・旗なし）は腕 Z の外。
#   [CallerLineNumber] の鍵：tp は Simulation.cs の同じ行の中・Military.cs の末尾＝ずれ 0。fb は鍵を持つ口の呼びのある Diplomacy.cs・MultiNationSim.cs の行数を変えない＝ずれ 0（両線の事前登録）。
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/m1675_work/identz.mark bash scripts/instruments/m1675/identz.sh   （run_in_background で起こす）
unset POB_INSTRUMENTS_TABLES
export PRUNE=0 POB_PARCLOSE=1 POB_PARDIP=1 POB_PARDISC=1
W=D:/PoB_work/m1675_work
export TEMP=D:/PoB_work/m1675z_tmp TMP=D:/PoB_work/m1675z_tmp
mkdir -p $TEMP
cd D:/PoB_work/wt_m1675z || exit 2
FREE=$(python -c "import shutil;print(round(shutil.disk_usage('D:/').free/1e9,2))")
echo "identZ start $(date '+%F %T') tree=$(git rev-parse --short=9 HEAD) Dfree=${FREE}GB armsfree=$(bash scripts/instruments/tools/arms.sh free) PARDIP=$POB_PARDIP PARCLOSE=$POB_PARCLOSE PARDISC=$POB_PARDISC" >> $W/arms_start.txt
echo "m1675z $(date '+%F %T')" > D:/PoB_work/heavy_m1675z.run
bash scripts/instruments/ident/ident.sh run m1675z --tree D:/PoB_work/wt_m1675z --work D:/PoB_work/ident_m1675z --saveleak --ng --save 20261207 --stage2 --tests-delta ${TD:-6}
RC=$?
rm -f D:/PoB_work/heavy_m1675z.run
echo "identZ end $(date '+%F %T') rc=$RC" >> $W/arms_start.txt
exit $RC
