#!/usr/bin/env bash
# (1506) c166cu フルスイート 1 回（split_suite.sh・SKIPINS=1）。重い仕事の札が 2 本あれば 3 で返る（走らない）。D: の空き 35GB＋2GB 未満なら 4。
K=c166cu; W=D:/PoB_work/${K}_work/suite; T=D:/PoB_work/wt_$K
HV=$(ls D:/PoB_work/heavy_*.run 2>/dev/null | wc -l)
[ "$HV" -ge 2 ] && { echo "ARMFULL 札 $HV 本：$(ls D:/PoB_work/heavy_*.run | tr '\n' ' ')"; exit 3; }
FREE=$(df -BG --output=avail /d | tail -1 | tr -dc 0-9)
[ "$FREE" -lt 37 ] && { echo "D: の空き ${FREE}GB＜35GB＋2GB"; exit 4; }
echo "$K suite $(date '+%F %T')" > D:/PoB_work/heavy_$K.run
echo "空き D: ${FREE}GB 札 $HV 本 開始 $(date '+%F %T') HEAD=$(git -C $T rev-parse --short HEAD)"
SKIPINS=1 bash $T/scripts/instruments/suite/split_suite.sh $W; RC=$?
rm -f D:/PoB_work/heavy_$K.run
echo "split_suite rc=$RC 終了 $(date '+%F %T')"
exit $RC
