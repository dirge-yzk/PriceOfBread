#!/usr/bin/env bash
# (2384) 合流（波376）の腕の後の読み（m2381/post_arms.sh の写し・lines をこの回の線 c376hg へ替えた。採った後に基準を基線 m2384〔keep_2384〕へ直した。gate は線 c376hg の門の台本＝この回だけの物で、基準は measurements/m2382_20261229_base_*_hg.tsv〔基線 m2381〕のまま）：bash scripts/instruments/m2384/post_arms.sh gate|lines|M|S11|rec|check <木の sha> <M の生> <M の成績表> <S11 の生> <S11 の成績表> <出力の置き場>
export PYTHONUTF8=1
K=$1; SHA=$2; MI=$3; MC=$4; SI=$5; SC=$6; O=$7; R="$(cd "$(dirname "$0")/../../.." && pwd -W)"; S=$R/scripts/instruments; B=D:/PoB_work/keep_2384; PY="python -I -X utf8"; cd "$R"
mkdir -p "$O"
case $K in
  gateM) mkdir -p $O/lines; $PY $S/c376hg/read_hg.py ext $MI $O/lines/arm_m_hg.tsv; echo "ext M rc=$?" ;;
  gate) mkdir -p $O/lines; [ -s $O/lines/arm_m_hg.tsv ] || $PY $S/c376hg/read_hg.py ext $MI $O/lines/arm_m_hg.tsv; $PY $S/c376hg/read_hg.py ext $SI $O/lines/arm_s_hg.tsv; echo "ext rc=$?"
      $PY $S/c376hg/read_hg.py cmp $R/measurements/m2382_20261229_base_m_hg.tsv $R/measurements/m2382_20261229_base_s_hg.tsv $O/lines/arm_m_hg.tsv $O/lines/arm_s_hg.tsv > $O/lines/read_hg.txt 2>&1; echo "read_hg cmp rc=$?" ;;
  lines) L=$O/lines; mkdir -p $L
      $PY $S/m2384/town.py $B/base_ins $B/a11 $MI $SI > $L/town.txt 2>&1; echo "town rc=$?"
      $PY $S/m2384/bases4.py $MI $SI > $L/bases4.txt 2>&1; echo "bases4 rc=$?"
      $PY $S/m2384/extra.py $B/base_ins $B/a11 $MI $SI > $L/extra.txt 2>&1; echo "extra rc=$?"
      $PY $S/m2384/read_side.py $B/base_ins $B/a11 $MI $SI > $L/read_side.txt 2>&1; echo "read_side rc=$?"
      for y in "1783 1783" "1784 1799" "1800 1815" "1816 1849" "1850 1899" "1900 1949"; do $PY $S/m2384/fam.py $B/base_ins $B/a11 $MI $SI $y; done > $L/fam.txt 2>&1; echo "fam rc=$?" ;;
  check) $PY $S/c335zk/checkup.py $MC $MI > $O/checkup_M.txt 2>&1; echo "checkup M rc=$?"; $PY $S/c335zk/checkup.py $SC $SI > $O/checkup_S11.txt 2>&1; echo "checkup S11 rc=$?"
      $PY $S/m2212/std78.py $MI 1 10 > $O/std78_M.txt 2>&1; echo "std78 M rc=$?"; $PY $S/m2212/std78.py $SI 11 10 > $O/std78_S11.txt 2>&1; echo "std78 S11 rc=$?"
      $PY $S/m2212/std78.py $B/base_ins 1 10 > $O/std78_baseM.txt 2>&1; $PY $S/m2212/std78.py $B/a11 11 10 > $O/std78_baseS11.txt 2>&1; echo "std78 base rc=$?" ;;
  M) bash $S/m2384/read_m2384.sh $MI $MC b10_20261229_m2384_ins $B/base_ins ${TAGM:-m2384M} $O/readM 1 ;;
  S11) BASENAME=m2384 bash $S/m2384/read_m2384.sh $SI $SC b10s11_20261229_m2384_ins $B/a11 ${TAGS:-m2384S} $O/readS11 11 ;;
  rec) $PY $S/m2384/gdp20.py $MI $SI > $O/gdp20.txt 2>&1; echo "gdp20 rc=$?"
      $PY $S/m2384/gdp8.py $B/base_ins $B/a11 $MI $SI > $O/gdp8.txt 2>&1; echo "gdp8 rc=$?"
      $PY $S/m2384/post.py $MI $SI > $O/post.txt 2>&1; echo "post rc=$?"
      mkdir -p $O/low; $PY $S/m2384/low10.py $MI $SI $O/low > $O/low10.txt 2>&1; L=$?; echo "low10 rc=$L"; [ $L = 0 ] && { $PY $S/m2384/ext.py $MI $SI $O/low > $O/ext.txt 2>&1; echo "ext rc=$?"; }
      $PY $S/m2384/colony_count.py $B/base_ins:1 $B/a11:11 $MI:1 $SI:11 > $O/colony.txt 2>&1; echo "colony rc=$?"
      { $PY $S/m2384/civil.py $B/base_ins:1 $MI:1; $PY $S/m2384/civil.py $B/a11:11 $SI:11; } > $O/civil.txt 2>&1; echo "civil rc=$?"
      $PY $S/m2384/xmig.py $B/base_ins:1 $MI:1 > $O/xmigM.txt 2>&1; echo "xmigM rc=$?"; $PY $S/m2384/xmig.py $B/a11:11 $SI:11 > $O/xmigS.txt 2>&1; echo "xmigS rc=$?" ;;
esac
echo POSTDONE $K
