#!/usr/bin/env bash
# (1509) 合流：合わせた木（cu・fb・za＋台帳の錨の取り直し）のフルスイート（split_suite.sh・SKIPINS=1）＝⓪。挙動の線の無い回＝腕 Z と同時に起こす（重い仕事の枠に数えない）。測る木は腕 Z と同じ使い捨ての worktree wt_m1509z。
#   bash scripts/instruments/tools/bg.sh D:/PoB_work/m1509_work/suite.mark bash scripts/instruments/m1509/suite.sh <作業フォルダ（D:/…）>   （run_in_background で起こす）
WK=${1:?作業フォルダ}
cd D:/PoB_work/wt_m1509z || exit 2
SKIPINS=1 bash scripts/instruments/suite/split_suite.sh "$WK"
