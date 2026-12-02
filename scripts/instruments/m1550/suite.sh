#!/usr/bin/env bash
# (1550) 合流（m1533 の写し）：合わせた木（ry・zn・zj・zp・pd・lk・un）のフルスイート（split_suite.sh・SKIPINS=1・m1515/suite.sh の写し）。重い仕事の印 D:/PoB_work/heavy_m1550suite.run。
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/m1550_work/suite.mark bash scripts/instruments/m1550/suite.sh <作業フォルダ（D:/…）>   （run_in_background で起こす）
WK=${1:?作業フォルダ}
echo "m1550suite $(date '+%F %T')" > D:/PoB_work/heavy_m1550suite.run
cd "$(dirname "$0")/../../.."
SKIPINS=1 bash scripts/instruments/suite/split_suite.sh "$WK"
RC=$?
rm -f D:/PoB_work/heavy_m1550suite.run
exit $RC
