#!/usr/bin/env bash
# (2413) 国のお金の束の読みを 1 回で：畳み 4 つ（印の生が同じ物は飛ばす）→ 読み。post_arms.sh の lines の read_sea の替わり。
#   bash scripts/instruments/c384rep/read_rep.sh <線の M の生> <線の S11 の生> <M の成績表> <S11 の成績表> <畳みの置き場（D: の作業フォルダ）> <読みの書き出し先>
#   基準は環境 BASE（既定 D:/PoB_work/keep_2412）の base_ins と a11。糸の数は POST_POOL（既定 5）。4 つで約 2 分・置き場は約 250MB
#   終了 0＝止める線に当たらない・1＝当たった・2＝決められない・3＝内だが、訳を読むまで採らない（か arms52 の読む線）
set -u
MI=$1; SI=$2; MC=$3; SC=$4; F=$5; O=$6; B=${BASE:-D:/PoB_work/keep_2412}; H="$(cd "$(dirname "$0")" && pwd -W)"; PY="python -I -X utf8"; export POST_POOL=${POST_POOL:-5}
mkdir -p "$F" "$(dirname "$O")"
fold() { $PY "$H/fold.py" "$1" "$F/$2" "$3" "$4" >> "$F/fold.log" 2>&1 || { echo "決められない：畳みが止まった $1（$F/fold.log）" | tee "$O"; exit 2; }; }
fold "$B/base_ins" base 1 10; fold "$B/a11" base 11 20; fold "$MI" line 1 10; fold "$SI" line 11 20
$PY "$H/read_rep.py" "$MI" "$SI" "$MC" "$SC" "$F" --base "$B/base_ins" "$B/a11" "$H/../../../measurements/b10_20261230_m2412_ins" "$H/../../../measurements/b10s11_20261230_m2412_ins" > "$O" 2>&1; rc=$?
echo "read_rep rc=$rc（0＝止める線に当たらない・1＝当たった・2＝決められない・3＝訳を読むまで採らない）"; tail -3 "$O"; exit $rc
