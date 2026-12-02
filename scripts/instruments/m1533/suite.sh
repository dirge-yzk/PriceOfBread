#!/usr/bin/env bash
# (1533) 合流：合わせた木（gw・zb・bm の記録・vd）のフルスイート（split_suite.sh・SKIPINS=1・m1515/suite.sh の写し）。重い仕事の印 D:/PoB_work/heavy_m1533suite.run。
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/m1533_work/suite.mark bash scripts/instruments/m1533/suite.sh <作業フォルダ（D:/…）>   （run_in_background で起こす）
WK=${1:?作業フォルダ}
echo "m1533suite $(date '+%F %T')" > D:/PoB_work/heavy_m1533suite.run
cd "$(dirname "$0")/../../.."
SKIPINS=1 bash scripts/instruments/suite/split_suite.sh "$WK"
RC=$?
rm -f D:/PoB_work/heavy_m1533suite.run
exit $RC
