#!/usr/bin/env bash
# (1505) 合流の腕 Z2（lk を保留にした後の採る木 31c0f40fa〔cg・sf・zd〕で回し直す・INSRAW の木を main の歴史に置くため・identz.sh の写し・ident 段 2〔cg が計器 clsflow_s に列を足す＝全ての表〕・PRUNE=0〔lk を採らない時に INSRAW へ回せるように〕・木は採る木の使い捨ての worktree wt_m1505z2（detached）・作業は D:）。
#   宣言：--grown-ok clsflow_s（cg）・--tests-delta 8（cg 7・sf 1・zd 0）・--saveleak（既定どおり）。--added-tables・--cost-allow・--removed-cols は無し。
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/m1505_work/identz2.mark bash scripts/instruments/m1505/identz2.sh   （run_in_background で起こす）
unset POB_INSTRUMENTS_TABLES
W=D:/PoB_work/m1505_work
export TEMP=D:/PoB_work/m1505z2_tmp TMP=D:/PoB_work/m1505z2_tmp PRUNE=0
mkdir -p $TEMP
cd D:/PoB_work/wt_m1505z2 || exit 2
FREE=$(python -c "import shutil;print(round(shutil.disk_usage('D:/').free/1e9,2))")
echo "identZ2 start $(date '+%F %T') tree=$(git rev-parse --short=9 HEAD) Dfree=${FREE}GB armsfree=$(bash scripts/instruments/tools/arms.sh free)" >> $W/arms_start.txt
echo "m1505z2 $(date '+%F %T')" > D:/PoB_work/heavy_m1505z2.run
bash scripts/instruments/ident/ident.sh run m1505z2 --tree D:/PoB_work/wt_m1505z2 --work D:/PoB_work/ident_m1505z2 --saveleak --ng --save 20261201 --stage2 --tests-delta ${TD:-8} --grown-ok clsflow_s
RC=$?
rm -f D:/PoB_work/heavy_m1505z2.run
echo "identZ2 end $(date '+%F %T') rc=$RC" >> $W/arms_start.txt
exit $RC
