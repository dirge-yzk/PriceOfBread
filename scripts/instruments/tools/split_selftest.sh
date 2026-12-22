#!/usr/bin/env bash
# (spd1201) suite/filters.sh の SPLIT_NAMES と split_filter（記録用の試験の組をプロセスに分ける形）の自己試験。
#   bash split_selftest.sh [filters.sh のパス]              段 1（字だけ・数秒）
#   ART=<既にビルドした artifacts> bash split_selftest.sh   段 2（--list-tests の数・名の重なり）と突然変異 μ1〜μ3 も回す（ビルドはしない）
#   段 1：既定は H1 H2 I1 I2 T1 T2 R・POB_SPLIT=2 は H R で split_filter H／R が旧の FILTER_H／FILTER_R と同じ字・組どうしと重い組でクラスが重ならない・R が全ての組のクラスを外す。
#   段 2：名ごとの --list-tests の和＝Category!=FullLength の数・名が 2 つ以上の部分に出ない・空の部分が無い（既定と POB_SPLIT=2 の両方）。
#   突然変異：μ1＝I1 のクラスを I2 にも足す・μ2＝R の外す字から 1 クラス落とす・μ3＝I2 を空にする。どれも段 2 で赤になること。全部期待どおりなら 0。
#   段 S：suite/saveleak_ok.sh（savetest と leakhunt で止める判定）が正常な出力の見本 2 つ（saveleak_fixtures/・c160lw と c160im の写し）で止まらず、値の違い 303・最後の行が OK でない・出力が無い・leakhunt の違反で止まること。
HERE="$(cd "$(dirname "$0")" && pwd)"; R="$(cd "$HERE/../../.." && pwd)"
export POB_ROOT="$R"   # (suite1222) filters.sh が T1・T2 の自動の拾いで試験のソースを読む（突然変異の写しでも木の根を指す）
F="${1:-$R/scripts/instruments/suite/filters.sh}"
T="$(mktemp -d)"; trap 'rm -rf "$T"' EXIT
rc=0

stage1() {   # $1＝filters.sh。食い違いを字で返す（空＝よい）
  ( . "$1"
    bad=""
    [ "$SPLIT_NAMES" = "H1 H2 I1 I2 T1 T2 R" ] || bad="$bad 既定の名[$SPLIT_NAMES]"
    dup=$(printf '%s\n' $HEAVY_CLASSES $SPLIT_I1 $SPLIT_I2 $SPLIT_T1 $SPLIT_T2 | sort | uniq -d | tr '\n' ' ')
    [ -z "$dup" ] || bad="$bad 組の重なり[$dup]"
    rf="$(split_filter R)"
    for c in $HEAVY_CLASSES $SPLIT_I1 $SPLIT_I2 $SPLIT_T1 $SPLIT_T2; do
      case "$rf" in *"FullyQualifiedName!~PriceOfBread.Tests.$c."*) ;; *) bad="$bad R が外さない[$c]" ;; esac
    done
    # (suite1222) 記録用のクラス（Collection("Instruments")・桁 0 の class）で、どの組にも名の無い物が 0（filters.sh の拾いと別の字で数える）
    all=" $HEAVY_CLASSES $SPLIT_I1 $SPLIT_I2 $SPLIT_T1 $SPLIT_T2 "; miss=""
    for c in $(grep -rh --include=*.cs -A4 'Collection("Instruments")' "$POB_ROOT/PriceOfBread.Tests" | grep -o '^\(public \|internal \)\?\(sealed \|static \)*class [A-Za-z0-9_]*' | sed 's/.*class //'); do
      case "$all" in *" $c "*) ;; *) miss="$miss $c" ;; esac
    done
    [ -z "$miss" ] || bad="$bad 組に無い記録用のクラス[$miss]"
    split_filter nosuch > /dev/null 2>&1 && bad="$bad 知らない名で 0"
    POB_SPLIT=2; . "$1"
    [ "$SPLIT_NAMES" = "H R" ] || bad="$bad POB_SPLIT=2 の名[$SPLIT_NAMES]"
    [ "$(split_filter H)" = "$FILTER_H" ] || bad="$bad 旧H"
    [ "$(split_filter R)" = "$FILTER_R" ] || bad="$bad 旧R"
    printf '%s' "$bad" )
}
cnt_names() { ( cd "$R" && dotnet test PriceOfBread.Tests -c Release --artifacts-path "$ART" --no-build --list-tests --filter "$1" 2>/dev/null | grep "^    " ); }
stage2() {   # $1＝filters.sh・$2＝POB_SPLIT の値（空なら既定）。食い違いを字で返す（空＝よい）
  ( [ -n "$2" ] && POB_SPLIT=$2; . "$1"
    cnt_names "Category!=FullLength" | sort > "$T/all.txt"
    : > "$T/parts.txt"; empty=""; desc=""
    for n in $SPLIT_NAMES; do
      cnt_names "$(split_filter $n)" | sort -u > "$T/p_$n.txt"
      k=$(wc -l < "$T/p_$n.txt"); desc="$desc $n=$k"; [ "$k" = 0 ] && empty="$empty $n"
      cat "$T/p_$n.txt" >> "$T/parts.txt"
    done
    a=$(sort -u "$T/all.txt" | wc -l); s=$(wc -l < "$T/parts.txt"); u=$(sort -u "$T/parts.txt" | wc -l)
    bad=""
    [ -z "$empty" ] || bad="$bad 空[$empty]"
    [ "$s" = "$u" ] || bad="$bad 重なり $((s-u))"
    [ "$u" = "$a" ] || bad="$bad 和 $u≠全体 $a"
    echo "  ($2${2:+ }数$desc・和 $s・全体 $a)" >&2
    printf '%s' "$bad" )
}

