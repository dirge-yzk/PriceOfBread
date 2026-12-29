#!/usr/bin/env bash
# (2405) 合流（波381）の腕の後の読み（m2400/post_arms.sh の写し・lines を線 c381cx の数え〔c381cx/base_read.py〕へ替え、前の線の段 gate_sh・seeds_in・soldier を外した）：bash scripts/instruments/m2405/post_arms.sh lines|M|S11|rec <木の sha> <M の生> <M の成績表> <S11 の生> <S11 の成績表> <出力の置き場>   回した時の基線は m2400。採った後に基準を基線 m2405 へ直した〔keep_2405・lines の base_read は線 c381cx の物＝次の合流は替える〕。S11 の BASENAME は新しい基線の名を渡す〔回した時は m2400 のままで、statkit の表の名を後で直した〕。S11 の生のフォルダは out_<腕>_10_s11/ins
export PYTHONUTF8=1
K=$1; SHA=$2; MI=$3; MC=$4; SI=$5; SC=$6; O=$7; R="$(cd "$(dirname "$0")/../../.." && pwd -W)"; S=$R/scripts/instruments; B=D:/PoB_work/keep_2405; PY="python -I -X utf8"; cd "$R"
mkdir -p "$O"
case $K in
  linesM) L=$O/lines; mkdir -p $L; $PY $S/c381cx/base_read.py $MI 1 10 > $L/base_read_M.txt 2>&1; echo "base_read M rc=$?" ;;
  linesS) L=$O/lines; mkdir -p $L; $PY $S/c381cx/base_read.py $SI 11 20 > $L/base_read_S11.txt 2>&1; echo "base_read S11 rc=$?"
      $PY $S/m2405/bases4.py $MI $SI > $L/bases4.txt 2>&1; echo "bases4 rc=$?"
      $PY $S/m2405/extra.py $B/base_ins $B/a11 $MI $SI > $L/extra.txt 2>&1; echo "extra rc=$?"
      $PY $S/m2405/read_side.py $B/base_ins $B/a11 $MI $SI > $L/read_side.txt 2>&1; echo "read_side rc=$?"
      for y in "1783 1783" "1784 1799" "1800 1815" "1816 1849" "1850 1899" "1900 1949"; do $PY $S/m2405/fam.py $B/base_ins $B/a11 $MI $SI $y; done > $L/fam.txt 2>&1; echo "fam rc=$?" ;;
  M) bash $S/m2405/read_m2405.sh $MI $MC b10_20261230_m2405_ins $B/base_ins ${TAGM:-m2405M} $O/readM 1 ;;
  S11) BASENAME=${BASENAME:?新しい基線の名} bash $S/m2405/read_m2405.sh $SI $SC b10s11_20261230_m2405_ins $B/a11 ${TAGS:-m2405S} $O/readS11 11 ;;
  rec) $PY $S/m2405/gdp20.py $MI $SI > $O/gdp20.txt 2>&1; echo "gdp20 rc=$?"
      $PY $S/m2405/gdp8.py $B/base_ins $B/a11 $MI $SI > $O/gdp8.txt 2>&1; echo "gdp8 rc=$?"
      $PY $S/m2405/post.py $MI $SI > $O/post.txt 2>&1; echo "post rc=$?"
      mkdir -p $O/low; $PY $S/m2405/low10.py $MI $SI $O/low > $O/low10.txt 2>&1; L=$?; echo "low10 rc=$L"; [ $L = 0 ] && { $PY $S/m2405/ext.py $MI $SI $O/low > $O/ext.txt 2>&1; echo "ext rc=$?"; }
      $PY $S/m2405/colony_count.py $B/base_ins:1 $B/a11:11 $MI:1 $SI:11 > $O/colony.txt 2>&1; echo "colony rc=$?"
      { $PY $S/m2405/civil.py $B/base_ins:1 $MI:1; $PY $S/m2405/civil.py $B/a11:11 $SI:11; } > $O/civil.txt 2>&1; echo "civil rc=$?"
      $PY $S/m2405/xmig.py $B/base_ins:1 $MI:1 > $O/xmigM.txt 2>&1; echo "xmigM rc=$?"; $PY $S/m2405/xmig.py $B/a11:11 $SI:11 > $O/xmigS.txt 2>&1; echo "xmigS rc=$?" ;;
esac
echo POSTDONE $K
