#!/usr/bin/env bash
# (2159) c329rs 門の台本（事前登録 m2159 3 節）：合流が M と S11 の腕の生にそのまま掛ける。全て記録（世界の止める線は事前登録 5 節で合流が読む）。
# 使い方: bash scripts/instruments/c329rs/gate.sh <腕 M の生> <腕 S11 の生> <出力のフォルダ（D:/…）> [<リポジトリ=この台本の木>]
#   旧の木（PATCH の元＝基線 818de2425 の SimCore）は git archive で出力のフォルダの下に出す。M の基線は keep_2157/base_ins（種 1〜10）・S11 の基線は keep_2157/a11（種 11〜20）。
set -u
ARMM=$1; ARMS=$2; OUT=$3; HERE=$(cd "$(dirname "$0")" && pwd); REPO=${4:-$(cd "$HERE/../../.." && pwd)}
BASEM=D:/PoB_work/keep_2157/base_ins; BASES=D:/PoB_work/keep_2157/a11
mkdir -p "$OUT/oldtree" || exit 2
git -C "$REPO" archive 818de242567dbd5c6ca2e0a96155641b1ff8ba43 PriceOfBread.SimCore | tar -x -C "$OUT/oldtree" || exit 2
python -I -X utf8 "$HERE/../c324rs/l1_paper.py" gate "$OUT/oldtree" "$BASEM" "$ARMM" > "$OUT/gate_M.txt" 2>&1; r1=$?
python -I -X utf8 "$HERE/../c324rs/l1_paper.py" gate "$OUT/oldtree" "$BASES" "$ARMS" > "$OUT/gate_S11.txt" 2>&1; r2=$?
python -I -X utf8 "$HERE/open_admin.py" "$BASEM" "$ARMM" 1 10 > "$OUT/open_admin_M.txt" 2>&1; r3=$?
python -I -X utf8 "$HERE/open_admin.py" "$BASES" "$ARMS" 11 10 > "$OUT/open_admin_S11.txt" 2>&1; r4=$?
# 追記 2（腕の前の反証役 中 1）：開幕の上下水道の作った量・高度労働力の充足・工場の投入の充足（記録）
python -I -X utf8 "$HERE/open_water.py" "$BASEM" "$ARMM" 1 10 > "$OUT/open_water_M.txt" 2>&1; r5=$?
python -I -X utf8 "$HERE/open_water.py" "$BASES" "$ARMS" 11 10 > "$OUT/open_water_S11.txt" 2>&1; r6=$?
echo "rc=$((r1+r2+r3+r4+r5+r6)) gate_M $r1 gate_S11 $r2 open_admin_M $r3 open_admin_S11 $r4 open_water_M $r5 open_water_S11 $r6"
