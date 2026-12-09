#!/usr/bin/env bash
# (1738) 合流の腕 Z（m1735/identz.sh の写し・段 2 を --stage2 で強いる〔ci は計器の表 capvan_s を足す＝計器の台帳に触る・合流の腕の順 ①〕・PRUNE は既定 1）。木は予言＋ci の merge（D:/PoB_work/wt_m1738z・detached・tl を入れる前）。挙動の線 tl は M と S11 で読む。
#   宣言：--added-tables capvan_s（ci の事前登録 [4] の字のまま）・--tests-delta 7（ci の新しい試験 6 本＋InstrumentHookClosureTests の行 1 本）・--saveleak --ng。--grown-ok・--cost-allow なし。tl は腕 Z に載らない（腕 Z に渡す宣言なし）。
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/m1738_work/identz.mark bash scripts/instruments/m1738/identz.sh   （run_in_background で起こす）
unset POB_INSTRUMENTS_TABLES
W=D:/PoB_work/m1738_work
export TEMP=D:/PoB_work/m1738z_tmp TMP=D:/PoB_work/m1738z_tmp
mkdir -p $TEMP
cd D:/PoB_work/wt_m1738z || exit 2
FREE=$(python -c "import shutil;print(round(shutil.disk_usage('D:/').free/1e9,2))")
echo "identZ start $(date '+%F %T') tree=$(git rev-parse --short=9 HEAD) Dfree=${FREE}GB armsfree=$(bash scripts/instruments/tools/arms.sh free)" >> $W/arms_start.txt
echo "m1738z $(date '+%F %T')" > D:/PoB_work/heavy_m1738z.run
bash scripts/instruments/ident/ident.sh run m1738z --tree D:/PoB_work/wt_m1738z --work D:/PoB_work/ident_m1738z --saveleak --ng --save 20261209 --stage2 --added-tables capvan_s --tests-delta ${TD:-7}
RC=$?
rm -f D:/PoB_work/heavy_m1738z.run
echo "identZ end $(date '+%F %T') rc=$RC" >> $W/arms_start.txt
exit $RC
