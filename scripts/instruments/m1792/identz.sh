#!/usr/bin/env bash
# (1792) 合流の腕 Z（m1788/identz.sh の写し・段 2 を --stage2 で強いる〔k9 は計器の表 popclose_s に触れる〕・PRUNE は既定 1）。木は予言＋p3＋k9 の merge（D:/PoB_work/wt_m1792z・detached・el を入れる前）。挙動の線 el は M と S11 で読む。
#   宣言：--grown-ok popclose_s（k9 の影の 5 列を右端に足す）・--tests-delta 5（p3 −1＋k9 +6）・--saveleak --ng。p3 は宣言なし。
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/m1792_work/identz.mark bash scripts/instruments/m1792/identz.sh   （run_in_background で起こす）
unset POB_INSTRUMENTS_TABLES
W=D:/PoB_work/m1792_work
export TEMP=E:/PoB_work/m1792z_tmp TMP=E:/PoB_work/m1792z_tmp
mkdir -p $TEMP
cd D:/PoB_work/wt_m1792z || exit 2
FREE=$(python -c "import shutil;print(round(shutil.disk_usage('E:/').free/1e9,2))")
echo "identZ start $(date '+%F %T') tree=$(git rev-parse --short=9 HEAD) Efree=${FREE}GB armsfree=$(bash scripts/instruments/tools/arms.sh free)" >> $W/arms_start.txt
echo "m1792z $(date '+%F %T')" > E:/PoB_work/heavy_m1792z.run
bash scripts/instruments/ident/ident.sh run m1792z --tree D:/PoB_work/wt_m1792z --work E:/PoB_work/ident_m1792z --saveleak --ng --save 20261211 --stage2 --grown-ok popclose_s --tests-delta ${TD:-5}
RC=$?
rm -f E:/PoB_work/heavy_m1792z.run
echo "identZ end $(date '+%F %T') rc=$RC" >> $W/arms_start.txt
exit $RC
