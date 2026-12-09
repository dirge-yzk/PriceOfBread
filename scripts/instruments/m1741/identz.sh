#!/usr/bin/env bash
# (1741) 合流の腕 Z（m1738/identz.sh の写し・段 1＝ab は計器の列を足さず消さない〔起動の指示〕・--stage2 は渡さない・PRUNE は既定 1）。木は予言＋ab の merge（D:/PoB_work/wt_m1741z・detached・tp を入れる前）。挙動の線 tp は M と S11 で読む。
#   宣言：--tests-delta 1（ab の world.json の廃止した鍵の見張り 1 本＝ab のフルスイート 3799−3798）・--saveleak --ng。--added-tables・--grown-ok・--cost-allow なし（ab の事前登録 [4]〈追加の宣言なし〉）。tp は腕 Z に載らない（腕 Z に渡す宣言なし）。
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/m1741_work/identz.mark bash scripts/instruments/m1741/identz.sh   （run_in_background で起こす）
unset POB_INSTRUMENTS_TABLES
W=D:/PoB_work/m1741_work
export TEMP=D:/PoB_work/m1741z_tmp TMP=D:/PoB_work/m1741z_tmp
mkdir -p $TEMP
cd D:/PoB_work/wt_m1741z || exit 2
FREE=$(python -c "import shutil;print(round(shutil.disk_usage('D:/').free/1e9,2))")
echo "identZ start $(date '+%F %T') tree=$(git rev-parse --short=9 HEAD) Dfree=${FREE}GB armsfree=$(bash scripts/instruments/tools/arms.sh free)" >> $W/arms_start.txt
echo "m1741z $(date '+%F %T')" > D:/PoB_work/heavy_m1741z.run
bash scripts/instruments/ident/ident.sh run m1741z --tree D:/PoB_work/wt_m1741z --work D:/PoB_work/ident_m1741z --saveleak --ng --save 20261209 --tests-delta ${TD:-1}
RC=$?
rm -f D:/PoB_work/heavy_m1741z.run
echo "identZ end $(date '+%F %T') rc=$RC" >> $W/arms_start.txt
exit $RC
