#!/usr/bin/env bash
# (1486) c161cp 腕 B：データの木（旗の器なし・OpeningBakeEnabled 0＝既定）・計器つき 10 種・9 国・全ての表（基線の生 keep_1482/base_ins と同じ 184 表）。前例 c159qc/armB_run.sh の写し。heavy_c161cp.run を走る間だけ置く。
cd /d/PoB_work/wt_c161cp || exit 9
echo "c161cp armB $(date '+%F %T')" > /d/PoB_work/heavy_c161cp.run
export POB_WORK=E:/PoB_work/c161cp_work
export POB_INSTRUMENTS_NATIONS="清,ロシア,オスマン,フランス,イギリス,プロイセン,オーストリア,日本,アメリカ"
bash scripts/instruments/batch.sh prep c161cpB commit:$(git rev-parse HEAD) plain || { rm -f /d/PoB_work/heavy_c161cp.run; exit 8; }
INS=1 bash scripts/instruments/batch.sh run c161cpB 10
RC=$?
rm -f /d/PoB_work/heavy_c161cp.run
exit $RC
