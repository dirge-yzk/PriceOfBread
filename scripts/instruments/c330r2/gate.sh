#!/usr/bin/env bash
# (2161) c330r2 門の台本（事前登録 m2161 3 節・c329rs/gate.sh の写しを線 2 へ）：合流が M と S11 の腕の生にそのまま掛ける。全て記録（世界の止める線は事前登録 5 節で合流が読む head の標準の線）。
# 使い方: bash scripts/instruments/c330r2/gate.sh <腕 M の生> <腕 S11 の生> <出力のフォルダ（D:/…）> [<リポジトリ=この台本の木>]
#   旧の木（PATCH の元＝a6c524c5d の SimCore）は git archive で出力のフォルダの下に出す。M の基線は keep_2160/base_ins（種 1〜10）・S11 の基線は keep_2160/a11（種 11〜20）。
#   S11 で読む表 recipeout_s は measurements/m2160_20261221/s11_tables.txt にある（事前登録で grep した）。
set -u
ARMM=$1; ARMS=$2; OUT=$3; HERE=$(cd "$(dirname "$0")" && pwd); REPO=${4:-$(cd "$HERE/../../.." && pwd)}
BASEM=D:/PoB_work/keep_2160/base_ins; BASES=D:/PoB_work/keep_2160/a11
mkdir -p "$OUT/oldtree" || exit 2
git -C "$REPO" archive a6c524c5d PriceOfBread.SimCore | tar -x -C "$OUT/oldtree" || exit 2
python -I -X utf8 "$HERE/l2_paper.py" gate "$OUT/oldtree" "$BASEM" "$ARMM" > "$OUT/gate_M.txt" 2>&1; r1=$?
python -I -X utf8 "$HERE/l2_paper.py" gate "$OUT/oldtree" "$BASES" "$ARMS" > "$OUT/gate_S11.txt" 2>&1; r2=$?
python -I -X utf8 "$HERE/l2_paper.py" paper "$OUT/oldtree" > "$OUT/paper.txt" 2>&1; r3=$?
echo "rc=$((r1+r2+r3)) gate_M $r1 gate_S11 $r2 paper $r3"
