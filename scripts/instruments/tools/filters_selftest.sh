#!/usr/bin/env bash
# (1461) c157zf：suite/filters.sh の自己試験。
#   bash filters_selftest.sh [filters.sh のパス]            段 1（字）と突然変異 μ3〜μ5 だけ（数秒）
#   ART=<既にビルドした artifacts> bash filters_selftest.sh   段 2（--list-tests の数）も回す（ビルドはしない・1〜2 分）
#   段 1：pob_filter の返す字・終了コード・FILTER_H・FILTER_R を、手で書いた期待 filters_selftest.txt と比べる。
#   段 2：関数の束の数＝〈Category!=FullLength&(手書きの字)〉の数。足し方（束|自分のクラス）で FullLength が束の側だけ外れることも数で見る。
#   突然変異：filters.sh の写しを直して同じ段を回し、赤になることを見る。全部期待どおりなら 0。
#   (1475)：㊴ の束も pob_filter ins を呼ぶこと・手書きの字そのままとの差が FullLength の本数だけであること・μ1（ins から 1 つ落とす）・μ8（㊴ の呼びを手書きへ戻す）を足した。
#   (1475)：段 3＝split_suite.sh の空回し（束の字が --filter の引数 1 つで届く・走査の束の数 0 で STOP）・μ9（STOP を消す）・μ10（| で切る）・μ11（引用符を外す）。
#   (1469)：split_suite.sh（SPLIT_SUITE=<パス> で差し替え）の走査の束が pob_filter scan を呼ぶこと・μ6（scan から 1 クラス落とす）・μ7（呼びを手書きへ戻す）を足した。
#   (1481)：ins の束に DiscoveryContactMechanism・段 2 に〈古い 7 個の字からの増え＝hand_ins_delta〉・μ13（それを落とす）。μ1 の差し替え先を今の行へ。
#   (1481)：段 3 に〈㊴ の束の list-tests が 0 なら STOP〉の空回し・μ12（その STOP を消す）を足した。㊴ の束の字が届く呼びは 2 回（list-tests と本番）。
HERE="$(cd "$(dirname "$0")" && pwd)"; R="$(cd "$HERE/../../.." && pwd)"
F="${1:-$R/scripts/instruments/suite/filters.sh}"; X="$HERE/filters_selftest.txt"
SS="${SPLIT_SUITE:-$R/scripts/instruments/suite/split_suite.sh}"   # (1469) 走査の束の呼び手（関数を 1 か所だけ呼び、手書きの字を持たない）
T="$(mktemp -d)"; trap 'rm -rf "$T"' EXIT
rc=0
hand() { grep -P "^$1\t" "$X" | cut -f2-; }

actual() {   # $1＝filters.sh。期待と同じ形（鍵<TAB>値）で出す。別のシェルで読む＝この台本の変数を汚さない
  ( . "$1"
    printf 'fixed28\t%s\n' "$(pob_filter fixed28 2>/dev/null)"
    printf 'scan\t%s\n' "$(pob_filter scan 2>/dev/null)"
    printf 'ins\t%s\n' "$(pob_filter ins 2>/dev/null)"
    printf 'fixed28+scan\t%s\n' "$(pob_filter fixed28 scan 2>/dev/null)"
    o="$(pob_filter nosuch 2>/dev/null)"; printf 'unknown\trc=%s out=[%s]\n' "$?" "$o"
    o="$(pob_filter 2>/dev/null)"; printf 'none\trc=%s out=[%s]\n' "$?" "$o"
    printf 'FILTER_H\t%s\n' "$FILTER_H"
    printf 'FILTER_R\t%s\n' "$FILTER_R" )
}
stage1() {   # $1＝filters.sh。食い違った鍵を並べる（空＝一致）
  actual "$1" > "$T/act.txt"
  grep -v '^#' "$X" | grep -v '^hand_' > "$T/exp.txt"
  diff "$T/exp.txt" "$T/act.txt" | grep '^[<>]' | cut -f1 | cut -c3- | sort -u | tr '\n' ' '
}
cnt() { ( cd "$R" && dotnet test PriceOfBread.Tests -c Release --artifacts-path "$ART" --no-build --list-tests --filter "$1" 2>/dev/null | grep -c "^    " ); }

