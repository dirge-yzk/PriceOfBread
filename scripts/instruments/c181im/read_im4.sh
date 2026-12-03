#!/usr/bin/env bash
# (1592) c181im 線の記録の読み手（合流が M と S11 にそのまま掛ける・全て記録＝採否は機構の試験と止める線）。止める線は合流の読み手（read_m1591.sh の写しほか）が数える＝ここでは数えない。
#   scripts/instruments/c178im/read_im3.sh の写し：基線の道を m1585・keep_1591 の物へ・上限の紙（paper_cap.py）と計器 imcap_s の読み（read_imcap.py）を足した。
#   使い方: bash scripts/instruments/c181im/read_im4.sh <M の ins（D:/ の形）> <S11 の ins（D:/ の形）> <出力フォルダ（D:/ の形）>
#   基線＝INSRAW D:/PoB_work/keep_1591/base_ins（種 1〜10）・S11 の基線＝D:/PoB_work/keep_1585/a11（種 11〜20）・N1＝D:/PoB_work/keep_1585/n1（環境変数 IM_BASE・IM_A11・IM_N1 で替えられる）。
export PYTHONUTF8=1 PYTHONIOENCODING=utf-8
D0="$(cd "$(dirname "$0")" && pwd)"
D3="$D0/../c178im"; D1="$D0/../c163im"
MINS=${1:?M の ins}; SINS=${2:?S11 の ins}; OUT=${3:?出力}
BASE=${IM_BASE:-D:/PoB_work/keep_1591/base_ins}; A11=${IM_A11:-D:/PoB_work/keep_1585/a11}; N1=${IM_N1:-D:/PoB_work/keep_1585/n1}
mkdir -p "$OUT"
python -X utf8 -I "$D3/gate_im3.py" "$BASE" "$MINS" --null "$N1" --name M > "$OUT/gate_im3_M.txt" 2>&1; echo "gate M rc=$?"
python -X utf8 -I "$D3/gate_im3.py" "$A11" "$SINS" --seeds 11-20 --name S11 > "$OUT/gate_im3_S11.txt" 2>&1; echo "gate S11 rc=$?"
python -X utf8 -I "$D3/gate_im3.py" "$BASE" "$N1" --name N1 > "$OUT/gate_im3_N1.txt" 2>&1; echo "gate N1 rc=$?"
: > "$OUT/ricebread.txt"
for x in "M $MINS 1-10" "基線 $BASE 1-10" "N1 $N1 1-10" "S11 $SINS 11-20" "a11 $A11 11-20"; do
  set -- $x
  python -X utf8 -I "$D1/ricebread_seeds.py" "$2" --seeds "$3" --name "$1" >> "$OUT/ricebread.txt" 2>&1
done
echo "ricebread rc=$?"
for x in "M $MINS 1-10" "基線 $BASE 1-10" "S11 $SINS 11-20" "a11 $A11 11-20"; do
  set -- $x
  python -X utf8 -I "$D0/paper_cap.py" "$2" --seeds "$3" --name "$1" > "$OUT/paper_cap_$1.txt" 2>&1
done
echo "paper_cap rc=$?"
python -X utf8 -I "$D0/read_imcap.py" "$MINS" --name M > "$OUT/imcap_M.txt" 2>&1; echo "imcap M rc=$?"
python -X utf8 -I "$D0/read_imcap.py" "$SINS" --seeds 11-20 --name S11 > "$OUT/imcap_S11.txt" 2>&1; echo "imcap S11 rc=$?"
grep -h -E '^記録 [AC]' "$OUT"/gate_im3_M.txt "$OUT"/gate_im3_S11.txt > "$OUT/records.txt"
grep -h -E '^全体' "$OUT"/imcap_M.txt "$OUT"/imcap_S11.txt >> "$OUT/records.txt"
echo READDONE