d="$(stage1 "$F")"
if [ -z "$d" ]; then echo "通る：段 1 字"; else echo "赤：段 1 ＝$d"; rc=1; fi
# 段 1 の突然変異 μ4：T1・T2 の自動の拾いを空にした写し（尾に新しいクラスが落ちる形）で段 1 が赤になること
python -I -X utf8 - "$F" "$T/m4.sh" <<'EOF4'
import sys
s = open(sys.argv[1], encoding='utf-8', newline='').read()
a = 'for _c in $(_instr_classes); do'
assert s.count(a) == 1
open(sys.argv[2], 'w', encoding='utf-8', newline='').write(s.replace(a, 'for _c in ; do'))
EOF4
d4="$(stage1 "$T/m4.sh")"
if [ -n "$d4" ]; then echo "通る：μ4（自動の拾いなし）は赤（$d4）"; else echo "赤：μ4 が通ってしまった"; rc=1; fi

# 段 S：savetest と leakhunt で止める判定（suite/saveleak_ok.sh）を見本で確かめる（見本は c160lw・c160im の正常な出力の写し）
OKS="$R/scripts/instruments/suite/saveleak_ok.sh"; FX="$HERE/saveleak_fixtures"
for k in lw im; do
  if bash "$OKS" "$FX/savetest_$k.txt" "$FX/leakhunt_$k.txt" > /dev/null; then echo "通る：段 S 正常な出力（$k）で止まらない"; else echo "赤：段 S 正常な出力（$k）で止まった"; rc=1; fi
