#!/usr/bin/env bash
# (1446) 合流の腕 Z（ident 段 2・合わせた木から挙動の旗 3 本〔RailInfraViaTransport・JobRoomSaturating・CrossBorderCapByRoom〕を 0 へ戻した使い捨ての木 wt_m1446z）。
#   宣言：ms2 の armsfill_s の militarismMul 列を消した・テストの差 +11（ms2 0・lk2 0・ri +6・ha2 +5）。
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/m1446_work/identz.mark bash scripts/instruments/m1446/identz.sh   （run_in_background で起こす）
unset POB_INSTRUMENTS_TABLES
export TEMP=D:/PoB_work/m1446_work/tmp TMP=D:/PoB_work/m1446_work/tmp
mkdir -p $TEMP
cd D:/PoB_work/wt_m1446z || exit 2
FREE=$(python -c "import shutil;print(round(shutil.disk_usage('D:/').free/1e9,2))")
echo "identZ start $(date '+%F %T') tree=$(git rev-parse --short=9 HEAD) Dfree=${FREE}GB armsfree=$(bash scripts/instruments/tools/arms.sh free)" >> D:/PoB_work/m1446_work/arms_start.txt
echo "m1446z $(date '+%F %T')" > D:/PoB_work/heavy_m1446z.run
bash scripts/instruments/ident/ident.sh run m1446z --tree D:/PoB_work/wt_m1446z --work D:/PoB_work/ident_m1446z --saveleak --ng --save 20261129 --stage2 --removed-cols armsfill_s:militarismMul --tests-delta ${TD:-11}
RC=$?
rm -f D:/PoB_work/heavy_m1446z.run
echo "identZ end $(date '+%F %T') rc=$RC" >> D:/PoB_work/m1446_work/arms_start.txt
exit $RC
