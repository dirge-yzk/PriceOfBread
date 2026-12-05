#!/usr/bin/env bash
# (1457) c157lg 腕 B（再開後の回し直し・木 4ec431299 の作業ツリー＝SimCore は c93132435 と同じ）
set -u
cd /d/PoB_work/wt_c157lg || exit 9
export POB_WORK=D:/PoB_work/c157lg_work
unset POB_INSTRUMENTS_TABLES
export POB_INSTRUMENTS_NATIONS="清,ロシア,オスマン,フランス,イギリス,プロイセン,オーストリア,日本,アメリカ"
echo "c157lg armB $(date '+%F %T')" > /d/PoB_work/heavy_c157lg.run
bash scripts/instruments/batch.sh prep c157lgB "dir:D:/PoB_work/wt_c157lg" plain || { rm -f /d/PoB_work/heavy_c157lg.run; exit 5; }
INS=1 bash scripts/instruments/batch.sh run c157lgB 10
RC=$?
rm -f /d/PoB_work/heavy_c157lg.run
exit $RC