# 段 1
d="$(stage1 "$F")"
if [ -z "$d" ]; then echo "通る：段 1 字が期待と一致（$(grep -vc '^#\|^hand_' "$X") 行）"; else echo "赤：段 1 食い違い＝$d"; rc=1; fi
ss_bad() {   # $1＝split_suite.sh。食い違いを字で返す（空＝よい）
  local n b
  for b in scan ins; do n=$(grep -cF -- "\$(pob_filter $b" "$1"); [ "$n" = 1 ] || printf '%s の関数の呼びが %s か所 ' "$b" "$n"; done
  if grep -qF -- "$(hand hand_scan)" "$1" || grep -qF -- "$(hand hand_scan_old)" "$1"; then printf '手書きの走査の字が残る '; fi   # (1475) 12 クラスの字と、古い 10 クラスの字のどちらも
  if grep -qF -- "$(hand hand_ins)" "$1" || grep -qF -- "$(hand hand_ins_old)" "$1"; then printf '手書きの ㊴ の字が残る '; fi   # (1475)・(1481) 8 個の字と、古い 7 個の字のどちらも
}
d="$(ss_bad "$SS")"
if [ -z "$d" ]; then echo "通る：段 1 split_suite.sh の走査の束と ㊴ の束は pob_filter scan・ins を 1 か所ずつ呼び、手書きの字を持たない"; else echo "赤：段 1 split_suite.sh ← $d"; rc=1; fi

# 段 2
if [ -n "${ART:-}" ]; then
  if [ ! -d "$ART/bin/PriceOfBread.Tests" ]; then echo "赤：ART=$ART に PriceOfBread.Tests の成果物が無い"; rc=1
  else
    for b in fixed28 scan ins; do
      n=$(cnt "$( . "$F"; pob_filter $b)"); h=$(cnt "Category!=FullLength&($(hand hand_$b))"); w=$(cnt "$(hand hand_$b)"); fl=$(cnt "Category=FullLength&($(hand hand_$b))")
      eval "N_$b=$n; H_$b=$h"
      if [ "$n" = "$h" ] && [ "$n" -gt 0 ] && [ "$((w-n))" = "$fl" ]; then echo "通る：段 2 $b 関数 $n＝手書き（FullLength を外した形）$h・手書きの字そのまま $w（差 $((w-n))＝手書きの束の FullLength $fl 本）"
      else echo "赤：段 2 $b 関数 $n≠手書き $h か、手書きの字そのまま $w との差が FullLength $fl 本でない"; rc=1; fi
    done
    O_ins=$(cnt "Category!=FullLength&($(hand hand_ins_old))"); dl=$(hand hand_ins_delta)   # (1481) 数の予言：古い 7 個の字からの増え
    if [ "$((N_ins - O_ins))" = "$dl" ] && [ "$O_ins" -gt 0 ]; then echo "通る：段 2 ins の増え $N_ins−$O_ins（古い 7 個の字・FullLength を外した形）＝$dl（予言）"
    else echo "赤：段 2 ins の増え $N_ins−$O_ins≠$dl（予言）"; rc=1; fi
    c=$(cnt "FullyQualifiedName~ConservationTests"); cf=$(cnt "Category=FullLength&FullyQualifiedName~ConservationTests")
    j=$(cnt "$( . "$F"; pob_filter fixed28)|FullyQualifiedName~ConservationTests")
    if [ "$j" = "$((N_fixed28 + c))" ] && [ "$cf" -gt 0 ]; then echo "通る：段 2 足し方 fixed28|ConservationTests＝$j＝$N_fixed28＋$c（ConservationTests の FullLength $cf 本を含む）"
    else echo "赤：段 2 足し方 $j≠$N_fixed28＋$c（FullLength $cf）"; rc=1; fi
  fi
else echo "省いた：段 2（ART が無い＝--list-tests の数は比べていない）"; fi

# 段 3（(1475)）：split_suite.sh の空回し＝束の字が dotnet test の --filter の次の引数 1 つにそのまま届くか（引用符と | の扱い）・走査の束の数が 0 なら STOP するか。
#   split_suite.sh と split_one.sh の写しを使い捨てのフォルダに置き、PATH の先頭に dotnet の代わり（引数を 1 つずつ書き留め、--list-tests には数だけ返す）を置く。ビルドも試験も回らない。
#   本物の dotnet が同じ字を束として読むことは段 2 の数で見る（段 3 は字が届くまで）。
dry() {   # $1＝split_suite.sh（本物か写し） $2＝名 $3＝走査の束の --list-tests に返す数 $4＝㊴ の束の数（省けば 1）。出力＝$T/dry_$2（log.txt・wk/suite.txt・rc.txt）
  local D="$T/dry_$2"; mkdir -p "$D/r/scripts/instruments/suite" "$D/bin" "$D/wk"
  cp "$1" "$D/r/scripts/instruments/suite/split_suite.sh"; cp "$R/scripts/instruments/suite/split_one.sh" "$D/r/scripts/instruments/suite/split_one.sh"
  cat > "$D/bin/dotnet" <<'EOS'
#!/usr/bin/env bash
l="CALL"; f=""; lt=0; prev=""
for a in "$@"; do l="$l	[$a]"; [ "$prev" = --filter ] && f="$a"; [ "$a" = --list-tests ] && lt=1; prev="$a"; done
printf '%s\t\n' "$l" >> "$STUB_LOG"
if [ $lt = 1 ]; then
  case "$f" in "Category!=FullLength") n=${STUB_T_N:-2} ;; "$STUB_SCAN") n=$STUB_SCAN_N ;; "$STUB_INS") n=$STUB_INS_N ;; *) n=1 ;; esac   # (spd1201) 全体＝分ける名の数（各名に 1 本ずつ返すので和が合う）
  i=0; while [ $i -lt $n ]; do echo "    t$i"; i=$((i+1)); done
