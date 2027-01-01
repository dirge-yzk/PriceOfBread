#!/usr/bin/env bash
# (2451) 合流（波393）の腕の後の読み（m2444/post_arms.sh と m2447/post_arms.sh の写し・S11 を回す回の形）：
#   bash scripts/instruments/m2451/post_arms.sh foldM|foldS|aim|lines|M|S11|rec <M の生> <M の成績表> <S11 の生> <S11 の成績表> <出力の置き場>   回した時の基線は種 1〜10＝m2447・種 11〜20＝m2444、採った後に既定を m2451 へ直した（2 組とも同じ木）。読むだけ。
#   fold…＝c393sel/post_sel.py の畳み（置き場は環境 FO・基線の畳みは線の担当の D:/PoB_work/c393sel_work/base_m と base_s）。aim＝狙いの量（登録の読み手 read_sel.py と、切った読みの fam_sel.py）と世界の数の線・c393fue の混じる四半期（read_cars.py）。lines と rec は 20 種をそろえて 1 回。
export PYTHONUTF8=1
K=$1; MI=$2; MC=$3; SI=$4; SC=$5; O=$6; R="$(cd "$(dirname "$0")/../../.." && pwd -W)"; S=$R/scripts/instruments; T=$S/m2451; BM=${BM:-D:/PoB_work/keep_2451/base_ins}; BS=${BS:-D:/PoB_work/keep_2451/a11}; FO=${FO:-D:/PoB_work/m2451_work/fold}; FB=${FB:-D:/PoB_work/c393sel_work/base_m,D:/PoB_work/c393sel_work/base_s}; PY="python -I -X utf8"; cd "$R"
L=$O/lines; mkdir -p $L $FO
case $K in
  foldM) $PY $S/c393sel/post_sel.py $MI $FO/aM > $FO/aM.log 2>&1; echo "foldM rc=$?" ;;
  foldS) $PY $S/c393sel/post_sel.py $SI $FO/aS > $FO/aS.log 2>&1; echo "foldS rc=$?" ;;
  aim) $PY $S/c393sel/read_sel.py $MI,$SI $FB $FO/aM,$FO/aS > $L/sel_read.txt 2>&1; echo "read_sel rc=$?"
      $PY $T/fam_sel.py $MI,$SI > $L/sel_fam.txt 2>&1; echo "fam_sel rc=$?"
      { $PY $S/c393fue/read_cars.py $MI 1 10; $PY $S/c393fue/read_cars.py $SI 11 20; } > $L/fue_cars.txt 2>&1; echo "read_cars rc=$?" ;;
  lines) $PY $T/wave393.py $BM $BS $MI $SI > $L/wave393.txt 2>&1; echo "wave393 rc=$?"
      $PY $T/costrows.py $R/measurements/b10_20270102_m2451_ins.cost $MC.cost $R/measurements/b10s11_20270102_m2451_ins.cost $SC.cost > $L/costrows.txt 2>&1; echo "costrows rc=$?"
      $PY $T/famrate.py $MI $SI > $L/famrate.txt 2>&1; echo "famrate rc=$?"
      $PY $T/tradeshare.py $MI $SI > $L/tradeshare.txt 2>&1; echo "tradeshare rc=$?"
      $PY $T/bases4.py $MI $SI > $L/bases4.txt 2>&1; echo "bases4 rc=$?"
      $PY $T/extra.py $BM $BS $MI $SI > $L/extra.txt 2>&1; echo "extra rc=$?"
      $PY $T/read_side.py $BM $BS $MI $SI > $L/read_side.txt 2>&1; echo "read_side rc=$?"
      for y in "1783 1783" "1784 1799" "1800 1815" "1816 1849" "1850 1899" "1900 1949"; do $PY $T/fam.py $BM $BS $MI $SI $y; done > $L/fam.txt 2>&1; echo "fam rc=$?" ;;
  M) BASENAME=${BASENAME:-m2451} bash $T/read_m2451.sh $MI $MC b10_20270102_m2451_ins $BM ${TAGM:-m2451M} $O/readM 1 ;;
  S11) BASENAME=${BASENAME:-m2451} bash $T/read_m2451.sh $SI $SC b10s11_20270102_m2451_ins $BS ${TAGS:-m2451S} $O/readS11 11 ;;
  rec) $PY $T/gdp20.py $MI $SI > $O/gdp20.txt 2>&1; echo "gdp20 rc=$?"
      $PY $T/gdp8.py $BM $BS $MI $SI > $O/gdp8.txt 2>&1; echo "gdp8 rc=$?"
      $PY $T/post.py $MI $SI > $O/post.txt 2>&1; echo "post rc=$?"
      mkdir -p $FO/low; $PY $T/low10.py $MI $SI $FO/low > $O/low10.txt 2>&1; L=$?; echo "low10 rc=$L"; [ $L = 0 ] && { $PY $T/ext.py $MI $SI $FO/low > $O/ext.txt 2>&1; echo "ext rc=$?"; }
      $PY $T/colony_count.py $BM:1 $BS:11 $MI:1 $SI:11 > $O/colony.txt 2>&1; echo "colony rc=$?"
      { $PY $T/civil.py $BM:1 $MI:1; $PY $T/civil.py $BS:11 $SI:11; } > $O/civil.txt 2>&1; echo "civil rc=$?"
      $PY $T/xmig.py $BM:1 $MI:1 > $O/xmigM.txt 2>&1; echo "xmigM rc=$?"; $PY $T/xmig.py $BS:11 $SI:11 > $O/xmigS.txt 2>&1; echo "xmigS rc=$?" ;;
esac
echo POSTDONE $K
