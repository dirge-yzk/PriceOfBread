#!/usr/bin/env bash
# (1465) c158et 腕 B の木でフルスイート 1 回（㉜ の改め・腕 B の後）
cd /d/PoB_work/wt_c158et || exit 9
echo "c158et suite $(date '+%F %T')" > /d/PoB_work/heavy_c158et.run
bash scripts/instruments/suite/split_suite.sh D:/PoB_work/c158et_work/suite
RC=$?
rm -f /d/PoB_work/heavy_c158et.run
exit $RC