done
sed 's/$//' "$FX/savetest_lw.txt" > "$T/st_crlf.txt"   # 本物の measure.sh の出力は CRLF（見本は LF で置く決まり）
if bash "$OKS" "$T/st_crlf.txt" "$FX/leakhunt_lw.txt" > /dev/null; then echo "通る：段 S 正常な出力（CRLF）で止まらない"; else echo "赤：段 S 正常な出力（CRLF）で止まった"; rc=1; fi
sed 's/値の違い 0・/値の違い 303・/' "$FX/savetest_lw.txt" > "$T/st_303.txt"
grep -v '^[[:space:]]*$' "$FX/savetest_lw.txt" | sed '$d' > "$T/st_cut.txt"
sed 's/保存則違反なし/保存則違反あり/' "$FX/leakhunt_lw.txt" > "$T/lh_bad.txt"
for c in "st_303.txt:leakhunt_lw.txt:値の違い 303" "st_cut.txt:leakhunt_lw.txt:最後の行が OK でない" "nosuch.txt:leakhunt_lw.txt:savetest の出力が無い" "savetest_lw.txt:lh_bad.txt:leakhunt の違反" "savetest_lw.txt:nosuch.txt:leakhunt の出力が無い"; do
  s=${c%%:*}; rest=${c#*:}; l=${rest%%:*}; why=${rest#*:}
  sp="$T/$s"; [ -f "$sp" ] || sp="$FX/$s"; [ "$s" = nosuch.txt ] && sp="$T/nosuch.txt"
  lp="$T/$l"; [ -f "$lp" ] || lp="$FX/$l"; [ "$l" = nosuch.txt ] && lp="$T/nosuch.txt"
  if bash "$OKS" "$sp" "$lp" > /dev/null; then echo "赤：段 S（$why）で止まらない"; rc=1; else echo "通る：段 S（$why）で止まる"; fi
done

# 段 D：split_suite.sh の空回し（SKIPFULL=0）で、saveleak.sh の代わりが書く物と前の回の出力に対して STOP が正しく出るか。
#   dotnet の代わり（--list-tests は全体＝名の数・各名 1 本を返す）と saveleak.sh の代わり（SL_MODE＝ok なら正常な見本を写す・none なら何も書かない）を置く。
#   D1：正常 → STOP の行が無い。D2：前の回の OK を先に置き、代わりは何も書かない → STOP が出る。D3（突然変異）：前の回の出力を消す行を外した写しで D2 → STOP が出ない（＝消す行が効いている）。
dryS() {   # $1＝split_suite.sh $2＝名 $3＝SL_MODE $4＝前の回の OK を置くか（1/0）。出力＝$T/s_$2/wk/suite.txt
  local D="$T/s_$2"; mkdir -p "$D/r/scripts/instruments/suite" "$D/bin" "$D/wk"
  cp "$1" "$D/r/scripts/instruments/suite/split_suite.sh"
  cp "$R/scripts/instruments/suite/split_one.sh" "$R/scripts/instruments/suite/saveleak_ok.sh" "$R/scripts/instruments/suite/trx_sum.py" "$D/r/scripts/instruments/suite/"
  cat > "$D/r/scripts/instruments/saveleak.sh" <<'EOS'
#!/usr/bin/env bash
[ "$SL_MODE" = ok ] && { cp "$SL_FX/savetest_lw.txt" "$POB_WORK/savetest.txt"; cp "$SL_FX/leakhunt_lw.txt" "$POB_WORK/leakhunt.txt"; }
exit 0
EOS
  cat > "$D/bin/dotnet" <<'EOS'
#!/usr/bin/env bash
f=""; lt=0; prev=""
for a in "$@"; do [ "$prev" = --filter ] && f="$a"; [ "$a" = --list-tests ] && lt=1; prev="$a"; done
if [ $lt = 1 ]; then case "$f" in "Category!=FullLength") n=$STUB_T_N ;; *) n=1 ;; esac; i=0; while [ $i -lt $n ]; do echo "    t$i"; i=$((i+1)); done; fi
exit 0
EOS
  chmod +x "$D/bin/dotnet"
  [ "$4" = 1 ] && { cp "$FX/savetest_lw.txt" "$D/wk/savetest.txt"; cp "$FX/leakhunt_lw.txt" "$D/wk/leakhunt.txt"; }
  ( cd "$D/r" && git init -q . 2>/dev/null )
  PATH="$D/bin:$PATH" STUB_T_N="$( . "$F"; echo $SPLIT_NAMES | wc -w )" SL_MODE="$3" SL_FX="$FX" SKIPSCAN=1 SKIPINS=1 SKIPFULL=0 FILTERS_SH="$F" ART="$D/art" \
    bash "$D/r/scripts/instruments/suite/split_suite.sh" "$D/wk" > /dev/null 2>&1
}
SS="$R/scripts/instruments/suite/split_suite.sh"
dryS "$SS" d1 ok 0; if grep -q '^STOP savetest\|^STOP leakhunt' "$T/s_d1/wk/suite.txt"; then echo "赤：段 D1 正常な出力で STOP が出た"; rc=1; else echo "通る：段 D1 正常な出力で STOP が出ない"; fi
dryS "$SS" d2 none 1; if grep -q '^STOP savetest' "$T/s_d2/wk/suite.txt" && grep -q '^STOP leakhunt' "$T/s_d2/wk/suite.txt"; then echo "通る：段 D2 前の回の OK だけが残る時に STOP が出る"; else echo "赤：段 D2 前の回の OK で通ってしまった"; rc=1; fi
grep -q 'rm -f $WK/savetest.txt $WK/leakhunt.txt;' "$SS" || { echo "赤：段 D3 消す行が見つからない（突然変異を作れない）"; rc=1; }
sed 's/rm -f $WK\/savetest.txt $WK\/leakhunt.txt; //' "$SS" > "$T/ss_mut.sh"
dryS "$T/ss_mut.sh" d3 none 1; if grep -q '^STOP savetest' "$T/s_d3/wk/suite.txt"; then echo "赤：段 D3 消す行を外しても STOP が出た（D2 が消す行を見ていない）"; rc=1; else echo "通る：段 D3 消す行を外すと D2 の型が通ってしまう＝消す行が効いている"; fi

