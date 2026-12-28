#!/usr/bin/env bash
# (2371) 合流（波373・検診の回）の腕の後の読みを 1 回で回す（m2366/post_arms.sh の写し・lines をこの回の線 c373bp へ替え、check＝検診を足した）：bash scripts/instruments/m2371/post_arms.sh lines|M|S11|rec|check <木の sha 40 桁> <M の生> <M の成績表> <S11 の生> <S11 の成績表> <出力の置き場>
#   採った後に基線を m2371（keep_2371）へ直した。lines は線 c373bp の回の物＝次の回は線の読みを替える。
export PYTHONUTF8=1
K=$1; SHA=$2; MI=$3; MC=$4; SI=$5; SC=$6; O=$7; R="$(cd "$(dirname "$0")/../../.." && pwd -W)"; S=$R/scripts/instruments; B=D:/PoB_work/keep_2371; PY="python -I -X utf8"; cd "$R"
mkdir -p "$O"
case $K in
  lines) L=$O/lines; mkdir -p $L
      $PY $S/m2371/read_bp.py $B/base_ins $B/a11 $MI $SI > $L/read_bp.txt 2>&1; echo "read_bp rc=$?"
      $PY $S/m2371/extra.py $B/base_ins $B/a11 $MI $SI > $L/extra.txt 2>&1; echo "extra rc=$?"
      for y in "1784 1799" "1800 1815" "1816 1849" "1850 1899" "1900 1949"; do $PY $S/m2371/fam.py $B/base_ins $B/a11 $MI $SI $y; done > $L/fam.txt 2>&1; echo "fam rc=$?" ;;
  check) $PY $S/c335zk/checkup.py $MC $MI > $O/checkup_M.txt 2>&1; echo "checkup M rc=$?"; $PY $S/c335zk/checkup.py $SC $SI > $O/checkup_S11.txt 2>&1; echo "checkup S11 rc=$?"
      $PY $S/m2212/std78.py $MI 1 10 > $O/std78_M.txt 2>&1; echo "std78 M rc=$?"; $PY $S/m2212/std78.py $SI 11 10 > $O/std78_S11.txt 2>&1; echo "std78 S11 rc=$?"
      $PY $S/m2212/std78.py $B/base_ins 1 10 > $O/std78_baseM.txt 2>&1; $PY $S/m2212/std78.py $B/a11 11 10 > $O/std78_baseS11.txt 2>&1; echo "std78 base rc=$?" ;;
  M) bash $S/m2371/read_m2371.sh $MI $MC b10_20261228_m2371_ins $B/base_ins ${TAGM:-m2371M} $O/readM 1 ;;
  S11) BASENAME=m2371 bash $S/m2371/read_m2371.sh $SI $SC b10s11_20261228_m2371_ins $B/a11 ${TAGS:-m2371S} $O/readS11 11 ;;
  rec) $PY $S/m2371/gdp20.py $MI $SI > $O/gdp20.txt 2>&1; echo "gdp20 rc=$?"
      $PY $S/m2371/gdp8.py $B/base_ins $B/a11 $MI $SI > $O/gdp8.txt 2>&1; echo "gdp8 rc=$?"
      $PY $S/m2371/post.py $MI $SI > $O/post.txt 2>&1; echo "post rc=$?"
      mkdir -p $O/low; $PY $S/m2371/low10.py $MI $SI $O/low > $O/low10.txt 2>&1; L=$?; echo "low10 rc=$L"; [ $L = 0 ] && { $PY $S/m2371/ext.py $MI $SI $O/low > $O/ext.txt 2>&1; echo "ext rc=$?"; }
      $PY $S/m2371/colony_count.py $B/base_ins:1 $B/a11:11 $MI:1 $SI:11 > $O/colony.txt 2>&1; echo "colony rc=$?"
      { $PY $S/m2371/civil.py $B/base_ins:1 $MI:1; $PY $S/m2371/civil.py $B/a11:11 $SI:11; } > $O/civil.txt 2>&1; echo "civil rc=$?"
      $PY $S/m2371/xmig.py $B/base_ins:1 $MI:1 > $O/xmigM.txt 2>&1; echo "xmigM rc=$?"; $PY $S/m2371/xmig.py $B/a11:11 $SI:11 > $O/xmigS.txt 2>&1; echo "xmigS rc=$?" ;;
esac
echo POSTDONE $K
