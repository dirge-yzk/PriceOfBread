#!/usr/bin/env bash
# (1474) c159qc 腕 B：データの木（旗の器なし・OpeningBakeEnabled 0＝既定）・計器つき 10 種・9 国・全ての表（基線の生 keep_1462/base_ins と同じ表）。heavy_c159qc.run を走る間だけ置く。
cd /d/PoB_work/wt_c159qc || exit 9
echo "c159qc armB $(date '+%F %T')" > /d/PoB_work/heavy_c159qc.run
export POB_WORK=E:/PoB_work/c159qc_work
export POB_INSTRUMENTS_NATIONS="清,ロシア,オスマン,フランス,イギリス,プロイセン,オーストリア,日本,アメリカ"
bash scripts/instruments/batch.sh prep c159qcB commit:$(git rev-parse HEAD) plain || { rm -f /d/PoB_work/heavy_c159qc.run; exit 8; }
INS=1 bash scripts/instruments/batch.sh run c159qcB 10
RC=$?
rm -f /d/PoB_work/heavy_c159qc.run
exit $RC