fi
exit 0
EOS
  chmod +x "$D/bin/dotnet"
  PATH="$D/bin:$PATH" STUB_LOG="$D/log.txt" STUB_SCAN="$(hand scan)" STUB_SCAN_N="$3" STUB_INS="$(hand ins)" STUB_INS_N="${4:-1}" STUB_T_N="$( . "$F"; echo $SPLIT_NAMES | wc -w )" SKIPSCAN=0 SKIPINS=0 SKIPFULL=1 FILTERS_SH="$F" ART="$D/art" \
    bash "$D/r/scripts/instruments/suite/split_suite.sh" "$D/wk" > /dev/null 2>&1
  echo $? > "$D/rc.txt"
}
nfilter() { grep -cF -- "$(printf '\t[--filter]\t[%s]\t' "$2")" "$1/log.txt"; }   # $1＝空回しのフォルダ $2＝字。その字が --filter の次の引数 1 つとして届いた呼びの数
dry_bad() {   # $1＝空回しのフォルダ（走査の数 1）。食い違いを字で返す（空＝よい）
  local a b; a=$(nfilter "$1" "$(hand scan)"); b=$(nfilter "$1" "$(hand ins)")
  [ "$a" = 2 ] || printf '走査の束の字が届いた呼びが %s 回（期待 2＝list-tests と本番） ' "$a"
  [ "$b" = 2 ] || printf '㊴ の束の字が届いた呼びが %s 回（期待 2＝list-tests と本番） ' "$b"
  grep -q '^SUITEDONE' "$1/wk/suite.txt" 2>/dev/null || printf '最後まで進まない '
  if grep -q '^STOP' "$1/wk/suite.txt" 2>/dev/null; then printf 'STOP が出た '; fi
}
zero_bad() {   # $1＝空回しのフォルダ（走査の数 0）。食い違いを字で返す（空＝よい）
  local a; a=$(nfilter "$1" "$(hand scan)")
  grep -q '^STOP 走査の束の list-tests が 0' "$1/wk/suite.txt" 2>/dev/null || printf 'STOP の行が無い '
  [ "$(cat "$1/rc.txt")" = 1 ] || printf '終了コードが %s ' "$(cat "$1/rc.txt")"
  [ "$a" = 1 ] || printf '走査の束の呼びが %s 回（期待 1＝list-tests だけ・本番は回さない） ' "$a"
  if grep -q '^SUITEDONE\|^㉘' "$1/wk/suite.txt" 2>/dev/null; then printf 'STOP の後へ進んだ '; fi
}
izero_bad() {   # (1481) $1＝空回しのフォルダ（走査の数 1・㊴ の数 0）。食い違いを字で返す（空＝よい）
  local a b; a=$(nfilter "$1" "$(hand scan)"); b=$(nfilter "$1" "$(hand ins)")
  grep -q '^STOP ㊴ の束の list-tests が 0' "$1/wk/suite.txt" 2>/dev/null || printf 'STOP の行が無い '
  [ "$(cat "$1/rc.txt")" = 1 ] || printf '終了コードが %s ' "$(cat "$1/rc.txt")"
  [ "$a" = 2 ] || printf '走査の束の呼びが %s 回（期待 2＝㊴ の前に済む） ' "$a"
  [ "$b" = 1 ] || printf '㊴ の束の呼びが %s 回（期待 1＝list-tests だけ・本番は回さない） ' "$b"
  if grep -q '^SUITEDONE\|^㊴ 計器の束' "$1/wk/suite.txt" 2>/dev/null; then printf 'STOP の後へ進んだ '; fi
}
dry "$SS" ok 1; d="$(dry_bad "$T/dry_ok")"
if [ -z "$d" ]; then echo "通る：段 3 空回し＝走査の束の字が --filter の引数 1 つで 2 回・㊴ の束の字も 2 回届く（dotnet の代わりが受けた呼び $(grep -c '^CALL' "$T/dry_ok/log.txt") 回）"; else echo "赤：段 3 空回し ← $d"; rc=1; fi
dry "$SS" zero 0; d="$(zero_bad "$T/dry_zero")"
if [ -z "$d" ]; then echo "通る：段 3 走査の束の list-tests が 0 の空回し＝STOP の行・終了コード 1・本番の呼び 0 回"; else echo "赤：段 3 走査の束 0 の空回し ← $d"; rc=1; fi
dry "$SS" izero 1 0; d="$(izero_bad "$T/dry_izero")"
if [ -z "$d" ]; then echo "通る：段 3 ㊴ の束の list-tests が 0 の空回し＝STOP の行・終了コード 1・本番の呼び 0 回（走査の束は 2 回とも済み）"; else echo "赤：段 3 ㊴ の束 0 の空回し ← $d"; rc=1; fi

