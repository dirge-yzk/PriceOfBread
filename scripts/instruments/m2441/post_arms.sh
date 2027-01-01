#!/usr/bin/env bash
# (2441) 合流（波390）の腕の後の読み（m2437/post_arms.sh の写し・S11 を回さない回の形）：
#   bash scripts/instruments/m2441/post_arms.sh lines|M <M の生> <M の成績表> <出力の置き場>   回した時の基線は m2437・採った後に既定を m2441 へ直した（種 11〜20 の基線は keep_2437/a11 のまま）。S11 を回す波は m2437/post_arms.sh の lines・S11・rec の段を写す（読み手はこのフォルダに在る）。lines＝この波の挙動の線 c390pst の世界の数（wave390.py）と計算量の行（costrows.py）。M＝止める線と記録の段（read_m2441.sh・BASE10=1）。読むだけ。
export PYTHONUTF8=1
K=$1; MI=$2; MC=$3; O=$4; R="$(cd "$(dirname "$0")/../../.." && pwd -W)"; T=$R/scripts/instruments/m2441; B=D:/PoB_work/keep_2441; BS=D:/PoB_work/keep_2437; PY="python -I -X utf8"; cd "$R"
mkdir -p "$O"
case $K in
  lines) L=$O/lines; mkdir -p $L
      $PY $T/wave390.py $B/base_ins $BS/a11 $MI > $L/wave390.txt 2>&1; echo "wave390 rc=$?"
      $PY $T/costrows.py $R/measurements/b10_20270101_m2441_ins.cost $MC.cost > $L/costrows.txt 2>&1; echo "costrows rc=$?" ;;
  M) BASE10=1 BASENAME=${BASENAME:-m2441} bash $T/read_m2441.sh $MI $MC b10_20270101_m2441_ins $B/base_ins ${TAGM:-m2441M} $O/readM 1 ;;
esac
echo POSTDONE $K
