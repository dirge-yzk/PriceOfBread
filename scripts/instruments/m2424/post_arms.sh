#!/usr/bin/env bash
# (2424) 合流（波386）の腕の後の読み（m2420/post_arms.sh の写し・lines の数えを線 c386ger の読み手〔c386ger/read_ger.sh〕へ替えた。20 種をそろえて 1 回）：bash scripts/instruments/m2424/post_arms.sh lines|M|S11|rec <木の sha> <M の生> <M の成績表> <S11 の生> <S11 の成績表> <出力の置き場>   回した時の基線は m2420。採った後に基準を基線 m2424 へ直した〔keep_2424・lines の read_ger は線 c386ger の物＝基線の生（BASEKEEP の既定 keep_2420）と成績表の名が m2420 のまま焼き込んである＝次の合流は必ず替える〕。S11 の段は BASENAME を渡す。
export PYTHONUTF8=1
K=$1; SHA=$2; MI=$3; MC=$4; SI=$5; SC=$6; O=$7; R="$(cd "$(dirname "$0")/../../.." && pwd -W)"; S=$R/scripts/instruments; B=D:/PoB_work/keep_2424; PY="python -I -X utf8"; cd "$R"
mkdir -p "$O"
case $K in
  lines) L=$O/lines; mkdir -p $L; bash $S/c386ger/read_ger.sh $MI $MC $SI $SC ${GERW:-D:/PoB_work/m2424_work/ger} > $L/read_ger_tail.txt 2>&1; echo "read_ger rc=$?（1＝採らない・2＝決められない・3＝組だけの当たり・4＝記録の先頭に書いて採る・0＝当たりなし）"; cp ${GERW:-D:/PoB_work/m2424_work/ger}/read_ger.txt $L/read_ger.txt
      $PY $S/m2424/bases4.py $MI $SI > $L/bases4.txt 2>&1; echo "bases4 rc=$?"
      $PY $S/m2424/extra.py $B/base_ins $B/a11 $MI $SI > $L/extra.txt 2>&1; echo "extra rc=$?"
      $PY $S/m2424/read_side.py $B/base_ins $B/a11 $MI $SI > $L/read_side.txt 2>&1; echo "read_side rc=$?"
      for y in "1783 1783" "1784 1799" "1800 1815" "1816 1849" "1850 1899" "1900 1949"; do $PY $S/m2424/fam.py $B/base_ins $B/a11 $MI $SI $y; done > $L/fam.txt 2>&1; echo "fam rc=$?" ;;
  M) bash $S/m2424/read_m2424.sh $MI $MC b10_20270101_m2424_ins $B/base_ins ${TAGM:-m2424M} $O/readM 1 ;;
  S11) BASENAME=${BASENAME:?新しい基線の名} bash $S/m2424/read_m2424.sh $SI $SC b10s11_20270101_m2424_ins $B/a11 ${TAGS:-m2424S} $O/readS11 11 ;;
  rec) $PY $S/m2424/gdp20.py $MI $SI > $O/gdp20.txt 2>&1; echo "gdp20 rc=$?"
      $PY $S/m2424/gdp8.py $B/base_ins $B/a11 $MI $SI > $O/gdp8.txt 2>&1; echo "gdp8 rc=$?"
      $PY $S/m2424/post.py $MI $SI > $O/post.txt 2>&1; echo "post rc=$?"
      mkdir -p $O/low; $PY $S/m2424/low10.py $MI $SI $O/low > $O/low10.txt 2>&1; L=$?; echo "low10 rc=$L"; [ $L = 0 ] && { $PY $S/m2424/ext.py $MI $SI $O/low > $O/ext.txt 2>&1; echo "ext rc=$?"; }
      $PY $S/m2424/colony_count.py $B/base_ins:1 $B/a11:11 $MI:1 $SI:11 > $O/colony.txt 2>&1; echo "colony rc=$?"
      { $PY $S/m2424/civil.py $B/base_ins:1 $MI:1; $PY $S/m2424/civil.py $B/a11:11 $SI:11; } > $O/civil.txt 2>&1; echo "civil rc=$?"
      $PY $S/m2424/xmig.py $B/base_ins:1 $MI:1 > $O/xmigM.txt 2>&1; echo "xmigM rc=$?"; $PY $S/m2424/xmig.py $B/a11:11 $SI:11 > $O/xmigS.txt 2>&1; echo "xmigS rc=$?" ;;
esac
echo POSTDONE $K
