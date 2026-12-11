#!/usr/bin/env bash
# (1796) 合流の腕 Z（m1792/identz.sh の写し・段 2 を --stage2 で強いる〔ps は計器の表 pcost_s に触れる〕・PRUNE は既定 1・作業は D:〔E: は床に届かない〕）。木は予言＋ps＋rx の merge（D:/PoB_work/wt_m1796z・detached・sq を入れる前）。挙動の線 sq は M と S11 で読む。
#   宣言：--grown-ok pcost_s（ps の右端の 2 列）・--known-extra pcost_s の 4 列（ps の宣言 --rewritten-tables pcost_s は台本が無く通らない＝反証役 v の中のとおり読み替えた・予言のコミットに結果の前に書いた）・--tests-delta 6（ps +5・rx +1）・--saveleak --ng。
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/m1796_work/identz.mark bash scripts/instruments/m1796/identz.sh   （run_in_background で起こす）
unset POB_INSTRUMENTS_TABLES
W=D:/PoB_work/m1796_work
export TEMP=D:/PoB_work/m1796z_tmp TMP=D:/PoB_work/m1796z_tmp
mkdir -p $TEMP
cd D:/PoB_work/wt_m1796z || exit 2
FREE=$(python -c "import shutil;print(round(shutil.disk_usage('D:/').free/1e9,2))")
echo "identZ start $(date '+%F %T') tree=$(git rev-parse --short=9 HEAD) Dfree=${FREE}GB armsfree=$(bash scripts/instruments/tools/arms.sh free)" >> $W/arms_start.txt
echo "m1796z $(date '+%F %T')" > D:/PoB_work/heavy_m1796z.run
bash scripts/instruments/ident/ident.sh run m1796z --tree D:/PoB_work/wt_m1796z --work D:/PoB_work/ident_m1796z --saveleak --ng --save 20261212 --stage2 --grown-ok pcost_s --known-extra pcost_s:capSeatSum,pcost_s:uSeatP50,pcost_s:uSeatP90,pcost_s:fillSideP50 --tests-delta ${TD:-6}
RC=$?
rm -f D:/PoB_work/heavy_m1796z.run
echo "identZ end $(date '+%F %T') rc=$RC" >> $W/arms_start.txt
exit $RC
