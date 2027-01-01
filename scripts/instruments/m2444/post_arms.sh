#!/usr/bin/env bash
# (2444) 合流（波391）の腕の後の読み（m2441/post_arms.sh と m2437/post_arms.sh の写し・S11 を回す回の形）：
#   bash scripts/instruments/m2444/post_arms.sh foldbase|foldM|foldS|gate|lines|M|S11|rec <M の生> <M の成績表> <S11 の生> <S11 の成績表> <出力の置き場>   回した時の基線は種 1〜10＝m2441・種 11〜20＝m2437、採った後に既定を m2444 へ直した（2 組とも同じ木）。読むだけ。
#   fold…＝挙動の線 c391wo の畳み（fxwaterorder/read_wo.py の json と r7_fold.py の 2 表・置き場は環境 FO）。gate＝その線の世界の門（gate2.py の跳ね S1 を 2 組・read_wo.py の S2〜S5 と R1〜R8・r7_split.py）。lines と rec は 20 種をそろえて 1 回。
export PYTHONUTF8=1
K=$1; MI=$2; MC=$3; SI=$4; SC=$5; O=$6; R="$(cd "$(dirname "$0")/../../.." && pwd -W)"; S=$R/scripts/instruments; T=$S/m2444; W=$S/fxwaterorder; BM=D:/PoB_work/keep_2444/base_ins; BS=D:/PoB_work/keep_2444/a11; FO=${FO:-D:/PoB_work/m2444_work/fold}; PY="python -I -X utf8"; cd "$R"
L=$O/lines; mkdir -p $L $FO
fold() { $PY $W/read_wo.py fold $1 $2 $3 $FO/$4.json > $FO/$4.log 2>&1; echo "fold $4 rc=$?"; $PY $T/r7_fold.py $1 $FO/r7_$4 $2 $3 > $FO/r7_$4.log 2>&1; echo "r7_fold $4 rc=$?"; }
case $K in
  foldbase) fold $BM 1 10 bM; fold $BS 11 20 bS ;;
  foldM) fold $MI 1 10 aM ;;
  foldS) fold $SI 11 20 aS ;;
  gate) $PY $W/gate2.py 腕=$MI:1-10:cpop > $L/wo_gate2_M.txt 2>&1; echo "gate2 M rc=$?"; $PY $W/gate2.py 腕=$SI:11-20 > $L/wo_gate2_S11.txt 2>&1; echo "gate2 S11 rc=$?"
      $PY $W/read_wo.py read $FO/bM.json,$FO/bS.json $FO/aM.json,$FO/aS.json > $L/wo_read.txt 2>&1; echo "read_wo rc=$?"
      $PY $T/r7_split.py $FO/r7_bM,$FO/r7_bS $FO/r7_aM,$FO/r7_aS > $L/wo_r7.txt 2>&1; echo "r7_split rc=$?" ;;
  lines) $PY $T/wave391.py $BM $BS $MI $SI > $L/wave391.txt 2>&1; echo "wave391 rc=$?"
      $PY $T/costrows.py $R/measurements/b10_20270101_m2444_ins.cost $MC.cost $R/measurements/b10s11_20270101_m2444_ins.cost $SC.cost > $L/costrows.txt 2>&1; echo "costrows rc=$?"
      $PY $T/famrate.py $MI $SI > $L/famrate.txt 2>&1; echo "famrate rc=$?"
      $PY $T/tradeshare.py $MI $SI > $L/tradeshare.txt 2>&1; echo "tradeshare rc=$?"
      $PY $T/bases4.py $MI $SI > $L/bases4.txt 2>&1; echo "bases4 rc=$?"
      $PY $T/extra.py $BM $BS $MI $SI > $L/extra.txt 2>&1; echo "extra rc=$?"
      $PY $T/read_side.py $BM $BS $MI $SI > $L/read_side.txt 2>&1; echo "read_side rc=$?"
      for y in "1783 1783" "1784 1799" "1800 1815" "1816 1849" "1850 1899" "1900 1949"; do $PY $T/fam.py $BM $BS $MI $SI $y; done > $L/fam.txt 2>&1; echo "fam rc=$?" ;;
  M) BASENAME=${BASENAME:?新しい基線の名} bash $T/read_m2444.sh $MI $MC b10_20270101_m2444_ins $BM ${TAGM:-m2444M} $O/readM 1 ;;
  S11) BASENAME=${BASENAME:?新しい基線の名} bash $T/read_m2444.sh $SI $SC b10s11_20270101_m2444_ins $BS ${TAGS:-m2444S} $O/readS11 11 ;;
  rec) $PY $T/gdp20.py $MI $SI > $O/gdp20.txt 2>&1; echo "gdp20 rc=$?"
      $PY $T/gdp8.py $BM $BS $MI $SI > $O/gdp8.txt 2>&1; echo "gdp8 rc=$?"
      $PY $T/post.py $MI $SI > $O/post.txt 2>&1; echo "post rc=$?"
      mkdir -p $FO/low; $PY $T/low10.py $MI $SI $FO/low > $O/low10.txt 2>&1; L=$?; echo "low10 rc=$L"; [ $L = 0 ] && { $PY $T/ext.py $MI $SI $FO/low > $O/ext.txt 2>&1; echo "ext rc=$?"; }
      $PY $T/colony_count.py $BM:1 $BS:11 $MI:1 $SI:11 > $O/colony.txt 2>&1; echo "colony rc=$?"
      { $PY $T/civil.py $BM:1 $MI:1; $PY $T/civil.py $BS:11 $SI:11; } > $O/civil.txt 2>&1; echo "civil rc=$?"
      $PY $T/xmig.py $BM:1 $MI:1 > $O/xmigM.txt 2>&1; echo "xmigM rc=$?"; $PY $T/xmig.py $BS:11 $SI:11 > $O/xmigS.txt 2>&1; echo "xmigS rc=$?" ;;
esac
echo POSTDONE $K
