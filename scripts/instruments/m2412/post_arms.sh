#!/usr/bin/env bash
# (2412) 合流（波383・検診の回）の腕の後の読み（m2409/post_arms.sh の写し・lines の数えを線 c383sea の読み手〔c383sea/read_sea.sh〕へ替え、検診の段 check〔m2392 の形〕を戻した。20 種をそろえて 1 回）：bash scripts/instruments/m2412/post_arms.sh lines|check|M|S11|rec <木の sha> <M の生> <M の成績表> <S11 の生> <S11 の成績表> <出力の置き場>   回した時の基線は m2409。採った後に基準を基線 m2412 へ直した〔keep_2412・lines の read_sea は線 c383sea の物＝基準の側に旧の列を求めるので、次の合流は必ず替える。portpay.py は線の記録だけ〕。S11 の BASENAME は新しい基線の名を渡す。lines の畳みの置き場は環境 SEAFOLD（必須・測り直したら新しい置き場にする＝read_sea.sh の印は生の道を見ない）
export PYTHONUTF8=1
K=$1; SHA=$2; MI=$3; MC=$4; SI=$5; SC=$6; O=$7; R="$(cd "$(dirname "$0")/../../.." && pwd -W)"; S=$R/scripts/instruments; B=D:/PoB_work/keep_2412; PY="python -I -X utf8"; cd "$R"
mkdir -p "$O"
case $K in
  lines) L=$O/lines; mkdir -p $L; BASE=$B bash $S/c383sea/read_sea.sh $MI $SI $MC $SC ${SEAFOLD:?畳みの置き場} $L/sea_read.txt; echo "read_sea rc=$?（1＝止める線・2＝決められない・3＝計算量が未読・0＝当たらない）"
      $PY $S/m2412/bases4.py $MI $SI > $L/bases4.txt 2>&1; echo "bases4 rc=$?"
      $PY $S/m2412/extra.py $B/base_ins $B/a11 $MI $SI > $L/extra.txt 2>&1; echo "extra rc=$?"
      $PY $S/m2412/read_side.py $B/base_ins $B/a11 $MI $SI > $L/read_side.txt 2>&1; echo "read_side rc=$?"
      for y in "1783 1783" "1784 1799" "1800 1815" "1816 1849" "1850 1899" "1900 1949"; do $PY $S/m2412/fam.py $B/base_ins $B/a11 $MI $SI $y; done > $L/fam.txt 2>&1; echo "fam rc=$?" ;;
  check) $PY $S/c335zk/checkup.py $MC $MI > $O/checkup_M.txt 2>&1; echo "checkup M rc=$?"; $PY $S/c335zk/checkup.py $SC $SI > $O/checkup_S11.txt 2>&1; echo "checkup S11 rc=$?"
      $PY $S/m2212/std78.py $MI 1 10 > $O/std78_M.txt 2>&1; echo "std78 M rc=$?"; $PY $S/m2212/std78.py $SI 11 10 > $O/std78_S11.txt 2>&1; echo "std78 S11 rc=$?"
      $PY $S/m2212/std78.py $B/base_ins 1 10 > $O/std78_baseM.txt 2>&1; $PY $S/m2212/std78.py $B/a11 11 10 > $O/std78_baseS11.txt 2>&1; echo "std78 base rc=$?" ;;
  M) bash $S/m2412/read_m2412.sh $MI $MC b10_20261230_m2412_ins $B/base_ins ${TAGM:-m2412M} $O/readM 1 ;;
  S11) BASENAME=${BASENAME:?新しい基線の名} bash $S/m2412/read_m2412.sh $SI $SC b10s11_20261230_m2412_ins $B/a11 ${TAGS:-m2412S} $O/readS11 11 ;;
  rec) $PY $S/m2412/gdp20.py $MI $SI > $O/gdp20.txt 2>&1; echo "gdp20 rc=$?"
      $PY $S/m2412/gdp8.py $B/base_ins $B/a11 $MI $SI > $O/gdp8.txt 2>&1; echo "gdp8 rc=$?"
      $PY $S/m2412/post.py $MI $SI > $O/post.txt 2>&1; echo "post rc=$?"
      mkdir -p $O/low; $PY $S/m2412/low10.py $MI $SI $O/low > $O/low10.txt 2>&1; L=$?; echo "low10 rc=$L"; [ $L = 0 ] && { $PY $S/m2412/ext.py $MI $SI $O/low > $O/ext.txt 2>&1; echo "ext rc=$?"; }
      $PY $S/m2412/colony_count.py $B/base_ins:1 $B/a11:11 $MI:1 $SI:11 > $O/colony.txt 2>&1; echo "colony rc=$?"
      { $PY $S/m2412/civil.py $B/base_ins:1 $MI:1; $PY $S/m2412/civil.py $B/a11:11 $SI:11; } > $O/civil.txt 2>&1; echo "civil rc=$?"
      $PY $S/m2412/xmig.py $B/base_ins:1 $MI:1 > $O/xmigM.txt 2>&1; echo "xmigM rc=$?"; $PY $S/m2412/xmig.py $B/a11:11 $SI:11 > $O/xmigS.txt 2>&1; echo "xmigS rc=$?" ;;
esac
echo POSTDONE $K
