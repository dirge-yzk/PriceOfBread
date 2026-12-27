#!/usr/bin/env bash
# (2353) 合流（波369）の腕の後の読みを 1 回で回す：bash scripts/instruments/m2353/post_arms.sh nf|M|S11|rec <木の sha 40 桁> <M の生> <M の成績表> <S11 の生> <S11 の成績表> <出力の置き場>
#   nf＝線 c369nf の門（畳む→read_nf→read_extra→nf_extra）・M と S11＝read_m2353.sh・rec＝記録の読み（gdp20・gdp8・post・low10→ext・州の数・内戦・移民）。基線は m2349（keep_2349）。
#   nf の段と nf_extra.py は、保留の枝 origin/c369nf の scripts/instruments/c369nf/ が要る（main には無い）。基線は m2349 のままなので、次の回の写しの元は m2349/ の読み手。
export PYTHONUTF8=1
K=$1; SHA=$2; MI=$3; MC=$4; SI=$5; SC=$6; O=$7; R="$(cd "$(dirname "$0")/../../.." && pwd -W)"; S=$R/scripts/instruments; B=D:/PoB_work/keep_2349; PY="python -I -X utf8"; cd "$R"; mkdir -p "$O"
case $K in
  nf) N=$O/nf   # 基線の側の畳んだ表は D:/PoB_work/c369nf_work/f49 の写し
      $PY $S/c369nf/fold_nf.py $N food $SHA $MI $MC $SI $SC > $O/nf_fold.txt 2>&1; echo "fold rc=$?"
      $PY $S/c369nf/read_nf.py food $N > $O/nf_read.txt 2>&1; echo "read_nf rc=$?"
      $PY $S/c369nf/read_extra.py food $N > $O/nf_read_extra.txt 2>&1; echo "read_extra rc=$?"
      $PY $S/m2353/nf_extra.py $N > $O/nf_extra.txt 2>&1; echo "nf_extra rc=$?" ;;
  M) bash $S/m2353/read_m2353.sh $MI $MC b10_20261228_m2349_ins $B/base_ins ${TAGM:-m2353M} $O/readM 1 ;;
  S11) BASENAME=m2353 bash $S/m2353/read_m2353.sh $SI $SC b10s11_20261228_m2349_ins $B/a11 ${TAGS:-m2353S} $O/readS11 11 ;;
  rec) $PY $S/m2353/gdp20.py $MI $SI > $O/gdp20.txt 2>&1; echo "gdp20 rc=$?"
      $PY $S/m2353/gdp8.py $B/base_ins $B/a11 $MI $SI > $O/gdp8.txt 2>&1; echo "gdp8 rc=$?"
      $PY $S/m2353/post.py $MI $SI > $O/post.txt 2>&1; echo "post rc=$?"
      mkdir -p $O/low; $PY $S/m2353/low10.py $MI $SI $O/low > $O/low10.txt 2>&1; L=$?; echo "low10 rc=$L"; [ $L = 0 ] && { $PY $S/m2353/ext.py $MI $SI $O/low > $O/ext.txt 2>&1; echo "ext rc=$?"; }
      $PY $S/m2353/colony_count.py $B/base_ins:1 $B/a11:11 $MI:1 $SI:11 > $O/colony.txt 2>&1; echo "colony rc=$?"
      { $PY $S/m2353/civil.py $B/base_ins:1 $MI:1; $PY $S/m2353/civil.py $B/a11:11 $SI:11; } > $O/civil.txt 2>&1; echo "civil rc=$?"
      $PY $S/m2353/xmig.py $B/base_ins:1 $MI:1 > $O/xmigM.txt 2>&1; echo "xmigM rc=$?"; $PY $S/m2353/xmig.py $B/a11:11 $SI:11 > $O/xmigS.txt 2>&1; echo "xmigS rc=$?" ;;
esac
echo POSTDONE $K
