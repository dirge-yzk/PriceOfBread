#!/usr/bin/env bash
# (1747) 合流の腕 Z（m1741/identz.sh の写し・段 1＝ov は計器の表と列を足さず消さない〔ov の事前登録 [4]〕・--stage2 は渡さない・PRUNE は既定 1）。木は予言＋ov の merge（D:/PoB_work/wt_m1747z・detached・sa を入れる前）。挙動の線 sa は M と S11 で読む。
#   宣言：--tests-delta -2（ov のフルスイート 3800−3802・事前登録の -3 は数え違いで線が追記した）・--saveleak --ng。--added-tables・--grown-ok・--cost-allow なし。sa は腕 Z に載らない。
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/m1747_work/identz.mark bash scripts/instruments/m1747/identz.sh   （run_in_background で起こす）
unset POB_INSTRUMENTS_TABLES
W=D:/PoB_work/m1747_work
export TEMP=D:/PoB_work/m1747z_tmp TMP=D:/PoB_work/m1747z_tmp
mkdir -p $TEMP
cd D:/PoB_work/wt_m1747z || exit 2
FREE=$(python -c "import shutil;print(round(shutil.disk_usage('D:/').free/1e9,2))")
echo "identZ start $(date '+%F %T') tree=$(git rev-parse --short=9 HEAD) Dfree=${FREE}GB armsfree=$(bash scripts/instruments/tools/arms.sh free)" >> $W/arms_start.txt
echo "m1747z $(date '+%F %T')" > D:/PoB_work/heavy_m1747z.run
bash scripts/instruments/ident/ident.sh run m1747z --tree D:/PoB_work/wt_m1747z --work D:/PoB_work/ident_m1747z --saveleak --ng --save 20261209 --tests-delta ${TD:--2}
RC=$?
rm -f D:/PoB_work/heavy_m1747z.run
echo "identZ end $(date '+%F %T') rc=$RC" >> $W/arms_start.txt
exit $RC
