#!/usr/bin/env bash
# (1491) 合流：合わせた木（pc0・tr・sx）のフルスイート（split_suite.sh・SKIPINS=1）＝⓪（腕 Z の前に 1 回）。重い仕事の印 D:/PoB_work/heavy_m1491suite.run。
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/m1491_work/suite.mark bash scripts/instruments/m1491/suite.sh <作業フォルダ（D:/…）>   （run_in_background で起こす）
WK=${1:?作業フォルダ}
echo "m1491suite $(date '+%F %T')" > D:/PoB_work/heavy_m1491suite.run
cd "$(dirname "$0")/../../.."
SKIPINS=1 bash scripts/instruments/suite/split_suite.sh "$WK"
RC=$?
rm -f D:/PoB_work/heavy_m1491suite.run
exit $RC
