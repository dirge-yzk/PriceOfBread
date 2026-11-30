#!/usr/bin/env bash
# (1466) c158ro 腕 B：旗 1 の木（d073e3343＝SimCore は 50fa39536 と同じ）・計器つき 10 種・9 国・全ての表。heavy_c158ro.run を走る間だけ置く。
cd /d/PoB_work/wt_c158ro || exit 9
echo "c158ro armB $(date '+%F %T')" > /d/PoB_work/heavy_c158ro.run
export POB_WORK=D:/PoB_work/c158ro_work
export POB_INSTRUMENTS_NATIONS="清,ロシア,オスマン,フランス,イギリス,プロイセン,オーストリア,日本,アメリカ"
INS=1 bash scripts/instruments/batch.sh run c158roB 10
RC=$?
rm -f /d/PoB_work/heavy_c158ro.run
exit $RC
