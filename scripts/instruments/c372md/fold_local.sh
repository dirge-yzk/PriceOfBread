#!/usr/bin/env bash
# (2362) c372md 手元の腕の生を、読み手 arms43_read.py が開く形へ畳む（読むだけ・生は書き換えない）。
#   bash fold_local.sh <base|med> <M|S11> <生の置き場 ins> <成績表> <成績表の .cost> <木の sha 40 桁> <腕の終了の番号 0|1> <出力の置き場>
#   M は種 1〜10（組 a・b）、S11 は種 11〜20（組 c・d）。base と med の 2 つ×M と S11＝4 回回すと 8 組がそろう。
#   基線 m2361 の側は keep_2361 の base_ins と a11 で畳んである（出力 D:/PoB_work/c372md_work/tab・下見 arms46 の base の 28 表と 1 字も違わない）。
#   読む：python -I -X utf8 arms43_read.py <出力の置き場> --sha=<{"base": sha, "med": sha} の json>
#   【読み替え】読み手が線 3〜8 と〈止めて読む〉で書く〈採らない〉〈止めて読む〉は席の文書の頃の決め。登録 measurements/m2362_20261228_prereg_md.txt [4] では、記録の先頭に書いて採る。採否を止めるのは線 1・2・9 だけ。
#   【読み替え：空洞化】線 1 のうち〈例外の名簿の外の州の空洞化が増えた〉の行も読み替える＝記録の先頭に書いて採り、件ごとに〈線が原因／元からの弱さ〉へ分ける（登録 [5]・README §2）。読み手の終了の番号 1 だけで落とさず、鳴った行の名を見る。
#   【件数は 2 倍に出る】10 種ぶんの成績表 1 枚を組 a と b（c と d）の両方へ写すので、完走しない種・異常・デッドロック・ハーネス不合格は 2 倍に数えられる（0 件なら同じ・計算量は平均なので正しい）。記録には元の成績表の数を書く。
#   年ごとの不満度と闘争度はこの畳みに無い＝m2361/line_fg.py の rec の ① で別に読む。
set -euo pipefail
ARM=$1; WHICH=$2; INS=$3; REP=$4; COST=$5; SHA=$6; RC=$7; OUT=$8
H=$(cd "$(dirname "$0")" && pwd); ROOT=$(cd "$H/../../.." && pwd)
case $WHICH in M) P="a:1,2,3,4,5 b:6,7,8,9,10" ;; S11) P="c:11,12,13,14,15 d:16,17,18,19,20" ;; *) echo "M か S11"; exit 2 ;; esac
[ ${#SHA} = 40 ] || { echo "sha は 40 桁"; exit 2; }
mkdir -p "$OUT"; export POST_POOL=${POST_POOL:-3} PYTHONUTF8=1 POST_PLACES="$(cygpath -m "$ROOT")/PriceOfBread.SimCore/places.json"
for p in $P; do
  g=${p%%:*}; n="$OUT/${ARM}_$g"
  python -I -X utf8 "$(cygpath -m "$H")/post.py" "$INS" "$n" "${p#*:}" > "$n.log"
  cp "$REP" "${n}_b.txt"; cp "$COST" "${n}_cost.txt"; { echo "rc=$RC 手元の腕 head=$SHA"; cat "$n.log"; } > "${n}_info.txt"; rm "$n.log"
done
echo "$ARM $WHICH 済み → $OUT"
