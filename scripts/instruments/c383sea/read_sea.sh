#!/usr/bin/env bash
# (2410) 海の荷の線の読みを 1 回で：畳み 4 つ（済んだ物は飛ばす）→ 読み。post_arms.sh の lines の dp_read の替わり。
#   bash scripts/instruments/c383sea/read_sea.sh <線の M の生> <線の S11 の生> <M の成績表> <S11 の成績表> <畳みの置き場（D: の作業フォルダ）> <読みの書き出し先>
#   基準は環境 BASE（既定 D:/PoB_work/keep_2409）の base_ins と a11。基準の畳みは <畳みの置き場>/sb_M・sb_S11。糸の数は POST_POOL（既定 5）。1 つ約 1 分・置き場は 4 つで約 50MB
#   畳みを飛ばすのは、置き場の ok の道と生の印（在る nation_s*.tsv の名・大きさ・更新時刻）が今の生と同じ時だけ（check_fold.sh が両側を確かめる）
set -u
MI=$1; SI=$2; MC=$3; SC=$4; F=$5; O=$6; B=${BASE:-D:/PoB_work/keep_2409}; H="$(cd "$(dirname "$0")" && pwd -W)"; PY="python -I -X utf8"; export POST_POOL=${POST_POOL:-5}
# (2415)(2419) 畳みの印 ok に〈生の道＋在る nation_s*.tsv の名・大きさ・更新時刻〉を書く。同じ道で同じ印なら飛ばし、違えば（測り直した・別の生）畳み直す。
#   S11 の生（種 11〜20）は nation_s1 が無いので、名に決め打ちせず在る物を全部印にする。1 本も無ければ印が作れない＝終了 2。前の形の印は 1 度だけ畳み直す。
fold() {
  local S T; T="$(cd "$1" 2>/dev/null && stat -c '%n %s %Y' nation_s*.tsv 2>/dev/null | LC_ALL=C sort)"
  [ -n "$T" ] || { echo "畳めない $1：nation_s*.tsv が 1 本も無い"; exit 2; }
  S="$1 $(echo "$T" | tr '\n' ' ')"
  [ -f "$2/ok" ] && [ "$(cat "$2/ok")" = "$S" ] && return 0
  rm -f "$2/ok"; mkdir -p "$2"
  $PY "$H/fold_sea.py" "$1" "$2" > "$2.log" 2>&1 && echo "$S" > "$2/ok" || { echo "畳みが止まった $1（$2.log）"; exit 2; }
}
mkdir -p "$F" "$(dirname "$O")"
fold "$B/base_ins" "$F/sb_M"; fold "$B/a11" "$F/sb_S11"; fold "$MI" "$F/ss_M"; fold "$SI" "$F/ss_S11"
$PY "$H/sea_read.py" "$F/ss_M" "$F/ss_S11" --base "$F/sb_M" "$F/sb_S11" --cost "$MC.cost" "$SC.cost" > "$O" 2>&1; rc=$?
echo "sea_read rc=$rc（1＝止める線・2＝決められない・3＝計算量が未読・0＝当たらない。L2 は全試験と突然変異の表）"; tail -3 "$O"; exit $rc
