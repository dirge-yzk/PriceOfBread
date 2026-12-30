#!/usr/bin/env bash
# (2410) 海の荷の線の読みを 1 回で：畳み 4 つ（済んだ物は飛ばす）→ 読み。post_arms.sh の lines の dp_read の替わり。
#   bash scripts/instruments/c383sea/read_sea.sh <線の M の生> <線の S11 の生> <M の成績表> <S11 の成績表> <畳みの置き場（D: の作業フォルダ）> <読みの書き出し先>
#   基準は環境 BASE（既定 D:/PoB_work/keep_2409）の base_ins と a11。基準の畳みは <畳みの置き場>/sb_M・sb_S11。糸の数は POST_POOL（既定 5）。1 つ約 1 分・置き場は 4 つで約 50MB
set -u
MI=$1; SI=$2; MC=$3; SC=$4; F=$5; O=$6; B=${BASE:-D:/PoB_work/keep_2409}; H="$(cd "$(dirname "$0")" && pwd -W)"; PY="python -I -X utf8"; export POST_POOL=${POST_POOL:-5}
fold() { [ -f "$2/ok" ] || { $PY "$H/fold_sea.py" "$1" "$2" > "$2.log" 2>&1 && echo ok > "$2/ok"; } || { echo "畳みが止まった $1（$2.log）"; exit 2; }; }
mkdir -p "$F" "$(dirname "$O")"
fold "$B/base_ins" "$F/sb_M"; fold "$B/a11" "$F/sb_S11"; fold "$MI" "$F/ss_M"; fold "$SI" "$F/ss_S11"
$PY "$H/sea_read.py" "$F/ss_M" "$F/ss_S11" --base "$F/sb_M" "$F/sb_S11" --cost "$MC.cost" "$SC.cost" > "$O" 2>&1; rc=$?
echo "sea_read rc=$rc（1＝止める線・2＝決められない・3＝計算量が未読・0＝当たらない。L2 は全試験と突然変異の表）"; tail -3 "$O"; exit $rc