# 突然変異（写しを直す・1 か所だけ当たることを確かめる）
mut() {   # $1＝名 $2＝説明 $3＝前の字 $4＝後の字
  python -I -X utf8 - "$F" "$T/mu_$1.sh" "$3" "$4" <<'EOP' || { echo "赤：$1 の差し替え先が 1 か所でない"; rc=1; return; }
import sys
s = open(sys.argv[1], 'rb').read(); a = sys.argv[3].encode('utf-8'); b = sys.argv[4].encode('utf-8')
if s.count(a) != 1: sys.exit(1)
open(sys.argv[2], 'wb').write(s.replace(a, b))
EOP
  d="$(stage1 "$T/mu_$1.sh")"
  if [ -n "$d" ]; then echo "$1 $2：赤を確認（段 1）← $d"; else echo "$1 $2：緑のまま（穴）"; rc=1; fi
}
mut μ3 "fixed28 から 1 クラス落とす" ' DerivedValueRatchetTests RetiredNameRosterTests"' ' DerivedValueRatchetTests"'
if [ -n "${ART:-}" ] && [ -n "${H_fixed28:-}" ] && [ -f "$T/mu_μ3.sh" ]; then
  n=$(cnt "$( . "$T/mu_μ3.sh"; pob_filter fixed28)")
  if [ "$n" != "$H_fixed28" ]; then echo "μ3 fixed28 から 1 クラス落とす：赤を確認（段 2）← 関数 $n≠手書き $H_fixed28"; else echo "μ3：段 2 は緑のまま（穴）"; rc=1; fi
fi
mut μ6 "scan から 1 クラス落とす" ' TerritoryTests RevoltIgnitionTests ' ' RevoltIgnitionTests '
if [ -n "${ART:-}" ] && [ -n "${H_scan:-}" ] && [ -f "$T/mu_μ6.sh" ]; then
  n=$(cnt "$( . "$T/mu_μ6.sh"; pob_filter scan)")
  if [ "$n" != "$H_scan" ]; then echo "μ6 scan から 1 クラス落とす：赤を確認（段 2）← 関数 $n≠手書き $H_scan"; else echo "μ6：段 2 は緑のまま（穴）"; rc=1; fi
fi
# (1475) μ1：ins の束から 1 つ落とす
mut μ1 "ins の束から 1 つ落とす" ' SecessionTreasuryShare ' ' '
if [ -n "${ART:-}" ] && [ -n "${H_ins:-}" ] && [ -f "$T/mu_μ1.sh" ]; then
  n=$(cnt "$( . "$T/mu_μ1.sh"; pob_filter ins)")
  if [ "$n" != "$H_ins" ]; then echo "μ1 ins の束から 1 つ落とす：赤を確認（段 2）← 関数 $n≠手書き $H_ins"; else echo "μ1：段 2 は緑のまま（穴）"; rc=1; fi
fi
# (1481) μ13：ins の束から DiscoveryContactMechanism を落とす（段 2 は数の予言でも見る）
mut μ13 "ins の束から DiscoveryContactMechanism を落とす" ' DiscoveryContactMechanism"' '"'
if [ -n "${ART:-}" ] && [ -n "${H_ins:-}" ] && [ -f "$T/mu_μ13.sh" ]; then
  n=$(cnt "$( . "$T/mu_μ13.sh"; pob_filter ins)")
  if [ "$n" != "$H_ins" ] && [ "$((n - O_ins))" != "$dl" ]; then echo "μ13 ins の束から DiscoveryContactMechanism を落とす：赤を確認（段 2）← 関数 $n≠手書き $H_ins・増え $((n - O_ins))≠$dl（予言）"; else echo "μ13：段 2 は緑のまま（穴）"; rc=1; fi
