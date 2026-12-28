#!/usr/bin/env bash
# (2366) 合流（波372）の腕の後の読みを 1 回で回す（m2361/post_arms.sh の写し・lines だけこの回の線へ替えた）：bash scripts/instruments/m2366/post_arms.sh lines|M|S11|rec <木の sha 40 桁> <M の生> <M の成績表> <S11 の生> <S11 の成績表> <出力の置き場>
#   lines＝線 c372md の読み（畳む→arms43_read.py）と線 c372sv の W1（w1.py）と、不満度と闘争度（line_fg.py rec）・足し（extra.py）。M と S11 が揃ってから。M・S11＝read_m2366.sh・rec＝記録の読み。(2366) 採った後に基線を m2366（keep_2366）へ直した。lines は線 c372md・c372sv の回の物＝次の回は、線の読みを替え、畳んだ base を作り直す。
export PYTHONUTF8=1
K=$1; SHA=$2; MI=$3; MC=$4; SI=$5; SC=$6; O=$7; R="$(cd "$(dirname "$0")/../../.." && pwd -W)"; S=$R/scripts/instruments; B=D:/PoB_work/keep_2366; PY="python -I -X utf8"; cd "$R"
mkdir -p "$O"
case $K in
  lines) L=$O/lines; mkdir -p $L; W=D:/PoB_work/m2366_work; T=$W/tab; C=$S/c372md; ALLRC=1   # 畳んだ base は c372md_work/tab（基線 m2361 の生から）の写しと、fg の base（fold_gb.py base）
      bash $C/fold_local.sh med M $MI $MC $MC.cost $SHA $ALLRC $T > $L/fold.txt 2>&1; echo "fold M rc=$?"
      bash $C/fold_local.sh med S11 $SI $SC $SC.cost $SHA $ALLRC $T >> $L/fold.txt 2>&1; echo "fold S11 rc=$?"
      echo "{\"base\": \"1d4f82f6627e01ac792e3c319a905210010926e6\", \"med\": \"$SHA\"}" > $T/sha.json
      $PY $C/arms43_read.py $T --sha=$T/sha.json > $L/read_md.txt 2>&1; echo "read_md rc=$?（0 鳴らない・1 採らない・2 決められない・3 止めて読む＝読み替えは fold_local.sh の頭）"
      $PY $S/m2366/w1.py D:/PoB_work/preview_1223/out_arms46 $T $MI $SI > $L/w1.txt 2>&1; echo "w1 rc=$?"
      $PY $S/goodsbuy/fold_gb.py $W/fg goods $SHA $MI $MC $SI $SC >> $L/fold.txt 2>&1; echo "fold_gb rc=$?"
      $PY $S/m2366/line_fg.py rec $W/fg $B/base_ins $B/a11 $MI $SI > $L/line_fg.txt 2>&1; echo "line_fg rc=$?"
      $PY $S/m2366/extra.py $B/base_ins $B/a11 $MI $SI > $L/extra.txt 2>&1; echo "extra rc=$?" ;;
  M) bash $S/m2366/read_m2366.sh $MI $MC b10_20261228_m2366_ins $B/base_ins ${TAGM:-m2366M} $O/readM 1 ;;
  S11) BASENAME=m2366 bash $S/m2366/read_m2366.sh $SI $SC b10s11_20261228_m2366_ins $B/a11 ${TAGS:-m2366S} $O/readS11 11 ;;
  rec) $PY $S/m2366/gdp20.py $MI $SI > $O/gdp20.txt 2>&1; echo "gdp20 rc=$?"
      $PY $S/m2366/gdp8.py $B/base_ins $B/a11 $MI $SI > $O/gdp8.txt 2>&1; echo "gdp8 rc=$?"
      $PY $S/m2366/post.py $MI $SI > $O/post.txt 2>&1; echo "post rc=$?"
      mkdir -p $O/low; $PY $S/m2366/low10.py $MI $SI $O/low > $O/low10.txt 2>&1; L=$?; echo "low10 rc=$L"; [ $L = 0 ] && { $PY $S/m2366/ext.py $MI $SI $O/low > $O/ext.txt 2>&1; echo "ext rc=$?"; }
      $PY $S/m2366/colony_count.py $B/base_ins:1 $B/a11:11 $MI:1 $SI:11 > $O/colony.txt 2>&1; echo "colony rc=$?"
      { $PY $S/m2366/civil.py $B/base_ins:1 $MI:1; $PY $S/m2366/civil.py $B/a11:11 $SI:11; } > $O/civil.txt 2>&1; echo "civil rc=$?"
      $PY $S/m2366/xmig.py $B/base_ins:1 $MI:1 > $O/xmigM.txt 2>&1; echo "xmigM rc=$?"; $PY $S/m2366/xmig.py $B/a11:11 $SI:11 > $O/xmigS.txt 2>&1; echo "xmigS rc=$?" ;;
esac
echo POSTDONE $K
