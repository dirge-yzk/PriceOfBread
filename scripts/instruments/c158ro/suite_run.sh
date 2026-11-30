#!/usr/bin/env bash
# (1466) c158ro 腕 B の木（d073e3343）でフルスイート 1 回（㉜ の改め・腕 B の後）
cd /d/PoB_work/wt_c158ro || exit 9
echo "c158ro suite $(date '+%F %T')" > /d/PoB_work/heavy_c158ro.run
bash scripts/instruments/suite/split_suite.sh D:/PoB_work/c158ro_work/suite
RC=$?
rm -f /d/PoB_work/heavy_c158ro.run
exit $RC
