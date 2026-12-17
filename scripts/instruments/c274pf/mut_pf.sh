#!/usr/bin/env bash
# (1939) 線ロの突然変異：使い捨ての木 <木> で EconomyStep.cs の :1393 の 1 行を書き換え、機構の試験 3 本を回して赤と緑を <出力> に書く。
#   bash scripts/instruments/c274pf/mut_pf.sh <使い捨ての木> <出力フォルダ> <artifacts>
# 終わると <出力>/mut.done を書く。
set -u
T=$1; O=$2; A=$3
mkdir -p "$O"
F="$T/PriceOfBread.SimCore/EconomyStep.cs"
NEW='priceFactor = staple ? 1.0 : Math.Min(selfFactor, elasMax);'
declare -A M
M[M0]='priceFactor = staple ? 1.0 : Math.Clamp(selfFactor, 0.4, elasMax);'
M[M1]='priceFactor = staple ? 1.0 : selfFactor;'
M[M2]='priceFactor = Math.Min(DetMath.Pow(good.RefPrice / buyerPrice, good.Elasticity), elasMax);'
cp "$F" "$O/EconomyStep.orig"
: > "$O/summary.tsv.tmp"
for k in BASE M0 M1 M2; do
  cp "$O/EconomyStep.orig" "$F"
  if [ "$k" != BASE ]; then
    python -I -X utf8 - "$F" "$NEW" "${M[$k]}" <<'EOF'
import sys
p, a, b = sys.argv[1], sys.argv[2].encode('utf-8'), sys.argv[3].encode('utf-8')
d = open(p, 'rb').read()
assert d.count(a) == 1, d.count(a)
open(p, 'wb').write(d.replace(a, b))
EOF
  fi
  (cd "$T" && dotnet test PriceOfBread.Tests -c Release --artifacts-path "$A" --filter "FullyQualifiedName~PriceFactorFloorRemovalTests" --logger "trx;LogFileName=$k.trx" --results-directory "$O" > "$O/$k.log" 2>&1)
  python -I -X utf8 - "$O/$k.trx" "$k" >> "$O/summary.tsv.tmp" <<'EOF'
import sys, re
t = open(sys.argv[1], encoding='utf-8').read()
for name, out in re.findall(r'<UnitTestResult [^>]*testName="([^"]+)"[^>]*outcome="([^"]+)"', t):
    print(f'{sys.argv[2]}\t{name.split(".")[-1]}\t{"緑" if out == "Passed" else "赤"}')
EOF
done
cp "$O/EconomyStep.orig" "$F"
sort "$O/summary.tsv.tmp" > "$O/summary.tsv"; rm -f "$O/summary.tsv.tmp" "$O/EconomyStep.orig"
echo done > "$O/mut.done"
