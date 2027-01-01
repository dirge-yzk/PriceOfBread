#!/usr/bin/env bash
# (2447) 合流（波392）の腕の後の読み（m2441/post_arms.sh の写し・S11 を回さない回の形）：
#   bash scripts/instruments/m2447/post_arms.sh lines|M <M の生> <M の成績表> <出力の置き場>   回した時の基線は m2444（種 1〜20 が同じ木）・採った後に既定を m2447 へ直した（種 11〜20 の基線は keep_2444/a11 のまま）。lines＝挙動の線 c392ps の世界の数（wave392.py）・教育と薬の請求と払いのずれ（read_claims.py）・計算量の行（costrows.py）。M＝止める線と記録の段（read_m2447.sh・BASE10=1）。S11 を回す波は m2444/post_arms.sh の lines・S11・rec の段を写す。読むだけ。
export PYTHONUTF8=1
K=$1; MI=$2; MC=$3; O=$4; R="$(cd "$(dirname "$0")/../../.." && pwd -W)"; T=$R/scripts/instruments/m2447; B=D:/PoB_work/keep_2447; BS=D:/PoB_work/keep_2444; PY="python -I -X utf8"; cd "$R"
mkdir -p "$O"
case $K in
  lines) L=$O/lines; mkdir -p $L
      $PY $T/wave392.py $B/base_ins $BS/a11 $MI > $L/wave392.txt 2>&1; echo "wave392 rc=$?"
      { echo "== 基線 m2447（種 1〜10）"; $PY $T/read_claims.py $B/base_ins 1 10; echo "== 腕（種 1〜10）"; $PY $T/read_claims.py $MI 1 10; } > $L/claims.txt 2>&1; echo "claims rc=$?"
      $PY $T/costrows.py $R/measurements/b10_20270101_m2447_ins.cost $MC.cost > $L/costrows.txt 2>&1; echo "costrows rc=$?" ;;
  M) BASE10=1 BASENAME=${BASENAME:-m2447} bash $T/read_m2447.sh $MI $MC b10_20270101_m2447_ins $B/base_ins ${TAGM:-m2447M} $O/readM 1 ;;
esac
echo POSTDONE $K