fi
# split_suite.sh の写しを 1 か所だけ直す（$1＝名 $2＝出力 $3＝前の字 $4＝後の字）
ssmut() {
  python -I -X utf8 - "$SS" "$2" "$3" "$4" <<'EOP' || { echo "赤：$1 の差し替え先が 1 か所でない"; rc=1; return 1; }
import sys
s = open(sys.argv[1], 'rb').read(); a = sys.argv[3].encode('utf-8'); b = sys.argv[4].encode('utf-8')
if s.count(a) != 1: sys.exit(1)
open(sys.argv[2], 'wb').write(s.replace(a, b))
EOP
}
# μ7・μ8：split_suite.sh の写しで、関数の呼びを手書きの字へ戻す（μ7＝走査・(1475) μ8＝㊴）
if ssmut μ7 "$T/mu_ss.sh" '$(pob_filter scan 2>/dev/null)' "$(hand hand_scan)"; then
  d="$(ss_bad "$T/mu_ss.sh")"; if [ -n "$d" ]; then echo "μ7 split_suite.sh の走査の呼びを手書きの字へ戻す：赤を確認（段 1）← $d"; else echo "μ7：緑のまま（穴）"; rc=1; fi; fi
if ssmut μ8 "$T/mu_ss8.sh" '$(pob_filter ins 2>/dev/null)' "$(hand hand_ins)"; then
  d="$(ss_bad "$T/mu_ss8.sh")"; if [ -n "$d" ]; then echo "μ8 split_suite.sh の ㊴ の呼びを手書きの字へ戻す：赤を確認（段 1）← $d"; else echo "μ8：緑のまま（穴）"; rc=1; fi; fi
# (1475) μ9〜μ11：split_suite.sh の写しを直して段 3 の空回しを回す
if ssmut μ9 "$T/mu_ss9.sh" '[ "$LS" != 0 ] || {' 'true || {'; then
  dry "$T/mu_ss9.sh" m9 0; d="$(zero_bad "$T/dry_m9")"; if [ -n "$d" ]; then echo "μ9 走査の束 0 の STOP を消す：赤を確認（段 3）← $d"; else echo "μ9：緑のまま（穴）"; rc=1; fi; fi
if ssmut μ10 "$T/mu_ss10.sh" '--no-build --filter "$FS" > $WK/t_scan.txt' '--no-build --filter "${FS%%|*}" > $WK/t_scan.txt'; then
  dry "$T/mu_ss10.sh" m10 1; d="$(dry_bad "$T/dry_m10")"; if [ -n "$d" ]; then echo "μ10 走査の本番の --filter を最初の | で切る：赤を確認（段 3）← $d"; else echo "μ10：緑のまま（穴）"; rc=1; fi; fi
if ssmut μ11 "$T/mu_ss11.sh" '--no-build --filter "$FI" > $WK/t_ins.txt' '--no-build --filter ${FI//|/ } > $WK/t_ins.txt'; then
  dry "$T/mu_ss11.sh" m11 1; d="$(dry_bad "$T/dry_m11")"; if [ -n "$d" ]; then echo "μ11 ㊴ の --filter の引用符を外して | を空白にする：赤を確認（段 3）← $d"; else echo "μ11：緑のまま（穴）"; rc=1; fi; fi
if ssmut μ12 "$T/mu_ss12.sh" '[ "$LI" != 0 ] || {' 'true || {'; then   # (1481)
  dry "$T/mu_ss12.sh" m12 1 0; d="$(izero_bad "$T/dry_m12")"; if [ -n "$d" ]; then echo "μ12 ㊴ の束 0 の STOP を消す：赤を確認（段 3）← $d"; else echo "μ12：緑のまま（穴）"; rc=1; fi; fi
mut μ4 "返す字から Category!=FullLength を外す" '"Category!=FullLength&($out)"' '"($out)"'
mut μ5 "HEAVY_CLASSES から 1 つ落とす（FILTER_H・FILTER_R の番）" 'HEAVY_CLASSES="InstrumentsTests InstrumentHookClosureTests"' 'HEAVY_CLASSES="InstrumentsTests"'
if [ $rc = 0 ]; then echo "結果：全て期待どおり"; else echo "結果：期待と違う行がある"; fi
exit $rc
