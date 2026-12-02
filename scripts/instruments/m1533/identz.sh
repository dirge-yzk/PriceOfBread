#!/usr/bin/env bash
# (1533) 合流の腕 Z（m1515/identz.sh の型・ident 段 2〔gw が計器 6 本に触れる＝全ての表〕・PRUNE は既定）。
#   木＝恒等と道具の線だけ（gw・zb・bm の止めた記録）を合わせた使い捨ての木 D:/PoB_work/wt_m1533z（挙動の線 vd は入っていない）。
#   判定は main（bf82e04e3）の ident_check と ident.cfg＝ident.sh を D:/PoB_work/wt_m1533id（bf82e04e3 の detached の写し）から回す（zi の新しい許しはこの合流では使わない）。
#   宣言：--tests-delta 3（gw +3・zb 0・bm 0）・--saveleak・--ng。--grown-ok・--added-tables・--cost-allow・--removed-tables は無し。
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/m1533_work/identz.mark bash scripts/instruments/m1533/identz.sh   （run_in_background で起こす）
unset POB_INSTRUMENTS_TABLES
W=D:/PoB_work/m1533_work
export TEMP=D:/PoB_work/m1533z_tmp TMP=D:/PoB_work/m1533z_tmp
mkdir -p $TEMP
cd D:/PoB_work/wt_m1533id || exit 2
FREE=$(python -c "import shutil;print(round(shutil.disk_usage('D:/').free/1e9,2))")
echo "identZ start $(date '+%F %T') tree=$(git -C D:/PoB_work/wt_m1533z rev-parse --short=9 HEAD) judge=$(git rev-parse --short=9 HEAD) Dfree=${FREE}GB armsfree=$(bash scripts/instruments/tools/arms.sh free)" >> $W/arms_start.txt
echo "m1533z $(date '+%F %T')" > D:/PoB_work/heavy_m1533z.run
bash scripts/instruments/ident/ident.sh run m1533z --tree D:/PoB_work/wt_m1533z --work D:/PoB_work/ident_m1533z --saveleak --ng --save 20261202 --stage2 --tests-delta ${TD:-3}
RC=$?
rm -f D:/PoB_work/heavy_m1533z.run
echo "identZ end $(date '+%F %T') rc=$RC" >> $W/arms_start.txt
exit $RC
