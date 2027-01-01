#!/usr/bin/env bash
# (2433) 合流（波388・検診の回）の腕の後の読み（m2429/post_arms.sh の写し・lines の数えを、この波の挙動の線 c388sho〔reentry_sho.py〕と c388rfp〔reweight・rf_paper・gate_paper・statebuild〕の読み手と m2433/wave388.py へ替え、検診の段 check〔m2412 の形〕を戻した）：
#   bash scripts/instruments/m2433/post_arms.sh lines|check|M|S11|rec <木の sha> <M の生> <M の成績表> <S11 の生> <S11 の成績表> <出力の置き場>   回した時の基線は m2429。lines と check は 20 種をそろえて 1 回。読むだけ。
#   ★参照の値段が 13 財で替わった（c388rfp）＝実質の産出（realGdpPerYear）と値段÷参照の列は基線と重みが違う。産出は lines/reweight.txt の〈旧どうし〉で読む。
export PYTHONUTF8=1
K=$1; SHA=$2; MI=$3; MC=$4; SI=$5; SC=$6; O=$7; R="$(cd "$(dirname "$0")/../../.." && pwd -W)"; S=$R/scripts/instruments; T=$S/m2433; B=D:/PoB_work/keep_2433; PY="python -I -X utf8"; cd "$R"
RP=$R/measurements/m2431_20270101/refprice_paper.tsv
mkdir -p "$O"
case $K in
  lines) L=$O/lines; mkdir -p $L
      $PY $S/c388rfp/reweight.py $RP new $B/base_ins $B/a11 new $MI $SI > $L/reweight.txt 2>&1; echo "reweight rc=$?（3＝重みの取り違えの疑い）"
      $PY $S/c388rfp/rf_paper.py $RP new $MI 1 10 腕M > $L/rf_M.txt 2>&1; echo "rf_M rc=$?"
      $PY $S/c388rfp/rf_paper.py $RP new $SI 11 10 腕S11 > $L/rf_S11.txt 2>&1; echo "rf_S11 rc=$?"
      $PY $S/c388rfp/gate_paper.py $RP $MI $SI new > $L/gate.txt 2>&1; echo "gate rc=$?"
      $PY $S/c388rfp/statebuild.py $MI $SI > $L/statebuild.txt 2>&1; echo "statebuild rc=$?"
      $PY $S/c388sho/reentry_sho.py $MI 1 10 > $L/reentry_M.txt 2>&1; echo "reentry_M rc=$?"
      $PY $S/c388sho/reentry_sho.py $SI 11 20 > $L/reentry_S11.txt 2>&1; echo "reentry_S11 rc=$?"
      $PY $S/c388sho/reentry_sho.py $B/base_ins 1 10 > $L/reentry_M_base.txt 2>&1; $PY $S/c388sho/reentry_sho.py $B/a11 11 20 > $L/reentry_S11_base.txt 2>&1; echo "reentry_base rc=$?"
      $PY $T/wave388.py $B/base_ins $B/a11 $MI $SI > $L/wave388.txt 2>&1; echo "wave388 rc=$?"
      $PY $T/costrows.py $R/measurements/b10_20270101_m2433_ins.cost $MC.cost $R/measurements/b10s11_20270101_m2433_ins.cost $SC.cost > $L/costrows.txt 2>&1; echo "costrows rc=$?"
      $PY $T/famrate.py $MI $SI > $L/famrate.txt 2>&1; echo "famrate rc=$?"
      $PY $T/tradeshare.py $MI $SI > $L/tradeshare.txt 2>&1; echo "tradeshare rc=$?"
      $PY $T/bases4.py $MI $SI > $L/bases4.txt 2>&1; echo "bases4 rc=$?"
      $PY $T/extra.py $B/base_ins $B/a11 $MI $SI > $L/extra.txt 2>&1; echo "extra rc=$?"
      $PY $T/read_side.py $B/base_ins $B/a11 $MI $SI > $L/read_side.txt 2>&1; echo "read_side rc=$?"
      for y in "1783 1783" "1784 1799" "1800 1815" "1816 1849" "1850 1899" "1900 1949"; do $PY $T/fam.py $B/base_ins $B/a11 $MI $SI $y; done > $L/fam.txt 2>&1; echo "fam rc=$?" ;;
  check) $PY $S/c335zk/checkup.py $MC $MI > $O/checkup_M.txt 2>&1; echo "checkup M rc=$?"; $PY $S/c335zk/checkup.py $SC $SI > $O/checkup_S11.txt 2>&1; echo "checkup S11 rc=$?"
      $PY $S/m2212/std78.py $MI 1 10 > $O/std78_M.txt 2>&1; echo "std78 M rc=$?"; $PY $S/m2212/std78.py $SI 11 10 > $O/std78_S11.txt 2>&1; echo "std78 S11 rc=$?"
      $PY $S/m2212/std78.py $B/base_ins 1 10 > $O/std78_baseM.txt 2>&1; $PY $S/m2212/std78.py $B/a11 11 10 > $O/std78_baseS11.txt 2>&1; echo "std78 base rc=$?" ;;
  M) bash $T/read_m2433.sh $MI $MC b10_20270101_m2433_ins $B/base_ins ${TAGM:-m2433M} $O/readM 1 ;;
  S11) BASENAME=${BASENAME:?新しい基線の名} bash $T/read_m2433.sh $SI $SC b10s11_20270101_m2433_ins $B/a11 ${TAGS:-m2433S} $O/readS11 11 ;;
  rec) $PY $T/gdp20.py $MI $SI > $O/gdp20.txt 2>&1; echo "gdp20 rc=$?"
      $PY $T/gdp8.py $B/base_ins $B/a11 $MI $SI > $O/gdp8.txt 2>&1; echo "gdp8 rc=$?"
      $PY $T/post.py $MI $SI > $O/post.txt 2>&1; echo "post rc=$?"
      mkdir -p $O/low; $PY $T/low10.py $MI $SI $O/low > $O/low10.txt 2>&1; L=$?; echo "low10 rc=$L"; [ $L = 0 ] && { $PY $T/ext.py $MI $SI $O/low > $O/ext.txt 2>&1; echo "ext rc=$?"; }
      $PY $T/colony_count.py $B/base_ins:1 $B/a11:11 $MI:1 $SI:11 > $O/colony.txt 2>&1; echo "colony rc=$?"
      { $PY $T/civil.py $B/base_ins:1 $MI:1; $PY $T/civil.py $B/a11:11 $SI:11; } > $O/civil.txt 2>&1; echo "civil rc=$?"
      $PY $T/xmig.py $B/base_ins:1 $MI:1 > $O/xmigM.txt 2>&1; echo "xmigM rc=$?"; $PY $T/xmig.py $B/a11:11 $SI:11 > $O/xmigS.txt 2>&1; echo "xmigS rc=$?" ;;
esac
echo POSTDONE $K
