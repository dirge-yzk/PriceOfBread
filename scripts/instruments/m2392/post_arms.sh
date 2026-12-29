#!/usr/bin/env bash
# (2392) 合流（波378・検診の回）の腕の後の読み（m2388/post_arms.sh の写し・lines をこの回の線 c378wb の門〔c378wb/gate_wb.py〕と記録の足し〔m2392/wb_rec.py〕へ替えた）：bash scripts/instruments/m2392/post_arms.sh lines|check|M|S11|rec <木の sha> <M の生> <M の成績表> <S11 の生> <S11 の成績表> <出力の置き場>   採った後に基準を基線 m2392〔keep_2392〕へ直した。gate_wb と wb_rec は線 c378wb だけの読みで、GB の g2388 は基線 m2388 の畳み（線が作った。次の回は keep_2392 を畳み直す）。gate_wb の --rep は木の根からの相対の道で渡す
export PYTHONUTF8=1
K=$1; SHA=$2; MI=$3; MC=$4; SI=$5; SC=$6; O=$7; R="$(cd "$(dirname "$0")/../../.." && pwd -W)"; S=$R/scripts/instruments; B=D:/PoB_work/keep_2392; PY="python -I -X utf8"; cd "$R"
mkdir -p "$O"
case $K in
  lines) L=$O/lines; mkdir -p $L
      GB=${GB:-D:/PoB_work/c378wb_work}; $PY $S/c378wb/gate_wb.py fold $MI 1 10 $L/fold_M.json > $L/fold_M.log 2>&1; echo "fold M rc=$?"; $PY $S/c378wb/gate_wb.py fold $SI 11 20 $L/fold_S.json > $L/fold_S.log 2>&1; echo "fold S rc=$?"
      $PY $S/c378wb/gate_wb.py read $GB/g2388_M.json $L/fold_M.json --rep=measurements/b10_20261229_m2388_ins,$MC > $L/gate_wb_M.txt 2>&1; echo "gate_wb M rc=$?"
      $PY $S/c378wb/gate_wb.py read $GB/g2388_S.json $L/fold_S.json --rep=measurements/b10s11_20261229_m2388_ins,$SC > $L/gate_wb_S.txt 2>&1; echo "gate_wb S rc=$?"
      $PY $S/m2392/wb_rec.py $GB/g2388_M.json $GB/g2388_S.json $L/fold_M.json $L/fold_S.json > $L/wb_rec.txt 2>&1; echo "wb_rec rc=$?"
      $PY $S/m2392/seeds_in.py $B/base_ins $B/a11 $MI $SI > $L/seeds_in.txt 2>&1; echo "seeds_in rc=$?"
      $PY $S/m2392/soldier.py $B/base_ins $B/a11 $MI $SI > $L/soldier.txt 2>&1; echo "soldier rc=$?"
      $PY $S/m2392/bases4.py $MI $SI > $L/bases4.txt 2>&1; echo "bases4 rc=$?"
      $PY $S/m2392/extra.py $B/base_ins $B/a11 $MI $SI > $L/extra.txt 2>&1; echo "extra rc=$?"
      $PY $S/m2392/read_side.py $B/base_ins $B/a11 $MI $SI > $L/read_side.txt 2>&1; echo "read_side rc=$?"
      for y in "1783 1783" "1784 1799" "1800 1815" "1816 1849" "1850 1899" "1900 1949"; do $PY $S/m2392/fam.py $B/base_ins $B/a11 $MI $SI $y; done > $L/fam.txt 2>&1; echo "fam rc=$?" ;;
  check) $PY $S/c335zk/checkup.py $MC $MI > $O/checkup_M.txt 2>&1; echo "checkup M rc=$?"; $PY $S/c335zk/checkup.py $SC $SI > $O/checkup_S11.txt 2>&1; echo "checkup S11 rc=$?"
      $PY $S/m2212/std78.py $MI 1 10 > $O/std78_M.txt 2>&1; echo "std78 M rc=$?"; $PY $S/m2212/std78.py $SI 11 10 > $O/std78_S11.txt 2>&1; echo "std78 S11 rc=$?"
      $PY $S/m2212/std78.py $B/base_ins 1 10 > $O/std78_baseM.txt 2>&1; $PY $S/m2212/std78.py $B/a11 11 10 > $O/std78_baseS11.txt 2>&1; echo "std78 base rc=$?" ;;
  M) bash $S/m2392/read_m2392.sh $MI $MC b10_20261229_m2392_ins $B/base_ins ${TAGM:-m2392M} $O/readM 1 ;;
  S11) BASENAME=m2392 bash $S/m2392/read_m2392.sh $SI $SC b10s11_20261229_m2392_ins $B/a11 ${TAGS:-m2392S} $O/readS11 11 ;;
  rec) $PY $S/m2392/gdp20.py $MI $SI > $O/gdp20.txt 2>&1; echo "gdp20 rc=$?"
      $PY $S/m2392/gdp8.py $B/base_ins $B/a11 $MI $SI > $O/gdp8.txt 2>&1; echo "gdp8 rc=$?"
      $PY $S/m2392/post.py $MI $SI > $O/post.txt 2>&1; echo "post rc=$?"
      mkdir -p $O/low; $PY $S/m2392/low10.py $MI $SI $O/low > $O/low10.txt 2>&1; L=$?; echo "low10 rc=$L"; [ $L = 0 ] && { $PY $S/m2392/ext.py $MI $SI $O/low > $O/ext.txt 2>&1; echo "ext rc=$?"; }
      $PY $S/m2392/colony_count.py $B/base_ins:1 $B/a11:11 $MI:1 $SI:11 > $O/colony.txt 2>&1; echo "colony rc=$?"
      { $PY $S/m2392/civil.py $B/base_ins:1 $MI:1; $PY $S/m2392/civil.py $B/a11:11 $SI:11; } > $O/civil.txt 2>&1; echo "civil rc=$?"
      $PY $S/m2392/xmig.py $B/base_ins:1 $MI:1 > $O/xmigM.txt 2>&1; echo "xmigM rc=$?"; $PY $S/m2392/xmig.py $B/a11:11 $SI:11 > $O/xmigS.txt 2>&1; echo "xmigS rc=$?" ;;
esac
echo POSTDONE $K
