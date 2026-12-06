#!/usr/bin/env bash
# (1671) 合流の腕 Z（m1666/identz.sh の写し・ident 段 2〔全ての表・PRUNE=0・POB_PARCLOSE=1・POB_PARDIP=1・POB_PARDISC=1〕・木は予言・sr・dt を合わせ ce・rp を入れない使い捨ての木 wt_m1671z・作業は D:）。
#   宣言：--tests-delta 1（sr 0・dt +1）・--saveleak --ng --stage2。sr・dt の事前登録は他の宣言なし（--grown-ok・--added-tables・--cost-allow なし）。ce（+14）と rp（−2・cearn_s の 2 列を消す）は腕 Z の外。
#   [CallerLineNumber] の鍵：sr が Politics.cs の革命の没収の World.Transfer を 1194→1180 へ動かす（反証役 sr の v の中）＝ident_check.py の経路の行の写し（_cearn_map・コードの字の鍵）が同じ字の行を写す。
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/m1671_work/identz.mark bash scripts/instruments/m1671/identz.sh   （run_in_background で起こす）
unset POB_INSTRUMENTS_TABLES
export PRUNE=0 POB_PARCLOSE=1 POB_PARDIP=1 POB_PARDISC=1
W=D:/PoB_work/m1671_work
export TEMP=D:/PoB_work/m1671z_tmp TMP=D:/PoB_work/m1671z_tmp
mkdir -p $TEMP
cd D:/PoB_work/wt_m1671z || exit 2
FREE=$(python -c "import shutil;print(round(shutil.disk_usage('D:/').free/1e9,2))")
echo "identZ start $(date '+%F %T') tree=$(git rev-parse --short=9 HEAD) Dfree=${FREE}GB armsfree=$(bash scripts/instruments/tools/arms.sh free) PARDIP=$POB_PARDIP PARCLOSE=$POB_PARCLOSE PARDISC=$POB_PARDISC" >> $W/arms_start.txt
echo "m1671z $(date '+%F %T')" > D:/PoB_work/heavy_m1671z.run
bash scripts/instruments/ident/ident.sh run m1671z --tree D:/PoB_work/wt_m1671z --work D:/PoB_work/ident_m1671z --saveleak --ng --save 20261206 --stage2 --tests-delta ${TD:-1}
RC=$?
rm -f D:/PoB_work/heavy_m1671z.run
echo "identZ end $(date '+%F %T') rc=$RC" >> $W/arms_start.txt
exit $RC
