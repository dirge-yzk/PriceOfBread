#!/usr/bin/env bash
# (2388) 合流（波377）の腕の後の読み（m2384/post_arms.sh の写し・gate を外し、lines をこの回の線 c377hc の読みへ替えた。採った後に基準を基線 m2388〔keep_2388〕へ直した。read_hc.py は線 c377hc だけの物で、紙の値は基線 m2384 の物）：bash scripts/instruments/m2388/post_arms.sh hcM|lines|M|S11|rec|check <木の sha> <M の生> <M の成績表> <S11 の生> <S11 の成績表> <出力の置き場>
export PYTHONUTF8=1
K=$1; SHA=$2; MI=$3; MC=$4; SI=$5; SC=$6; O=$7; R="$(cd "$(dirname "$0")/../../.." && pwd -W)"; S=$R/scripts/instruments; B=D:/PoB_work/keep_2388; PY="python -I -X utf8"; cd "$R"
mkdir -p "$O"
case $K in
  lines) L=$O/lines; mkdir -p $L
      $PY $S/c377hc/read_hc.py $B/base_ins $B/a11 $MI $SI > $L/read_hc.txt 2>&1; echo "read_hc rc=$?"
      $PY $S/m2388/seeds_in.py $B/base_ins $B/a11 $MI $SI > $L/seeds_in.txt 2>&1; echo "seeds_in rc=$?"
      $PY $S/m2376/read_med.py $B/base_ins $B/a11 $MI $SI > $L/read_med.txt 2>&1; echo "read_med rc=$?"
      $PY $S/m2388/soldier.py $B/base_ins $B/a11 $MI $SI > $L/soldier.txt 2>&1; echo "soldier rc=$?"
      $PY $S/m2388/bases4.py $MI $SI > $L/bases4.txt 2>&1; echo "bases4 rc=$?"
      $PY $S/m2388/extra.py $B/base_ins $B/a11 $MI $SI > $L/extra.txt 2>&1; echo "extra rc=$?"
      $PY $S/m2388/read_side.py $B/base_ins $B/a11 $MI $SI > $L/read_side.txt 2>&1; echo "read_side rc=$?"
      for y in "1783 1783" "1784 1799" "1800 1815" "1816 1849" "1850 1899" "1900 1949"; do $PY $S/m2388/fam.py $B/base_ins $B/a11 $MI $SI $y; done > $L/fam.txt 2>&1; echo "fam rc=$?" ;;
  check) $PY $S/c335zk/checkup.py $MC $MI > $O/checkup_M.txt 2>&1; echo "checkup M rc=$?"; $PY $S/c335zk/checkup.py $SC $SI > $O/checkup_S11.txt 2>&1; echo "checkup S11 rc=$?"
      $PY $S/m2212/std78.py $MI 1 10 > $O/std78_M.txt 2>&1; echo "std78 M rc=$?"; $PY $S/m2212/std78.py $SI 11 10 > $O/std78_S11.txt 2>&1; echo "std78 S11 rc=$?"
      $PY $S/m2212/std78.py $B/base_ins 1 10 > $O/std78_baseM.txt 2>&1; $PY $S/m2212/std78.py $B/a11 11 10 > $O/std78_baseS11.txt 2>&1; echo "std78 base rc=$?" ;;
  M) bash $S/m2388/read_m2388.sh $MI $MC b10_20261229_m2388_ins $B/base_ins ${TAGM:-m2388M} $O/readM 1 ;;
  S11) BASENAME=m2388 bash $S/m2388/read_m2388.sh $SI $SC b10s11_20261229_m2388_ins $B/a11 ${TAGS:-m2388S} $O/readS11 11 ;;
  rec) $PY $S/m2388/gdp20.py $MI $SI > $O/gdp20.txt 2>&1; echo "gdp20 rc=$?"
      $PY $S/m2388/gdp8.py $B/base_ins $B/a11 $MI $SI > $O/gdp8.txt 2>&1; echo "gdp8 rc=$?"
      $PY $S/m2388/post.py $MI $SI > $O/post.txt 2>&1; echo "post rc=$?"
      mkdir -p $O/low; $PY $S/m2388/low10.py $MI $SI $O/low > $O/low10.txt 2>&1; L=$?; echo "low10 rc=$L"; [ $L = 0 ] && { $PY $S/m2388/ext.py $MI $SI $O/low > $O/ext.txt 2>&1; echo "ext rc=$?"; }
      $PY $S/m2388/colony_count.py $B/base_ins:1 $B/a11:11 $MI:1 $SI:11 > $O/colony.txt 2>&1; echo "colony rc=$?"
      { $PY $S/m2388/civil.py $B/base_ins:1 $MI:1; $PY $S/m2388/civil.py $B/a11:11 $SI:11; } > $O/civil.txt 2>&1; echo "civil rc=$?"
      $PY $S/m2388/xmig.py $B/base_ins:1 $MI:1 > $O/xmigM.txt 2>&1; echo "xmigM rc=$?"; $PY $S/m2388/xmig.py $B/a11:11 $SI:11 > $O/xmigS.txt 2>&1; echo "xmigS rc=$?" ;;
esac
echo POSTDONE $K
