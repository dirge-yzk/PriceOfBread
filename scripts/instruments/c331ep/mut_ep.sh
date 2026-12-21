#!/usr/bin/env bash
# (2164) c331ep の突然変異（事前登録 m2164 [5]）。使い捨ての木 <木> に 1 つずつ当て、門 L1〜L3 と既存の 2 クラスを回して、試験ごとの合否を表にする。
# 使い方: bash mut_ep.sh <使い捨ての木（git worktree・実装のコミット）> <作業フォルダ> <出力の表>
set -u
T="$1"; W="$2"; OUT="$3"
mkdir -p "$W"
FILTER="FullyQualifiedName~LandSaleTests|FullyQualifiedName~LandsaleInstrumentTests"
mut() {  # $1 名  $2 ファイル  $3 前  $4 後
  python -I -X utf8 - "$T/$2" "$3" "$4" <<'EOF'
import sys
p, a, b = sys.argv[1], sys.argv[2].encode(), sys.argv[3].encode()
s = open(p, 'rb').read()
assert s.count(a) == 1, (p, a)
open(p, 'wb').write(s.replace(a, b))
EOF
}
run() {  # $1 名
  ( cd "$T" && dotnet test PriceOfBread.Tests -c Release --artifacts-path "$W/art_mut" --filter "$FILTER" --logger "trx;LogFileName=$1.trx" --results-directory "$W/trx" > "$W/$1.log" 2>&1 )
  python -I -X utf8 - "$W/trx/$1.trx" "$1" >> "$OUT" <<'EOF'
import sys, re
p, name = sys.argv[1], sys.argv[2]
s = open(p, 'r', encoding='utf-8').read()
res = re.findall(r'<UnitTestResult [^>]*testName="([^"]+)"[^>]*outcome="(\w+)"', s)
fail = sorted(n.split('.')[-1] for n, o in res if o != 'Passed')
gates = {g: ('赤' if any(f.startswith(g) for f in fail) else '緑') for g in ('L1_', 'L2_', 'L3_')}
other = [f for f in fail if not f.startswith(('L1_', 'L2_', 'L3_'))]
print(f"{name}\t試験 {len(res)}\tL1 {gates['L1_']}\tL2 {gates['L2_']}\tL3 {gates['L3_']}\t既存の赤 {len(other)} {' '.join(other)}")
EOF
  ( cd "$T" && git checkout -q -- . )
}
: > "$OUT"
run M0_実装のまま
mut M1 PriceOfBread.SimCore/LandSale.cs ' && r.Pops[j].Size > 1e-12)' ')'
run M1_買い手の人数の読みを外す
mut M1p PriceOfBread.SimCore/LandSale.cs 'r.Pops[j].Size > 1e-12)' 'r.Pops[j].Size > -1)'
run M1p_閾値を-1に
mut M2 PriceOfBread.SimCore/Instruments/InstrumentsLandsale.cs ' || !(r.Pops[i].Size > 1e-12)' ''
run M2_計器の写しの人数の読みを外す
echo done > "$W/mut.done"