# 段 E：終わりの trap（suite.done）が、最後まで走っていない終わり（SUITEDONE の行が無いのに rc 0＝合図で止められた形）を OK にしない。
trapE() {   # $1＝名 $2＝suite.txt に書く行（空なら何も書かない）。suite.done の 1 行を返す
  local D="$T/s_$1"; mkdir -p "$D"; [ -z "$2" ] || echo "$2" > "$D/suite.txt"
  ( WK="$D"; eval "$(grep '^trap ' "$SS")"; exit 0 ) 2>/dev/null; cat "$D/suite.done"
}
e1="$(trapE e1 "")"; case "$e1" in *"rc=143"*RED*) echo "通る：段 E1 最後まで走っていない終わりは RED" ;; *) echo "赤：段 E1 最後まで走っていない終わりが OK になる（$e1）"; rc=1 ;; esac
e2="$(trapE e2 "SUITEDONE 2026-12-22 00:00:00")"; case "$e2" in *"rc=0"*OK*) echo "通る：段 E2 最後まで走った終わりは OK" ;; *) echo "赤：段 E2 最後まで走った終わりが OK でない（$e2）"; rc=1 ;; esac

if [ -n "$ART" ]; then
  for m in "" 2; do
    d="$(stage2 "$F" "$m")"
    if [ -z "$d" ]; then echo "通る：段 2（POB_SPLIT=${m:-既定}）"; else echo "赤：段 2（POB_SPLIT=${m:-既定}）＝$d"; rc=1; fi
  done
  # 突然変異（filters.sh の写しを直して段 2 が赤になることを見る）
  first=$( . "$F"; echo ${SPLIT_I1%% *} )
  python -I -X utf8 - "$F" "$T/m1.sh" "$T/m2.sh" "$T/m3.sh" "$first" <<'EOF'
import sys
src, m1, m2, m3, first = sys.argv[1:6]
s = open(src, encoding='utf-8', newline='').read()
a = 'SPLIT_I2="'
assert s.count(a) == 1
open(m1, 'w', encoding='utf-8', newline='').write(s.replace(a, a + first + ' '))
b = '_split_not "$HEAVY_CLASSES $SPLIT_I1 $SPLIT_I2 $SPLIT_T1 $SPLIT_T2"'
assert s.count(b) == 1
open(m2, 'w', encoding='utf-8', newline='').write(s.replace(b, '_split_not "$HEAVY_CLASSES ${SPLIT_I1#* } $SPLIT_I2 $SPLIT_T1 $SPLIT_T2"'))
import re
open(m3, 'w', encoding='utf-8', newline='').write(re.sub(r'SPLIT_I2="[^"]*"', 'SPLIT_I2="NoSuchClassForSelftest"', s, count=1))
EOF
  for m in 1 2 3; do
    d="$(stage2 "$T/m$m.sh" "")"
    if [ -n "$d" ]; then echo "通る：μ$m は赤（$d）"; else echo "赤：μ$m が通ってしまった"; rc=1; fi
  done
else
  echo "（段 2 と突然変異は ART を渡した時だけ）"
fi
exit $rc
