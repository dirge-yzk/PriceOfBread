#!/usr/bin/env bash
# (1515) 合流：合わせた木（cb・sm・pt・zl・tf）のフルスイート（split_suite.sh・SKIPINS=1・m1487/suite.sh の写し）。重い仕事の印 D:/PoB_work/heavy_m1515suite.run。
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/m1515_work/suite.mark bash scripts/instruments/m1515/suite.sh <作業フォルダ（D:/…）>   （run_in_background で起こす）
WK=${1:?作業フォルダ}
echo "m1515suite $(date '+%F %T')" > D:/PoB_work/heavy_m1515suite.run
cd "$(dirname "$0")/../../.."
SKIPINS=1 bash scripts/instruments/suite/split_suite.sh "$WK"
RC=$?
rm -f D:/PoB_work/heavy_m1515suite.run
exit $RC
