#!/usr/bin/env bash
# (1788) 合流の腕 Z（m1738/identz.sh の写し・段 2 を --stage2 で強いる〔pc と sk は計器の表 pcost_s・capvan_s に触れる〕・PRUNE は既定 1）。木は予言＋pc＋sk の merge（D:/PoB_work/wt_m1788z・detached・sb を入れる前）。挙動の線 sb は M と S11 で読む。
#   宣言：--grown-ok pcost_s,capvan_s（pc の 9 列・sk の 8 列を右端に足す）・--removed-cols capvan_s の 6 列（sk が消す・名で比べる (786) の口）・--tests-delta 13（pc 7＋sk 6）・--saveleak --ng。
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/m1788_work/identz.mark bash scripts/instruments/m1788/identz.sh   （run_in_background で起こす）
unset POB_INSTRUMENTS_TABLES
W=D:/PoB_work/m1788_work
export TEMP=E:/PoB_work/m1788z_tmp TMP=E:/PoB_work/m1788z_tmp
mkdir -p $TEMP
cd D:/PoB_work/wt_m1788z || exit 2
FREE=$(python -c "import shutil;print(round(shutil.disk_usage('E:/').free/1e9,2))")
echo "identZ start $(date '+%F %T') tree=$(git rev-parse --short=9 HEAD) Efree=${FREE}GB armsfree=$(bash scripts/instruments/tools/arms.sh free)" >> $W/arms_start.txt
echo "m1788z $(date '+%F %T')" > E:/PoB_work/heavy_m1788z.run
RC_=sSum,capvan_s:sSqSum,capvan_s:sSmSum,capvan_s:sSmSqSum,capvan_s:sSwing,capvan_s:sSwingSm
bash scripts/instruments/ident/ident.sh run m1788z --tree D:/PoB_work/wt_m1788z --work E:/PoB_work/ident_m1788z --saveleak --ng --save 20261211 --stage2 --grown-ok pcost_s,capvan_s --removed-cols capvan_s:$RC_ --tests-delta ${TD:-13}
RC=$?
rm -f E:/PoB_work/heavy_m1788z.run
echo "identZ end $(date '+%F %T') rc=$RC" >> $W/arms_start.txt
exit $RC
