#!/usr/bin/env bash
# (spd1201) savetest と leakhunt の出力が〈違い無し〉かを判定する 1 か所（split_suite.sh が呼ぶ・split_selftest.sh が見本で確かめる）。
#   bash saveleak_ok.sh <savetest.txt> <leakhunt.txt>    よい＝0（何も出さない）・悪い＝1（STOP の行を出す）
#   判定は ident_check.py の cmp_saveleak と同じ：
#     savetest＝空でない最後の行が「savetest OK」で始まり、「値の違い」を含む行が全て「値の違い 0・」を含む。
#     leakhunt＝「保存則違反なし」「人口 0四半期」「基礎貨幣 0四半期」が全てある。
#   ファイルが無い・空も悪い（出力の前で止まった回を通さない）。
S=${1:?savetest.txt}; L=${2:?leakhunt.txt}; bad=0
SLAST=$(grep -v '^[[:space:]]*$' "$S" 2>/dev/null | tail -1)
case "$SLAST" in "savetest OK"*) SOK=1 ;; *) SOK=0 ;; esac
if grep '値の違い' "$S" 2>/dev/null | grep -vq '値の違い 0・'; then SOK=0; fi
[ $SOK = 1 ] || { echo "STOP savetest が OK でない（最後の行が savetest OK で始まらないか、値の違いが 0 でないか、出力が無い）"; bad=1; }
if grep -q '保存則違反なし' "$L" 2>/dev/null && grep -q '人口 0四半期' "$L" && grep -q '基礎貨幣 0四半期' "$L"; then :; else echo "STOP leakhunt が保存則違反なしで終わっていない（か、出力が無い）"; bad=1; fi
exit $bad
