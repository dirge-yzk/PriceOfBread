#!/usr/bin/env bash
# (1457) c157lg 腕 B の木（4ec431299）でフルスイート 1 回（㉜ の改め・腕 B の後）
cd /d/PoB_work/wt_c157lg || exit 9
echo "c157lg suite $(date '+%F %T')" > /d/PoB_work/heavy_c157lg.run
bash scripts/instruments/suite/split_suite.sh D:/PoB_work/c157lg_work/suite
RC=$?
rm -f /d/PoB_work/heavy_c157lg.run
exit $RC
