#!/usr/bin/env bash
# (1724) 合流の腕 Z（m1721/identz.sh の写し・段は stage.py が決める〔g4 は試験だけ＝段 1 の見込み〕・--stage2 と PRUNE=0 は付けない）。木は予言＋g4 の merge（D:/PoB_work/wt_m1724z・detached・fb を入れる前）。挙動の線 fb は M と S11 で読むい（fb は保留）。
#   宣言：--tests-delta 0（g4 0）・--saveleak --ng。--cost-allow・--grown-ok・--added-tables なし（g4 の事前登録 m1722 [4]＝試験だけ・fb の宣言 --grown-ok f2_s --tests-delta 13 は fb を入れた木の旗 0 の物＝この腕は fb の前の木なので渡さない）。
#   [CallerLineNumber] の鍵：g4 は SimCore 0 行＝ずれ 0 の見込み。
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/m1724_work/identz.mark bash scripts/instruments/m1724/identz.sh   （run_in_background で起こす）
unset POB_INSTRUMENTS_TABLES
W=D:/PoB_work/m1724_work
export TEMP=D:/PoB_work/m1724z_tmp TMP=D:/PoB_work/m1724z_tmp
mkdir -p $TEMP
cd D:/PoB_work/wt_m1724z || exit 2
FREE=$(python -c "import shutil;print(round(shutil.disk_usage('D:/').free/1e9,2))")
echo "identZ start $(date '+%F %T') tree=$(git rev-parse --short=9 HEAD) Dfree=${FREE}GB armsfree=$(bash scripts/instruments/tools/arms.sh free)" >> $W/arms_start.txt
echo "m1724z $(date '+%F %T')" > D:/PoB_work/heavy_m1724z.run
bash scripts/instruments/ident/ident.sh run m1724z --tree D:/PoB_work/wt_m1724z --work D:/PoB_work/ident_m1724z --saveleak --ng --save 20261209 --tests-delta ${TD:-0}
RC=$?
rm -f D:/PoB_work/heavy_m1724z.run
echo "identZ end $(date '+%F %T') rc=$RC" >> $W/arms_start.txt
exit $RC
