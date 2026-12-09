#!/bin/bash
# (1733) 線 c218zg の確かめ：warcount.py・lk_gate_r.py の寛容な読みを狭めた後の恒等と突然変異（生は読むだけ・一時の写しは作業の下に作って消す）。
# 使い方: bash zg_check.sh <旧の木> <新の木> <作業フォルダ>   （旧の木＝061f45a45 の worktree・新の木＝この線の木）
O=$1; N=$2; W=$3; S=scripts/instruments
BM=D:/PoB_work/keep_1728/base_ins; AM=D:/PoB_work/keep_1730/base_ins; BS=E:/PoB_work/keep_1728/a11; AS=E:/PoB_work/keep_1730/a11
mkdir -p "$W"; fail=0
run() { local tree=$1; shift; (cd "$tree" && python -X utf8 -I "$@"); }
# 恒等：旧と新が全行バイト一致（rc も一致）
for t in "wcM:$S/c202uw/warcount.py $BM $AM 1" "wcS:$S/c202uw/warcount.py $BS $AS 11"; do
  k=${t%%:*}; a=${t#*:}; run "$O" $a > "$W/id_old_$k.txt"; r1=$?; run "$N" $a > "$W/id_new_$k.txt"; r2=$?
  cmp -s "$W/id_old_$k.txt" "$W/id_new_$k.txt" && echo "ID $k 一致 rc=$r1/$r2" || { echo "ID $k 不一致"; fail=1; }
done
for t in "wM|1|$AM|" "wS|11|$AS|" "wMf|1|$AM|full" "wSf|11|$AS|full"; do
  IFS="|" read k sb d f <<< "$t"; extra="--wars-only"; [ "$f" = full ] && extra=""
  (cd "$O" && SB=$sb python -X utf8 -I $S/m1425/lk_gate_r.py $d 10 $extra) > "$W/id_old_$k.txt"; r1=$?
  (cd "$N" && SB=$sb python -X utf8 -I $S/m1425/lk_gate_r.py $d 10 $extra) > "$W/id_new_$k.txt"; r2=$?
  cmp -s "$W/id_old_$k.txt" "$W/id_new_$k.txt" && echo "ID $k 一致 rc=$r1/$r2" || { echo "ID $k 不一致"; fail=1; }
done
# 突然変異：一時の写し（種 1〜10 の表だけ・戦争 0 の種は seed 1 が元から wars_s・wexit_s 無し）
mk() { rm -rf "$1"; mkdir -p "$1"; for f in "$AM"/nation_s*.tsv "$AM"/clock_s*.tsv "$AM"/wars_s*.tsv "$AM"/wexit_s*.tsv "$AM"/unifwar_s*.tsv "$AM"/cpeace_s*.tsv; do cp "$f" "$1/"; done; }
expect() { # 名 期待rc 命令…
  local name=$1 want=$2; shift 2; "$@" > "$W/mut_$name.out" 2> "$W/mut_$name.err"; local rc=$?
  if [ "$want" = ok ]; then [ $rc -eq 0 ] && echo "MUT $name rc=$rc 期待どおり(0)" || { echo "MUT $name rc=$rc 期待は 0"; fail=1; }
  else [ $rc -ne 0 ] && echo "MUT $name rc=$rc 期待どおり(≠0)" || { echo "MUT $name rc=0 期待は≠0"; fail=1; }; fi
}
WC="python -X utf8 -I $N/$S/c202uw/warcount.py"; LK="python -X utf8 -I $N/$S/m1425/lk_gate_r.py"
M="$W/mut_tree"
expect M1a bad $WC "$W/nonexistent" - 1
expect M1b bad env SB=1 $LK "$W/nonexistent" 10 --wars-only
mk "$M"; rm -f "$M"/nation_s5.tsv "$M"/clock_s5.tsv "$M"/wars_s5.tsv "$M"/wexit_s5.tsv
expect M2a bad $WC "$M" - 1
expect M2b bad env SB=1 $LK "$M" 10 --wars-only
expect M2c bad env SB=1 $LK "$M" 10
mk "$M"; test ! -e "$M/wars_s1.tsv" && echo "前提 種 1 は戦争 0（wars_s1 無し）"
expect M3a ok $WC "$M" - 1
expect M3b ok env SB=1 $LK "$M" 10 --wars-only
mk "$M"; rm -f "$M"/wars_s*.tsv
expect M4a bad $WC "$M" - 1
expect M4b bad env SB=1 $LK "$M" 10 --wars-only
mk "$M"; rm -f "$M"/cpeace_s*.tsv
expect M5 ok $WC "$M" - 1
mk "$M"; rm -f "$M"/unifwar_s*.tsv
expect M6 bad $WC "$M" - 1
rm -rf "$M"
[ $fail -eq 0 ] && echo ZG_CHECK_OK || echo ZG_CHECK_FAIL
