#!/usr/bin/env bash
# (1523) 合流：合わせた木（gr・g7・zg）のフルスイート（split_suite.sh・SKIPINS=1・m1519/suite.sh の写し・挙動の線 0 本＝腕 Z と同時）。重い仕事の枠に数えない。
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/m1523_work/suite.mark bash scripts/instruments/m1523/suite.sh <作業フォルダ（D:/…）>   （run_in_background で起こす）
WK=${1:?作業フォルダ}
cd "$(dirname "$0")/../../.."
SKIPINS=1 bash scripts/instruments/suite/split_suite.sh "$WK"
