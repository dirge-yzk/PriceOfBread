#!/usr/bin/env bash
# (2396) 合流（波379）の腕の後の読み（m2392/post_arms.sh の写し・lines をこの回の線 c379ob の門〔c379ob/post_ob.py と read_ob.py〕へ替えた）：bash scripts/instruments/m2396/post_arms.sh lines|gate|M|S11|rec <木の sha> <M の生> <M の成績表> <S11 の生> <S11 の成績表> <出力の置き場>   基線は m2392〔keep_2392〕。gate は素の 5 種の .cost（環境変数 COSTB・木の根からの相対の道）が要る。採った後に基準を基線 m2396〔keep_2396〕へ直した。gate は線 c379ob だけの読みで、GB の 2392_M と 2392_S は基線 m2392 の畳み（線が作った。次の回は keep_2396 を畳み直す）
export PYTHONUTF8=1
K=$1; SHA=$2; MI=$3; MC=$4; SI=$5; SC=$6; O=$7; R="$(cd "$(dirname "$0")/../../.." && pwd -W)"; S=$R/scripts/instruments; B=D:/PoB_work/keep_2396; PY="python -I -X utf8"; cd "$R"
mkdir -p "$O"
case $K in
  lines) L=$O/lines; mkdir -p $L
      $PY $S/c379ob/post_ob.py $MI $L/fold_M 1,2,3,4,5,6,7,8,9,10 > $L/fold_M.log 2>&1; echo "fold M rc=$?"; $PY $S/c379ob/post_ob.py $SI $L/fold_S 11,12,13,14,15,16,17,18,19,20 > $L/fold_S.log 2>&1; echo "fold S rc=$?"
      $PY $S/m2396/seeds_in.py $B/base_ins $B/a11 $MI $SI > $L/seeds_in.txt 2>&1; echo "seeds_in rc=$?"
      $PY $S/m2396/soldier.py $B/base_ins $B/a11 $MI $SI > $L/soldier.txt 2>&1; echo "soldier rc=$?"
      $PY $S/m2396/bases4.py $MI $SI > $L/bases4.txt 2>&1; echo "bases4 rc=$?"
      $PY $S/m2396/extra.py $B/base_ins $B/a11 $MI $SI > $L/extra.txt 2>&1; echo "extra rc=$?"
      $PY $S/m2396/read_side.py $B/base_ins $B/a11 $MI $SI > $L/read_side.txt 2>&1; echo "read_side rc=$?"
      for y in "1783 1783" "1784 1799" "1800 1815" "1816 1849" "1850 1899" "1900 1949"; do $PY $S/m2396/fam.py $B/base_ins $B/a11 $MI $SI $y; done > $L/fam.txt 2>&1; echo "fam rc=$?" ;;
  gate) L=$O/lines; GB=${GB:-D:/PoB_work/c379ob_work/fold}; $PY $S/c379ob/read_ob.py $GB/2392_M,$GB/2392_S $L/fold_M,$L/fold_S "--cost=${COSTB:?COSTB}.cost,$MC.cost,$SC.cost" "--rep-base=measurements/b10_20261229_m2392_ins,measurements/b10s11_20261229_m2392_ins" "--rep-line=$MC,$SC" > $L/gate_ob.txt 2>&1; echo "gate_ob rc=$?" ;;
  M) bash $S/m2396/read_m2396.sh $MI $MC b10_20261229_m2396_ins $B/base_ins ${TAGM:-m2396M} $O/readM 1 ;;
  S11) BASENAME=m2396 bash $S/m2396/read_m2396.sh $SI $SC b10s11_20261229_m2396_ins $B/a11 ${TAGS:-m2396S} $O/readS11 11 ;;
  rec) $PY $S/m2396/gdp20.py $MI $SI > $O/gdp20.txt 2>&1; echo "gdp20 rc=$?"
      $PY $S/m2396/gdp8.py $B/base_ins $B/a11 $MI $SI > $O/gdp8.txt 2>&1; echo "gdp8 rc=$?"
      $PY $S/m2396/post.py $MI $SI > $O/post.txt 2>&1; echo "post rc=$?"
      mkdir -p $O/low; $PY $S/m2396/low10.py $MI $SI $O/low > $O/low10.txt 2>&1; L=$?; echo "low10 rc=$L"; [ $L = 0 ] && { $PY $S/m2396/ext.py $MI $SI $O/low > $O/ext.txt 2>&1; echo "ext rc=$?"; }
      $PY $S/m2396/colony_count.py $B/base_ins:1 $B/a11:11 $MI:1 $SI:11 > $O/colony.txt 2>&1; echo "colony rc=$?"
      { $PY $S/m2396/civil.py $B/base_ins:1 $MI:1; $PY $S/m2396/civil.py $B/a11:11 $SI:11; } > $O/civil.txt 2>&1; echo "civil rc=$?"
      $PY $S/m2396/xmig.py $B/base_ins:1 $MI:1 > $O/xmigM.txt 2>&1; echo "xmigM rc=$?"; $PY $S/m2396/xmig.py $B/a11:11 $SI:11 > $O/xmigS.txt 2>&1; echo "xmigS rc=$?" ;;
esac
echo POSTDONE $K
