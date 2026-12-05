#!/usr/bin/env bash
# (1494) c163im 線の門と記録の読み手（合流が M と S11 にそのまま掛ける）。止める線は合流の読み手（read_m1487.sh ほか）が数える＝ここでは数えない。
#   使い方: bash scripts/instruments/c163im/read_im2.sh <M の ins（D:/ の形）> <S11 の ins（D:/ の形）> <出力フォルダ（D:/ の形）>
#   基線＝INSRAW D:/PoB_work/keep_1491/base_ins（種 1〜10）・S11 の基線＝E:/PoB_work/keep_1487/a11（種 11〜20）・N1＝E:/PoB_work/keep_1487/n1。
export PYTHONUTF8=1 PYTHONIOENCODING=utf-8
D0="$(cd "$(dirname "$0")" && pwd)"
MINS=${1:?M の ins}; SINS=${2:?S11 の ins}; OUT=${3:?出力}
BASE=D:/PoB_work/keep_1491/base_ins; A11=E:/PoB_work/keep_1487/a11; N1=E:/PoB_work/keep_1487/n1
mkdir -p "$OUT"
python -X utf8 -I "$D0/gate_im2.py" "$BASE" "$MINS" --null "$N1" --name M > "$OUT/gate_im2_M.txt" 2>&1; echo "gate M rc=$?"
python -X utf8 -I "$D0/gate_im2.py" "$A11" "$SINS" --seeds 11-20 --name S11 > "$OUT/gate_im2_S11.txt" 2>&1; echo "gate S11 rc=$?"
python -X utf8 -I "$D0/gate_im2.py" "$BASE" "$N1" --name N1 > "$OUT/gate_im2_N1.txt" 2>&1; echo "gate N1 rc=$?"
for x in "M $MINS 1-10" "基線 $BASE 1-10" "N1 $N1 1-10" "S11 $SINS 11-20" "a11 $A11 11-20"; do
  set -- $x
  python -X utf8 -I "$D0/ricebread_seeds.py" "$2" --seeds "$3" --name "$1" >> "$OUT/ricebread.txt" 2>&1
done
echo "ricebread rc=$?"
grep -h -E '^門' "$OUT"/gate_im2_M.txt "$OUT"/gate_im2_S11.txt > "$OUT/gates.txt"
echo READDONE
