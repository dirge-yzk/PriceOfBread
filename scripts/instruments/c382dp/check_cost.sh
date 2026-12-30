#!/usr/bin/env bash
# (2415) dp_read.py の --cost の両方の経路の確かめ。使い方：bash check_cost.sh <M の生> <S11 の生> <M の .cost> <S11 の .cost> [<畳みの置き場>]
#   渡す側＝終了 0（保留の線に当たらない時）と〈線 7：推定〉の行／渡さない側＝終了 2 と〈--cost が無い〉の行。違えば 1 で終わる。
M="${1:?M の生}"; S="${2:?S11 の生}"; CM="${3:?M の .cost}"; CS="${4:?S11 の .cost}"; F="${5:-}"
H="$(dirname "$0")/dp_read.py"; FO=(); [ -n "$F" ] && FO=(--fold "$F")
O1="$(python -I -X utf8 "$H" "$M" "$S" --cost "$CM" "$CS" "${FO[@]}")"; R1=$?
O2="$(python -I -X utf8 "$H" "$M" "$S" "${FO[@]}")"; R2=$?
OK=0
echo "$O1" | grep -q '^線 7：推定' || { echo '赤：渡す側に線 7 の行が無い'; OK=1; }
echo "$O2" | grep -q '^線 7：--cost が無い' || { echo '赤：渡さない側に〈--cost が無い〉の行が無い'; OK=1; }
[ "$R2" = 2 ] || { echo "赤：渡さない側の終了が $R2（2 のはず）"; OK=1; }
[ "$R1" != 2 ] || { echo '赤：渡す側が 2（決められない）で終わった'; OK=1; }
[ $OK = 0 ] && echo "通る：渡す側 終了 $R1・渡さない側 終了 $R2"
exit $OK
