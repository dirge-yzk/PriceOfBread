#!/usr/bin/env bash
# (1465) c158et 腕 B（計器つき 10 種・全ての表・木は wt_c158et の作業ツリー＝コミット 1d5361ab9 以後で SimCore は同じ）
set -u
cd /d/PoB_work/wt_c158et || exit 9
export POB_WORK=D:/PoB_work/c158et_work
unset POB_INSTRUMENTS_TABLES
export POB_INSTRUMENTS_NATIONS="清,ロシア,オスマン,フランス,イギリス,プロイセン,オーストリア,日本,アメリカ"
echo "c158et armB $(date '+%F %T')" > /d/PoB_work/heavy_c158et.run
bash scripts/instruments/batch.sh prep c158etB "dir:D:/PoB_work/wt_c158et" plain || { rm -f /d/PoB_work/heavy_c158et.run; exit 5; }
INS=1 bash scripts/instruments/batch.sh run c158etB 10
RC=$?
rm -f /d/PoB_work/heavy_c158et.run
exit $RC
