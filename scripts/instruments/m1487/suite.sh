#!/usr/bin/env bash
# (1487) 合流：合わせた木（ob・tb・cp）のフルスイート（split_suite.sh・SKIPINS=1）＝絞った試験の上位の集合（1 回目は pc0 を含む木で走査の番人 2 本が赤＝pc0 を外して回し直す）。重い仕事の印 D:/PoB_work/heavy_m1487suite.run。
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/m1487_work/suite.mark bash scripts/instruments/m1487/suite.sh <作業フォルダ（D:/…）>   （run_in_background で起こす）
WK=${1:?作業フォルダ}
echo "m1487suite $(date '+%F %T')" > D:/PoB_work/heavy_m1487suite.run
cd "$(dirname "$0")/../../.."
SKIPINS=1 bash scripts/instruments/suite/split_suite.sh "$WK"
RC=$?
rm -f D:/PoB_work/heavy_m1487suite.run
exit $RC
