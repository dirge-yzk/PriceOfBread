#!/usr/bin/env bash
# (1721) 合流の腕 Z（m1711/identz.sh の写し・段は stage.py が決める〔dk は計器と表示の台帳に触れない＝段 1 の見込み〕・--stage2 と PRUNE=0 は付けない）。木は予言＋zw＋dk の merge 68a4b2661（D:/PoB_work/wt_m1721z・detached）。挙動の線は無い（fb は保留）。
#   宣言：--tests-delta 0（dk 0・zw 0）・--saveleak --ng。--cost-allow・--grown-ok・--added-tables なし（dk の事前登録 m1719 [4]・zw は道具の線）。
#   [CallerLineNumber] の鍵：Diplomacy.cs は行数を保つ・SeaGraph.cs は :7 以降が 1 行上がるが口を呼ばない＝ずれ 0 の見込み。
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/m1721_work/identz.mark bash scripts/instruments/m1721/identz.sh   （run_in_background で起こす）
unset POB_INSTRUMENTS_TABLES
W=D:/PoB_work/m1721_work
export TEMP=D:/PoB_work/m1721z_tmp TMP=D:/PoB_work/m1721z_tmp
mkdir -p $TEMP
cd D:/PoB_work/wt_m1721z || exit 2
FREE=$(python -c "import shutil;print(round(shutil.disk_usage('D:/').free/1e9,2))")
echo "identZ start $(date '+%F %T') tree=$(git rev-parse --short=9 HEAD) Dfree=${FREE}GB armsfree=$(bash scripts/instruments/tools/arms.sh free)" >> $W/arms_start.txt
echo "m1721z $(date '+%F %T')" > D:/PoB_work/heavy_m1721z.run
bash scripts/instruments/ident/ident.sh run m1721z --tree D:/PoB_work/wt_m1721z --work D:/PoB_work/ident_m1721z --saveleak --ng --save 20261208 --tests-delta ${TD:-0}
RC=$?
rm -f D:/PoB_work/heavy_m1721z.run
echo "identZ end $(date '+%F %T') rc=$RC" >> $W/arms_start.txt
exit $RC
