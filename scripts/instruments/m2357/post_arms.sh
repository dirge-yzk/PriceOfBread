#!/usr/bin/env bash
# (2357) 合流（波370）の腕の後の読みを 1 回で回す：bash scripts/instruments/m2357/post_arms.sh lines|gate|M|S11|rec <木の sha> <M の生> <M の成績表> <S11 の生> <S11 の成績表> <出力の置き場>
#   gate <生>＝線 hl の世界の門 M1・M2 だけ（M の生が出たらすぐ）・lines＝2 本の線の読み（M と S11 が揃ってから）・M と S11＝read_m2357.sh・rec＝記録の読み。基線は m2357（keep_2357）。
export PYTHONUTF8=1
K=$1; SHA=$2; MI=$3; MC=$4; SI=$5; SC=$6; O=$7; R="$(cd "$(dirname "$0")/../../.." && pwd -W)"; S=$R/scripts/instruments; B=D:/PoB_work/keep_2357; PY="python -I -X utf8"; cd "$R"
[ "$K" = gate ] || mkdir -p "$O"
case $K in
  gate) $PY $S/c367hl/read_hl.py gate "$2"; echo "hl_gate rc=$?" ;;
  lines) L=$O/lines; mkdir -p $L
      $PY $S/c367hl/read_hl.py gate $MI > $L/hl_gate_M.txt 2>&1; echo "hl_gate_M rc=$?"; $PY $S/c367hl/read_hl.py gate $SI > $L/hl_gate_S11.txt 2>&1; echo "hl_gate_S11 rc=$?"
      $PY $S/c367hl/read_hl.py wage9 $B/base_ins $B/a11 $MI $SI > $L/hl_wage9.txt 2>&1; echo "wage9 rc=$?"
      $PY $S/c367hl/read_hl.py wage $B/base_ins $MI > $L/hl_wage_M.txt 2>&1; echo "wage_M rc=$?"; $PY $S/c367hl/read_hl.py wage $B/a11 $SI > $L/hl_wage_S11.txt 2>&1; echo "wage_S11 rc=$?"
      $PY $S/c370hl/hunger_hl.py $B/base_ins $B/a11 $MI $SI > $L/hl_hunger.txt 2>&1; echo "hunger rc=$?"
      $PY $S/c370pw/read_pw.py $MI $SI > $L/pw_read.txt 2>&1; echo "read_pw rc=$?"
      $PY $S/m2357/extra.py $B/base_ins $B/a11 $MI $SI > $L/extra.txt 2>&1; echo "extra rc=$?" ;;
  M) bash $S/m2357/read_m2357.sh $MI $MC b10_20261228_m2357_ins $B/base_ins ${TAGM:-m2357M} $O/readM 1 ;;
  S11) BASENAME=m2357 bash $S/m2357/read_m2357.sh $SI $SC b10s11_20261228_m2357_ins $B/a11 ${TAGS:-m2357S} $O/readS11 11 ;;
  rec) $PY $S/m2357/gdp20.py $MI $SI > $O/gdp20.txt 2>&1; echo "gdp20 rc=$?"
      $PY $S/m2357/gdp8.py $B/base_ins $B/a11 $MI $SI > $O/gdp8.txt 2>&1; echo "gdp8 rc=$?"
      $PY $S/m2357/post.py $MI $SI > $O/post.txt 2>&1; echo "post rc=$?"
      mkdir -p $O/low; $PY $S/m2357/low10.py $MI $SI $O/low > $O/low10.txt 2>&1; L=$?; echo "low10 rc=$L"; [ $L = 0 ] && { $PY $S/m2357/ext.py $MI $SI $O/low > $O/ext.txt 2>&1; echo "ext rc=$?"; }
      $PY $S/m2357/colony_count.py $B/base_ins:1 $B/a11:11 $MI:1 $SI:11 > $O/colony.txt 2>&1; echo "colony rc=$?"
      { $PY $S/m2357/civil.py $B/base_ins:1 $MI:1; $PY $S/m2357/civil.py $B/a11:11 $SI:11; } > $O/civil.txt 2>&1; echo "civil rc=$?"
      $PY $S/m2357/xmig.py $B/base_ins:1 $MI:1 > $O/xmigM.txt 2>&1; echo "xmigM rc=$?"; $PY $S/m2357/xmig.py $B/a11:11 $SI:11 > $O/xmigS.txt 2>&1; echo "xmigS rc=$?" ;;
esac
echo POSTDONE $K
