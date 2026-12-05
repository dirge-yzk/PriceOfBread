#!/usr/bin/env bash
# (1505) 合流：合わせた木（cg・sf・zd・lk）のフルスイート（split_suite.sh・SKIPINS=1）＝⓪（腕 Z と M の前に 1 回・挙動の線のある回＝腕 Z と同時に起こさない）。重い仕事の印 D:/PoB_work/heavy_m1505suite.run。
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/m1505_work/suite.mark bash scripts/instruments/m1505/suite.sh <作業フォルダ（D:/…）>   （run_in_background で起こす）
WK=${1:?作業フォルダ}
echo "m1505suite $(date '+%F %T')" > D:/PoB_work/heavy_m1505suite.run
cd "$(dirname "$0")/../../.."
SKIPINS=1 bash scripts/instruments/suite/split_suite.sh "$WK"
RC=$?
rm -f D:/PoB_work/heavy_m1505suite.run
exit $RC
