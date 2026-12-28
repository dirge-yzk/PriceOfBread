#!/usr/bin/env bash
# (2361) 合流（波371）の腕の後の読みを 1 回で回す：bash scripts/instruments/m2361/post_arms.sh lines|M|S11|rec <木の sha> <M の生> <M の成績表> <S11 の生> <S11 の成績表> <出力の置き場>
#   lines＝線 c371fg の読み（M と S11 が揃ってから：畳む→1 つ目の相手 read_fg.py→2 つ目の相手 read_nf42.py→足し）・M と S11＝read_m2361.sh・rec＝記録の読み。(2361) 採った後に基線を m2361（keep_2361）へ直した。lines は線 c371fg の回の物＝次の回は、畳んだ base を作り直す。
export PYTHONUTF8=1
K=$1; SHA=$2; MI=$3; MC=$4; SI=$5; SC=$6; O=$7; R="$(cd "$(dirname "$0")/../../.." && pwd -W)"; S=$R/scripts/instruments; B=D:/PoB_work/keep_2361; PY="python -I -X utf8"; cd "$R"
mkdir -p "$O"
case $K in
  lines) L=$O/lines; mkdir -p $L; F=D:/PoB_work/m2361_work/fg; P=D:/PoB_work/preview_1223
      $PY $S/goodsbuy/fold_gb.py $F goods $SHA $MI $MC $SI $SC > $L/fold.txt 2>&1; echo "fold rc=$?"
      $PY $S/foodgoods/read_fg.py $F > $L/read_fg.txt 2>&1; echo "read_fg rc=$?（0 鳴らない・1 採らない・2 決められない・3 止めて読む）"
      $PY $P/arms42/read_nf42.py $S $F $P/arms44/nf $F > $L/read_nf.txt 2>&1; echo "read_nf rc=$?"
      $PY $S/m2361/line_fg.py same $F $P/out_arms44 > $L/same_linux.txt 2>&1; echo "same rc=$?"
      $PY $S/m2361/line_fg.py rec $F $B/base_ins $B/a11 $MI $SI > $L/line_fg.txt 2>&1; echo "line_fg rc=$?"
      $PY $S/m2361/extra.py $B/base_ins $B/a11 $MI $SI > $L/extra.txt 2>&1; echo "extra rc=$?" ;;
  M) bash $S/m2361/read_m2361.sh $MI $MC b10_20261228_m2361_ins $B/base_ins ${TAGM:-m2361M} $O/readM 1 ;;
  S11) BASENAME=m2361 bash $S/m2361/read_m2361.sh $SI $SC b10s11_20261228_m2361_ins $B/a11 ${TAGS:-m2361S} $O/readS11 11 ;;
  rec) $PY $S/m2361/gdp20.py $MI $SI > $O/gdp20.txt 2>&1; echo "gdp20 rc=$?"
      $PY $S/m2361/gdp8.py $B/base_ins $B/a11 $MI $SI > $O/gdp8.txt 2>&1; echo "gdp8 rc=$?"
      $PY $S/m2361/post.py $MI $SI > $O/post.txt 2>&1; echo "post rc=$?"
      mkdir -p $O/low; $PY $S/m2361/low10.py $MI $SI $O/low > $O/low10.txt 2>&1; L=$?; echo "low10 rc=$L"; [ $L = 0 ] && { $PY $S/m2361/ext.py $MI $SI $O/low > $O/ext.txt 2>&1; echo "ext rc=$?"; }
      $PY $S/m2361/colony_count.py $B/base_ins:1 $B/a11:11 $MI:1 $SI:11 > $O/colony.txt 2>&1; echo "colony rc=$?"
      { $PY $S/m2361/civil.py $B/base_ins:1 $MI:1; $PY $S/m2361/civil.py $B/a11:11 $SI:11; } > $O/civil.txt 2>&1; echo "civil rc=$?"
      $PY $S/m2361/xmig.py $B/base_ins:1 $MI:1 > $O/xmigM.txt 2>&1; echo "xmigM rc=$?"; $PY $S/m2361/xmig.py $B/a11:11 $SI:11 > $O/xmigS.txt 2>&1; echo "xmigS rc=$?" ;;
esac
echo POSTDONE $K
