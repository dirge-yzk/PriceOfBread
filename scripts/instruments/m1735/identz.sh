#!/usr/bin/env bash
# (1735) 合流の腕 Z（m1724/identz.sh の写し・段は stage.py が決める〔rp・g4・zg は SimCore 0 行＝段 1 の見込み〕・--stage2 と PRUNE=0 は付けない）。木は予言＋rp＋g4＋zg の merge（D:/PoB_work/wt_m1735z・detached・so を入れる前）。挙動の線 so は M と S11 で読む。
#   宣言：--tests-delta 10（rp +10・g4 0・zg 0）・--saveleak --ng。--cost-allow・--grown-ok・--added-tables なし（so の宣言 --grown-ok f2_s --tests-delta 7 は so を入れた木の物＝この腕は so の前の木なので渡さない）。
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/m1735_work/identz.mark bash scripts/instruments/m1735/identz.sh   （run_in_background で起こす）
unset POB_INSTRUMENTS_TABLES
W=D:/PoB_work/m1735_work
export TEMP=D:/PoB_work/m1735z_tmp TMP=D:/PoB_work/m1735z_tmp
mkdir -p $TEMP
cd D:/PoB_work/wt_m1735z || exit 2
FREE=$(python -c "import shutil;print(round(shutil.disk_usage('D:/').free/1e9,2))")
echo "identZ start $(date '+%F %T') tree=$(git rev-parse --short=9 HEAD) Dfree=${FREE}GB armsfree=$(bash scripts/instruments/tools/arms.sh free)" >> $W/arms_start.txt
echo "m1735z $(date '+%F %T')" > D:/PoB_work/heavy_m1735z.run
bash scripts/instruments/ident/ident.sh run m1735z --tree D:/PoB_work/wt_m1735z --work D:/PoB_work/ident_m1735z --saveleak --ng --save 20261209 --tests-delta ${TD:-10}
RC=$?
rm -f D:/PoB_work/heavy_m1735z.run
echo "identZ end $(date '+%F %T') rc=$RC" >> $W/arms_start.txt
exit $RC
