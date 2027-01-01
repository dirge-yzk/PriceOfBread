#!/usr/bin/env bash
# (2429) 合流（波387）の腕の後の読み（m2424/post_arms.sh の写し・lines の数えを、この波の挙動の線 c387lr〔c387lr/base_lr.py〕と c387oh〔c387oh/read_con.py〕の読み手と m2429/wave387.py へ替えた）：
#   bash scripts/instruments/m2429/post_arms.sh lines|M|S11|rec <木の sha> <M の生> <M の成績表> <S11 の生> <S11 の成績表> <出力の置き場>   回した時の基線は m2424。lines は 20 種をそろえて 1 回。読むだけ。
export PYTHONUTF8=1
K=$1; SHA=$2; MI=$3; MC=$4; SI=$5; SC=$6; O=$7; R="$(cd "$(dirname "$0")/../../.." && pwd -W)"; S=$R/scripts/instruments; T=$S/m2429; B=D:/PoB_work/keep_2429; PY="python -I -X utf8"; cd "$R"
mkdir -p "$O"
case $K in
  lines) L=$O/lines; mkdir -p $L
      $PY $S/c387oh/read_con.py $B/base_ins:1-10 $MI:1-10 > $L/con_M.txt 2>&1; echo "con_M rc=$?"
      $PY $S/c387oh/read_con.py $B/a11:11-20 $SI:11-20 > $L/con_S11.txt 2>&1; echo "con_S11 rc=$?"
      $PY $S/c387lr/base_lr.py $MI > $L/lr_M.txt 2>&1; echo "lr_M rc=$?"
      $PY $S/c387lr/base_lr.py $SI 11 12 13 14 15 16 17 18 19 20 > $L/lr_S11.txt 2>&1; echo "lr_S11 rc=$?"
      $PY $S/c387lr/base_lr.py $B/base_ins > $L/lr_M_base.txt 2>&1; echo "lr_M_base rc=$?"
      $PY $S/c387lr/base_lr.py $B/a11 11 12 13 14 15 16 17 18 19 20 > $L/lr_S11_base.txt 2>&1; echo "lr_S11_base rc=$?"
      $PY $T/wave387.py $B/base_ins $B/a11 $MI $SI > $L/wave387.txt 2>&1; echo "wave387 rc=$?"
      $PY $T/bases4.py $MI $SI > $L/bases4.txt 2>&1; echo "bases4 rc=$?"
      $PY $T/extra.py $B/base_ins $B/a11 $MI $SI > $L/extra.txt 2>&1; echo "extra rc=$?"
      $PY $T/read_side.py $B/base_ins $B/a11 $MI $SI > $L/read_side.txt 2>&1; echo "read_side rc=$?"
      for y in "1783 1783" "1784 1799" "1800 1815" "1816 1849" "1850 1899" "1900 1949"; do $PY $T/fam.py $B/base_ins $B/a11 $MI $SI $y; done > $L/fam.txt 2>&1; echo "fam rc=$?" ;;
  M) bash $T/read_m2429.sh $MI $MC b10_20270101_m2429_ins $B/base_ins ${TAGM:-m2429M} $O/readM 1 ;;
  S11) BASENAME=${BASENAME:?新しい基線の名} bash $T/read_m2429.sh $SI $SC b10s11_20270101_m2429_ins $B/a11 ${TAGS:-m2429S} $O/readS11 11 ;;
  rec) $PY $T/gdp20.py $MI $SI > $O/gdp20.txt 2>&1; echo "gdp20 rc=$?"
      $PY $T/gdp8.py $B/base_ins $B/a11 $MI $SI > $O/gdp8.txt 2>&1; echo "gdp8 rc=$?"
      $PY $T/post.py $MI $SI > $O/post.txt 2>&1; echo "post rc=$?"
      mkdir -p $O/low; $PY $T/low10.py $MI $SI $O/low > $O/low10.txt 2>&1; L=$?; echo "low10 rc=$L"; [ $L = 0 ] && { $PY $T/ext.py $MI $SI $O/low > $O/ext.txt 2>&1; echo "ext rc=$?"; }
      $PY $T/colony_count.py $B/base_ins:1 $B/a11:11 $MI:1 $SI:11 > $O/colony.txt 2>&1; echo "colony rc=$?"
      { $PY $T/civil.py $B/base_ins:1 $MI:1; $PY $T/civil.py $B/a11:11 $SI:11; } > $O/civil.txt 2>&1; echo "civil rc=$?"
      $PY $T/xmig.py $B/base_ins:1 $MI:1 > $O/xmigM.txt 2>&1; echo "xmigM rc=$?"; $PY $T/xmig.py $B/a11:11 $SI:11 > $O/xmigS.txt 2>&1; echo "xmigS rc=$?" ;;
esac
echo POSTDONE $K
