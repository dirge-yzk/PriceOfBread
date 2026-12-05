#!/usr/bin/env bash
# (1488) c162pc0：フルスイート（split_suite.sh・5 本の同時の流し・SKIPINS=1）を重い仕事の枠の中で 1 回回す。
#   呼び方： bash scripts/instruments/tools/bg.sh D:/PoB_work/c162pc0_work/suite.done bash scripts/instruments/c162pc0/suite.sh
#   枠（heavy_*.run）が 2 本あれば 3 で返る（走っていない＝空きを待って呼び直す）。D: の空きが 35GB 未満なら 4。
WK=D:/PoB_work/c162pc0_work/suite
HV=$(ls D:/PoB_work/heavy_*.run 2>/dev/null | wc -l)
[ "$HV" -ge 2 ] && { echo "ARMFULL 枠 $HV 本"; exit 3; }
FREE=$(python -I -X utf8 -c "import shutil;print(shutil.disk_usage('D:/').free//2**30)")
[ "$FREE" -lt 35 ] && { echo "DISK D: の空き ${FREE}GB"; exit 4; }
echo "c162pc0 suite $(date '+%F %T')" > D:/PoB_work/heavy_c162pc0.run
cd "$(dirname "$0")/../../.."
SKIPINS=1 ART=D:/PoB_work/c162pc0_work/art bash scripts/instruments/suite/split_suite.sh $WK
RC=$?
rm -f D:/PoB_work/heavy_c162pc0.run
exit $RC
