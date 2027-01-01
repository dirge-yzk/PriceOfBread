#!/usr/bin/env bash
# (2454) 合流（波394）の腕の後の読み（m2451/post_arms.sh の写し・S11 を回す回の形・c393 の線の畳みと狙いの読みは外した）：
#   bash scripts/instruments/m2454/post_arms.sh aim|lines|M|S11|rec <M の生> <M の成績表> <S11 の生> <S11 の成績表> <出力の置き場>   比べる基線は 2 組とも m2451（同じ木 7c9a143e5）。読むだけ。
#   aim＝c394slr の狙いの量（登録の読み手 fxsellres/read_sellres.py。M は採否・S11 は読むだけ）。aimM は M だけ（S11 の前に読む）。lines と rec は 20 種をそろえて 1 回。
export PYTHONUTF8=1
K=$1; MI=$2; MC=$3; SI=$4; SC=$5; O=$6; R="$(cd "$(dirname "$0")/../../.." && pwd -W)"; S=$R/scripts/instruments; T=$S/m2454; BM=${BM:-D:/PoB_work/keep_2451/base_ins}; BS=${BS:-D:/PoB_work/keep_2451/a11}; FO=${FO:-D:/PoB_work/m2454_work/fold}; PY="python -I -X utf8"; cd "$R"
L=$O/lines; mkdir -p $L $FO
case $K in
  aimM) $PY $S/fxsellres/read_sellres.py $MI $BM 1 > $L/slr_aimM.txt 2>&1; echo "aimM rc=$?" ;;
  aimS) $PY $S/fxsellres/read_sellres.py $SI $BS 11 > $L/slr_aimS11.txt 2>&1; echo "aimS rc=$?" ;;
  lines) $PY $T/wave394.py $BM $BS $MI $SI > $L/wave394.txt 2>&1; echo "wave394 rc=$?"
      $PY $T/mint_ratio.py $BM $BS $MI $SI > $L/mint_ratio.txt 2>&1; echo "mint_ratio rc=$?"
      $PY $T/costrows.py $R/measurements/b10_20270102_m2451_ins.cost $MC.cost $R/measurements/b10s11_20270102_m2451_ins.cost $SC.cost > $L/costrows.txt 2>&1; echo "costrows rc=$?"
      $PY $T/famrate.py $MI $SI > $L/famrate.txt 2>&1; echo "famrate rc=$?"
      $PY $T/tradeshare.py $MI $SI > $L/tradeshare.txt 2>&1; echo "tradeshare rc=$?"
      $PY $T/bases4.py $MI $SI > $L/bases4.txt 2>&1; echo "bases4 rc=$?"
      $PY $T/extra.py $BM $BS $MI $SI > $L/extra.txt 2>&1; echo "extra rc=$?"
      $PY $T/read_side.py $BM $BS $MI $SI > $L/read_side.txt 2>&1; echo "read_side rc=$?"
      for y in "1783 1783" "1784 1799" "1800 1815" "1816 1849" "1850 1899" "1900 1949"; do $PY $T/fam.py $BM $BS $MI $SI $y; done > $L/fam.txt 2>&1; echo "fam rc=$?" ;;
  M) BASENAME=${BASENAME:-m2454} bash $T/read_m2454.sh $MI $MC b10_20270102_m2451_ins $BM ${TAGM:-m2454M} $O/readM 1 ;;
  S11) BASENAME=${BASENAME:-m2454} bash $T/read_m2454.sh $SI $SC b10s11_20270102_m2451_ins $BS ${TAGS:-m2454S} $O/readS11 11 ;;
  rec) $PY $T/gdp20.py $MI $SI > $O/gdp20.txt 2>&1; echo "gdp20 rc=$?"
      $PY $T/gdp8.py $BM $BS $MI $SI > $O/gdp8.txt 2>&1; echo "gdp8 rc=$?"
      $PY $T/post.py $MI $SI > $O/post.txt 2>&1; echo "post rc=$?"
      mkdir -p $FO/low; $PY $T/low10.py $MI $SI $FO/low > $O/low10.txt 2>&1; L=$?; echo "low10 rc=$L"; [ $L = 0 ] && { $PY $T/ext.py $MI $SI $FO/low > $O/ext.txt 2>&1; echo "ext rc=$?"; }
      $PY $T/colony_count.py $BM:1 $BS:11 $MI:1 $SI:11 > $O/colony.txt 2>&1; echo "colony rc=$?"
      { $PY $T/civil.py $BM:1 $MI:1; $PY $T/civil.py $BS:11 $SI:11; } > $O/civil.txt 2>&1; echo "civil rc=$?"
      $PY $T/xmig.py $BM:1 $MI:1 > $O/xmigM.txt 2>&1; echo "xmigM rc=$?"; $PY $T/xmig.py $BS:11 $SI:11 > $O/xmigS.txt 2>&1; echo "xmigS rc=$?" ;;
esac
echo POSTDONE $K
