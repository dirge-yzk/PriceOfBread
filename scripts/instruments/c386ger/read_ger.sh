#!/usr/bin/env bash
# (2421) 線 c386ger の読みの口（畳み 4 回＋読み 1 回・合わせて数分）：bash scripts/instruments/c386ger/read_ger.sh <M の生> <M の成績表> <S11 の生か -> <S11 の成績表か -> <出力の置き場>
#   基線の生は D:/PoB_work/keep_2420（base_ins・a11）・基線の成績表は m2420。出力＝<置き場>/read_ger.txt・畳んだ物は <置き場>/fold_*。S11 が - なら種 1〜10 だけの先読み。終了の番号は read_ger.py の頭のとおり（畳みの失敗と、読み手が〈終了 N：〉の行を出さずに落ちた時は 2）。畳みは、生の道か disc_s の大きさと時刻が前と違えばやり直す
export PYTHONUTF8=1; MI=$1; MC=$2; SI=$3; SC=$4; O=$5; H="$(cd "$(dirname "$0")" && pwd -W 2>/dev/null || pwd)"; PY="python -I -X utf8"; B=${BASEKEEP:-D:/PoB_work/keep_2420}; mkdir -p "$O"
f() { local K; K="$1 $(ls -l --time-style=+%s "$1"/disc_s*.tsv 2>/dev/null | cksum)"; [ -s "$O/$2/chk.tsv" ] && [ "$(cat "$O/$2.ok" 2>/dev/null)" = "$K" ] || { rm -f "$O/$2.ok"; $PY "$H/fold_ger.py" "$1" "$O/$2" > "$O/$2.log" 2>&1 && echo "$K" > "$O/$2.ok"; } || { echo "決められない：$1 の畳みの失敗（$O/$2.log）" | tee "$O/read_ger.txt"; exit 2; }; }
f $B/base_ins fold_baseM; f $MI fold_lineM; BS=-; LS=-
[ "$SI" = - ] || { f $B/a11 fold_baseS; f $SI fold_lineS; BS=$O/fold_baseS; LS=$O/fold_lineS; }
$PY "$H/read_ger.py" $O/fold_baseM $BS $O/fold_lineM $LS $MC $SC > "$O/read_ger.txt" 2>&1; RC=$?
grep -q "終了 $RC：" "$O/read_ger.txt" || { [ $RC = 2 ] || echo "決められない：読み手が〈終了 $RC：〉の行を出さずに番号 $RC で落ちた（採らないの 1 と読まない）" >> "$O/read_ger.txt"; RC=2; }
tail -2 "$O/read_ger.txt"; echo "read_ger rc=$RC"; exit $RC
