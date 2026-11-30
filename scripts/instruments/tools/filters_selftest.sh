#!/usr/bin/env bash
# (1461) c157zf：suite/filters.sh の自己試験。
#   bash filters_selftest.sh [filters.sh のパス]            段 1（字）と突然変異 μ3〜μ5 だけ（数秒）
#   ART=<既にビルドした artifacts> bash filters_selftest.sh   段 2（--list-tests の数）も回す（ビルドはしない・1〜2 分）
#   段 1：pob_filter の返す字・終了コード・FILTER_H・FILTER_R を、手で書いた期待 filters_selftest.txt と比べる。
#   段 2：関数の束の数＝〈Category!=FullLength&(手書きの字)〉の数。足し方（束|自分のクラス）で FullLength が束の側だけ外れることも数で見る。
#   突然変異：filters.sh の写しを直して同じ段を回し、赤になることを見る。全部期待どおりなら 0。
#   (1475)：㊴ の束も pob_filter ins を呼ぶこと・手書きの字そのままとの差が FullLength の本数だけであること・μ1（ins から 1 つ落とす）・μ8（㊴ の呼びを手書きへ戻す）を足した。
#   (1469)：split_suite.sh（SPLIT_SUITE=<パス> で差し替え）の走査の束が pob_filter scan を呼ぶこと・μ6（scan から 1 クラス落とす）・μ7（呼びを手書きへ戻す）を足した。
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
  if grep -qF -- "$(hand hand_scan)" "$1"; then printf '手書きの走査の字が残る '; fi
  if grep -qF -- "$(hand hand_ins)" "$1"; then printf '手書きの ㊴ の字が残る '; fi   # (1475)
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
    c=$(cnt "FullyQualifiedName~ConservationTests"); cf=$(cnt "Category=FullLength&FullyQualifiedName~ConservationTests")
    j=$(cnt "$( . "$F"; pob_filter fixed28)|FullyQualifiedName~ConservationTests")
    if [ "$j" = "$((N_fixed28 + c))" ] && [ "$cf" -gt 0 ]; then echo "通る：段 2 足し方 fixed28|ConservationTests＝$j＝$N_fixed28＋$c（ConservationTests の FullLength $cf 本を含む）"
    else echo "赤：段 2 足し方 $j≠$N_fixed28＋$c（FullLength $cf）"; rc=1; fi
  fi
else echo "省いた：段 2（ART が無い＝--list-tests の数は比べていない）"; fi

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
mut μ3 "fixed28 から 1 クラス落とす" ' DerivedValueRatchetTests"' '"'
if [ -n "${ART:-}" ] && [ -n "${H_fixed28:-}" ] && [ -f "$T/mu_μ3.sh" ]; then
  n=$(cnt "$( . "$T/mu_μ3.sh"; pob_filter fixed28)")
  if [ "$n" != "$H_fixed28" ]; then echo "μ3 fixed28 から 1 クラス落とす：赤を確認（段 2）← 関数 $n≠手書き $H_fixed28"; else echo "μ3：段 2 は緑のまま（穴）"; rc=1; fi
fi
mut μ6 "scan から 1 クラス落とす" ' TerritoryTests RevoltIgnitionTests"' ' RevoltIgnitionTests"'
if [ -n "${ART:-}" ] && [ -n "${H_scan:-}" ] && [ -f "$T/mu_μ6.sh" ]; then
  n=$(cnt "$( . "$T/mu_μ6.sh"; pob_filter scan)")
  if [ "$n" != "$H_scan" ]; then echo "μ6 scan から 1 クラス落とす：赤を確認（段 2）← 関数 $n≠手書き $H_scan"; else echo "μ6：段 2 は緑のまま（穴）"; rc=1; fi
fi
# (1475) μ1：ins の束から 1 つ落とす
mut μ1 "ins の束から 1 つ落とす" ' SecessionTreasuryShare"' '"'
if [ -n "${ART:-}" ] && [ -n "${H_ins:-}" ] && [ -f "$T/mu_μ1.sh" ]; then
  n=$(cnt "$( . "$T/mu_μ1.sh"; pob_filter ins)")
  if [ "$n" != "$H_ins" ]; then echo "μ1 ins の束から 1 つ落とす：赤を確認（段 2）← 関数 $n≠手書き $H_ins"; else echo "μ1：段 2 は緑のまま（穴）"; rc=1; fi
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
mut μ4 "返す字から Category!=FullLength を外す" '"Category!=FullLength&($out)"' '"($out)"'
mut μ5 "HEAVY_CLASSES から 1 つ落とす（FILTER_H・FILTER_R の番）" 'HEAVY_CLASSES="InstrumentsTests InstrumentHookClosureTests"' 'HEAVY_CLASSES="InstrumentsTests"'
if [ $rc = 0 ]; then echo "結果：全て期待どおり"; else echo "結果：期待と違う行がある"; fi
exit $rc
