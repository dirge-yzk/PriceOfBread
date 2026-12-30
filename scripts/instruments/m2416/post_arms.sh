#!/usr/bin/env bash
# (2416) 合流（波384）の腕の後の読み（m2412/post_arms.sh の写し・lines の数えを線 c384rep の読み手〔c384rep/read_rep.sh〕へ替え、検診の段 check を外した。20 種をそろえて 1 回）：bash scripts/instruments/m2416/post_arms.sh lines|M|S11|rec <木の sha> <M の生> <M の成績表> <S11 の生> <S11 の成績表> <出力の置き場>   回した時の基線は m2412。採った後に基準を基線 m2416 へ直した〔keep_2416・lines の read_rep は線 c384rep の物＝基準の成績表の名が m2412 のまま焼き込んである＝次の合流は必ず替える〕。lines は REPFOLD＝畳みの置き場。S11 の段は BASENAME を渡す。
export PYTHONUTF8=1
K=$1; SHA=$2; MI=$3; MC=$4; SI=$5; SC=$6; O=$7; R="$(cd "$(dirname "$0")/../../.." && pwd -W)"; S=$R/scripts/instruments; B=D:/PoB_work/keep_2416; PY="python -I -X utf8"; cd "$R"
mkdir -p "$O"
case $K in
  lines) L=$O/lines; mkdir -p $L; BASE=$B bash $S/c384rep/read_rep.sh $MI $SI $MC $SC ${REPFOLD:?畳みの置き場} $L/read_rep.txt; echo "read_rep rc=$?（1＝線に当たった・2＝決められない・3＝訳を読む・0＝当たらない）"
      $PY $S/m2416/bases4.py $MI $SI > $L/bases4.txt 2>&1; echo "bases4 rc=$?"
      $PY $S/m2416/extra.py $B/base_ins $B/a11 $MI $SI > $L/extra.txt 2>&1; echo "extra rc=$?"
      $PY $S/m2416/read_side.py $B/base_ins $B/a11 $MI $SI > $L/read_side.txt 2>&1; echo "read_side rc=$?"
      for y in "1783 1783" "1784 1799" "1800 1815" "1816 1849" "1850 1899" "1900 1949"; do $PY $S/m2416/fam.py $B/base_ins $B/a11 $MI $SI $y; done > $L/fam.txt 2>&1; echo "fam rc=$?" ;;
  M) bash $S/m2416/read_m2416.sh $MI $MC b10_20261230_m2416_ins $B/base_ins ${TAGM:-m2416M} $O/readM 1 ;;
  S11) BASENAME=${BASENAME:?新しい基線の名} bash $S/m2416/read_m2416.sh $SI $SC b10s11_20261230_m2416_ins $B/a11 ${TAGS:-m2416S} $O/readS11 11 ;;
  rec) $PY $S/m2416/gdp20.py $MI $SI > $O/gdp20.txt 2>&1; echo "gdp20 rc=$?"
      $PY $S/m2416/gdp8.py $B/base_ins $B/a11 $MI $SI > $O/gdp8.txt 2>&1; echo "gdp8 rc=$?"
      $PY $S/m2416/post.py $MI $SI > $O/post.txt 2>&1; echo "post rc=$?"
      mkdir -p $O/low; $PY $S/m2416/low10.py $MI $SI $O/low > $O/low10.txt 2>&1; L=$?; echo "low10 rc=$L"; [ $L = 0 ] && { $PY $S/m2416/ext.py $MI $SI $O/low > $O/ext.txt 2>&1; echo "ext rc=$?"; }
      $PY $S/m2416/colony_count.py $B/base_ins:1 $B/a11:11 $MI:1 $SI:11 > $O/colony.txt 2>&1; echo "colony rc=$?"
      { $PY $S/m2416/civil.py $B/base_ins:1 $MI:1; $PY $S/m2416/civil.py $B/a11:11 $SI:11; } > $O/civil.txt 2>&1; echo "civil rc=$?"
      $PY $S/m2416/xmig.py $B/base_ins:1 $MI:1 > $O/xmigM.txt 2>&1; echo "xmigM rc=$?"; $PY $S/m2416/xmig.py $B/a11:11 $SI:11 > $O/xmigS.txt 2>&1; echo "xmigS rc=$?" ;;
esac
echo POSTDONE $K
