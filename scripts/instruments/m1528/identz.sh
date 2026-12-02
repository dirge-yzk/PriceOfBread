#!/usr/bin/env bash
# (1528) 合流の腕 Z（m1515/identz.sh の型・ident 段 2〔g8 が計器 6 本に触れる＝全ての表〕・PRUNE は既定）。
#   木＝恒等と道具の線だけ（g8・zi・gr）を合わせた使い捨ての木 D:/PoB_work/wt_m1528z（挙動の線 rc・vd は入っていない）。
#   判定は main（dbdb39002）の ident_check と ident.cfg＝ident.sh を D:/PoB_work/wt_m1528id（dbdb39002 の detached の写し）から回す（zi の新しい許しはこの合流では使わない）。
#   宣言：--tests-delta -3（g8 −3・zi 0・gr 0）・--saveleak・--ng。--grown-ok・--added-tables・--cost-allow・--removed-tables は無し。
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/m1528_work/identz.mark bash scripts/instruments/m1528/identz.sh   （run_in_background で起こす）
unset POB_INSTRUMENTS_TABLES
W=D:/PoB_work/m1528_work
export TEMP=D:/PoB_work/m1528z_tmp TMP=D:/PoB_work/m1528z_tmp
mkdir -p $TEMP
cd D:/PoB_work/wt_m1528id || exit 2
FREE=$(python -c "import shutil;print(round(shutil.disk_usage('D:/').free/1e9,2))")
echo "identZ start $(date '+%F %T') tree=$(git -C D:/PoB_work/wt_m1528z rev-parse --short=9 HEAD) judge=$(git rev-parse --short=9 HEAD) Dfree=${FREE}GB armsfree=$(bash scripts/instruments/tools/arms.sh free)" >> $W/arms_start.txt
echo "m1528z $(date '+%F %T')" > D:/PoB_work/heavy_m1528z.run
bash scripts/instruments/ident/ident.sh run m1528z --tree D:/PoB_work/wt_m1528z --work D:/PoB_work/ident_m1528z --saveleak --ng --save 20261202 --stage2 --tests-delta ${TD:--3}
RC=$?
rm -f D:/PoB_work/heavy_m1528z.run
echo "identZ end $(date '+%F %T') rc=$RC" >> $W/arms_start.txt
exit $RC
