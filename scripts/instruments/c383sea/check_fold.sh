#!/usr/bin/env bash
# (2415) read_sea.sh の fold() の両側の確かめ：偽の生と偽の畳み役（呼ばれた回数だけ数える）で、同じ道なら飛ばす・道が違う／測り直したなら畳み直す。通れば 0・違えば 1。
#   bash check_fold.sh <作業フォルダ（空でよい）>
set -u
W=${1:?作業フォルダ}; T="$W/check_fold"; rm -rf "$T"; mkdir -p "$T/h" "$T/rawA" "$T/rawB" "$T/F"
cp "$(dirname "$0")/read_sea.sh" "$T/h/read_sea.sh"
echo 'import sys,os; open(os.environ["CNT"],"a").write(sys.argv[1]+"\n"); os.makedirs(sys.argv[2],exist_ok=True)' > "$T/h/fold_sea.py"
echo 'import sys; print("stub read")' > "$T/h/sea_read.py"
for r in rawA rawB; do echo x > "$T/$r/nation_s1.tsv"; done
export CNT="$T/cnt"; : > "$CNT"; export BASE="$T/rawA"; mkdir -p "$BASE/base_ins" "$BASE/a11"; echo x > "$BASE/base_ins/nation_s1.tsv"; echo x > "$BASE/a11/nation_s1.tsv"
run() { bash "$T/h/read_sea.sh" "$1" "$T/rawA/a11" "$T/m" "$T/s" "$T/F" "$T/out" > /dev/null 2>&1; }
n() { wc -l < "$CNT" | tr -d ' '; }
OK=0; chk() { if [ "$2" = "$3" ]; then echo "通る $1"; else echo "赤 $1（$2・期待 $3）"; OK=1; fi; }
run "$T/rawA/base_ins"; A=$(n); chk '1 度目は 4 つとも畳む' "$A" 4
run "$T/rawA/base_ins"; chk '同じ道・同じ印なら飛ばす（増えない）' "$(n)" "$A"
run "$T/rawB"; chk '道が違えば畳み直す（ss_M の 1 つだけ増える）' "$(n)" $((A + 1))
run "$T/rawB"; chk '同じ道に戻って 2 度続けば飛ばす' "$(n)" $((A + 1))
touch -d '2030-01-01' "$T/rawB/nation_s1.tsv"; run "$T/rawB"; chk '同じ道でも測り直して印が替われば畳み直す' "$(n)" $((A + 2))
exit $OK
