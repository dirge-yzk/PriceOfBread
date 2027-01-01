#!/usr/bin/env bash
# (2437) 合流（波389）の腕の後の読み（m2433/post_arms.sh の写し・lines の数えを、この波の挙動の線 c389lk〔fxloankeep/read_loankeep.py の fold・judge・ratio・rate・open と lk_extra.py〕の読み手と wave389.py へ替え、検診の段 check を外した）：
#   bash scripts/instruments/m2437/post_arms.sh gate|lines|M|S11|rec <木の sha> <M の生> <M の成績表> <S11 の生> <S11 の成績表> <出力の置き場>   回した時の基線は m2433・採った後に既定を m2437 へ直した。gate はこの波だけの段（基線の畳み FB は m2433 の物）で、M だけで回せる（線 1〜3・ratio・open・lk_extra）。lines と rec は 20 種をそろえて 1 回。読むだけ。
export PYTHONUTF8=1
K=$1; SHA=$2; MI=$3; MC=$4; SI=$5; SC=$6; O=$7; R="$(cd "$(dirname "$0")/../../.." && pwd -W)"; S=$R/scripts/instruments; T=$S/m2437; B=D:/PoB_work/keep_2437; PY="python -I -X utf8"; cd "$R"
mkdir -p "$O"
case $K in
  gate) L=$O/lines; mkdir -p $L; LK=$S/fxloankeep/read_loankeep.py; FO=${FO:-D:/PoB_work/m2437_work/fold}; FB=${FB:-D:/PoB_work/c389lk_work/base}; mkdir -p $FO; export LK MI FO
      printf '%s\n' 1 2 3 4 5 6 7 8 9 10 | xargs -P 4 -I{} python -I -X utf8 "$LK" fold "$MI" {} "$FO/arm_s{}.tsv"; echo "fold rc=$?"
      A=$(for s in 1 2 3 4 5 6 7 8 9 10; do printf '%s/m2433_s%s.tsv,' "$FB" $s; done); X=$(for s in 1 2 3 4 5 6 7 8 9 10; do printf '%s/arm_s%s.tsv,' "$FO" $s; done); A=${A%,}; X=${X%,}
      $PY $LK judge "$A" "$X" > $L/lk_judge.txt 2>&1; echo "judge rc=$?"; $PY $LK ratio "$A" "$X" > $L/lk_ratio.txt 2>&1; echo "ratio rc=$?"
      $PY $LK open $B/base_ins $MI > $L/lk_open.txt 2>&1; echo "open rc=$?"; $PY $T/lk_extra.py "$A" "$X" > $L/lk_extra.txt 2>&1; echo "lk_extra rc=$?" ;;
  lines) L=$O/lines; mkdir -p $L
      PB=$(for s in 1 2 3 4 5 6 7 8 9 10; do printf '%s/popyear_s%s.tsv,' $B/base_ins $s; done; for s in 11 12 13 14 15 16 17 18 19 20; do printf '%s/popyear_s%s.tsv,' $B/a11 $s; done)
      PX=$(for s in 1 2 3 4 5 6 7 8 9 10; do printf '%s/popyear_s%s.tsv,' $MI $s; done; for s in 11 12 13 14 15 16 17 18 19 20; do printf '%s/popyear_s%s.tsv,' $SI $s; done)
      $PY $S/fxloankeep/read_loankeep.py rate "${PB%,}" "${PX%,}" > $L/lk_rate.txt 2>&1; echo "rate rc=$?"
      $PY $T/wave389.py $B/base_ins $B/a11 $MI $SI > $L/wave389.txt 2>&1; echo "wave389 rc=$?"
      $PY $T/costrows.py $R/measurements/b10_20270101_m2437_ins.cost $MC.cost $R/measurements/b10s11_20270101_m2437_ins.cost $SC.cost > $L/costrows.txt 2>&1; echo "costrows rc=$?"
      $PY $T/famrate.py $MI $SI > $L/famrate.txt 2>&1; echo "famrate rc=$?"
      $PY $T/tradeshare.py $MI $SI > $L/tradeshare.txt 2>&1; echo "tradeshare rc=$?"
      $PY $T/bases4.py $MI $SI > $L/bases4.txt 2>&1; echo "bases4 rc=$?"
      $PY $T/extra.py $B/base_ins $B/a11 $MI $SI > $L/extra.txt 2>&1; echo "extra rc=$?"
      $PY $T/read_side.py $B/base_ins $B/a11 $MI $SI > $L/read_side.txt 2>&1; echo "read_side rc=$?"
      for y in "1783 1783" "1784 1799" "1800 1815" "1816 1849" "1850 1899" "1900 1949"; do $PY $T/fam.py $B/base_ins $B/a11 $MI $SI $y; done > $L/fam.txt 2>&1; echo "fam rc=$?" ;;
  M) bash $T/read_m2437.sh $MI $MC b10_20270101_m2437_ins $B/base_ins ${TAGM:-m2437M} $O/readM 1 ;;
  S11) BASENAME=${BASENAME:?新しい基線の名} bash $T/read_m2437.sh $SI $SC b10s11_20270101_m2437_ins $B/a11 ${TAGS:-m2437S} $O/readS11 11 ;;
  rec) $PY $T/gdp20.py $MI $SI > $O/gdp20.txt 2>&1; echo "gdp20 rc=$?"
      $PY $T/gdp8.py $B/base_ins $B/a11 $MI $SI > $O/gdp8.txt 2>&1; echo "gdp8 rc=$?"
      $PY $T/post.py $MI $SI > $O/post.txt 2>&1; echo "post rc=$?"
      mkdir -p $O/low; $PY $T/low10.py $MI $SI $O/low > $O/low10.txt 2>&1; L=$?; echo "low10 rc=$L"; [ $L = 0 ] && { $PY $T/ext.py $MI $SI $O/low > $O/ext.txt 2>&1; echo "ext rc=$?"; }
      $PY $T/colony_count.py $B/base_ins:1 $B/a11:11 $MI:1 $SI:11 > $O/colony.txt 2>&1; echo "colony rc=$?"
      { $PY $T/civil.py $B/base_ins:1 $MI:1; $PY $T/civil.py $B/a11:11 $SI:11; } > $O/civil.txt 2>&1; echo "civil rc=$?"
      $PY $T/xmig.py $B/base_ins:1 $MI:1 > $O/xmigM.txt 2>&1; echo "xmigM rc=$?"; $PY $T/xmig.py $B/a11:11 $SI:11 > $O/xmigS.txt 2>&1; echo "xmigS rc=$?" ;;
esac
echo POSTDONE $K
