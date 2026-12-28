#!/usr/bin/env bash
# (2381) 合流（波375）の腕の後の読み（m2376/post_arms.sh の写し・lines をこの回の線 c375ao と c375lf へ替えた。採った後に基準を基線 m2381〔keep_2381〕へ直した）。
# (2376) 合流（波374）の腕の後の読みを 1 回で回す（m2371/post_arms.sh の写し・lines をこの回の線 c374lc と c374rs へ替えた。採った後に基準を基線 m2376〔keep_2376〕へ直した）：bash scripts/instruments/m2376/post_arms.sh lines|M|S11|rec|check <木の sha 40 桁> <M の生> <M の成績表> <S11 の生> <S11 の成績表> <出力の置き場>
#   lines は線 c374lc（pop9・read_med）と c374rs（read_rate・read_hot）の読み＝次の回は線の読みを替える。
export PYTHONUTF8=1
K=$1; SHA=$2; MI=$3; MC=$4; SI=$5; SC=$6; O=$7; R="$(cd "$(dirname "$0")/../../.." && pwd -W)"; S=$R/scripts/instruments; B=D:/PoB_work/keep_2381; PY="python -I -X utf8"; cd "$R"
mkdir -p "$O"
case $K in
  lines) L=$O/lines; mkdir -p $L
      { for a in "$MI 1 10" "$SI 11 20"; do $PY $S/c373ao/read_ao.py $a new; done; } > $L/read_ao.txt 2>&1; echo "read_ao rc=$?"
      $PY $S/m2381/read_lf.py $B/base_ins $B/a11 $MI $SI > $L/read_lf.txt 2>&1; echo "read_lf rc=$?"
      $PY $S/m2381/read_navy.py $B/base_ins $B/a11 $MI $SI > $L/read_navy.txt 2>&1; echo "read_navy rc=$?"
      $PY $S/m2381/bases4.py $MI $SI > $L/bases4.txt 2>&1; echo "bases4 rc=$?"
      $PY $S/m2381/extra.py $B/base_ins $B/a11 $MI $SI > $L/extra.txt 2>&1; echo "extra rc=$?"
      for y in "1784 1799" "1800 1815" "1816 1849" "1850 1899" "1900 1949"; do $PY $S/m2381/fam.py $B/base_ins $B/a11 $MI $SI $y; done > $L/fam.txt 2>&1; echo "fam rc=$?" ;;
  check) $PY $S/c335zk/checkup.py $MC $MI > $O/checkup_M.txt 2>&1; echo "checkup M rc=$?"; $PY $S/c335zk/checkup.py $SC $SI > $O/checkup_S11.txt 2>&1; echo "checkup S11 rc=$?"
      $PY $S/m2212/std78.py $MI 1 10 > $O/std78_M.txt 2>&1; echo "std78 M rc=$?"; $PY $S/m2212/std78.py $SI 11 10 > $O/std78_S11.txt 2>&1; echo "std78 S11 rc=$?"
      $PY $S/m2212/std78.py $B/base_ins 1 10 > $O/std78_baseM.txt 2>&1; $PY $S/m2212/std78.py $B/a11 11 10 > $O/std78_baseS11.txt 2>&1; echo "std78 base rc=$?" ;;
  M) bash $S/m2381/read_m2381.sh $MI $MC b10_20261229_m2381_ins $B/base_ins ${TAGM:-m2381M} $O/readM 1 ;;
  S11) BASENAME=m2381 bash $S/m2381/read_m2381.sh $SI $SC b10s11_20261229_m2381_ins $B/a11 ${TAGS:-m2381S} $O/readS11 11 ;;
  rec) $PY $S/m2381/gdp20.py $MI $SI > $O/gdp20.txt 2>&1; echo "gdp20 rc=$?"
      $PY $S/m2381/gdp8.py $B/base_ins $B/a11 $MI $SI > $O/gdp8.txt 2>&1; echo "gdp8 rc=$?"
      $PY $S/m2381/post.py $MI $SI > $O/post.txt 2>&1; echo "post rc=$?"
      mkdir -p $O/low; $PY $S/m2381/low10.py $MI $SI $O/low > $O/low10.txt 2>&1; L=$?; echo "low10 rc=$L"; [ $L = 0 ] && { $PY $S/m2381/ext.py $MI $SI $O/low > $O/ext.txt 2>&1; echo "ext rc=$?"; }
      $PY $S/m2381/colony_count.py $B/base_ins:1 $B/a11:11 $MI:1 $SI:11 > $O/colony.txt 2>&1; echo "colony rc=$?"
      { $PY $S/m2381/civil.py $B/base_ins:1 $MI:1; $PY $S/m2381/civil.py $B/a11:11 $SI:11; } > $O/civil.txt 2>&1; echo "civil rc=$?"
      $PY $S/m2381/xmig.py $B/base_ins:1 $MI:1 > $O/xmigM.txt 2>&1; echo "xmigM rc=$?"; $PY $S/m2381/xmig.py $B/a11:11 $SI:11 > $O/xmigS.txt 2>&1; echo "xmigS rc=$?" ;;
esac
echo POSTDONE $K
