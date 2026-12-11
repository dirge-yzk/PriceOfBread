#!/usr/bin/env bash
# (1800) c238fc 突然変異：使い捨ての木 <木> の Meritocracy.cs に 1 つずつ変異を入れ、FallContinuousTests だけを回して、門ごとの赤と緑を書く。
# 使い方: bash mut_fc.sh <使い捨ての木> <成果物のフォルダ> <出力のフォルダ>
#   旧の木（0361a796a＋FallContinuousTests.cs）も同じ台本で〈old〉として回す: MUTS=old bash mut_fc.sh <旧の木> <成果物> <出力>
set -u
TREE=$1; ART=$2; OUT=$3
mkdir -p "$OUT"
F="$TREE/PriceOfBread.SimCore/Meritocracy.cs"
MUTS=${MUTS:-"none m1 m2 m3 m4 m5"}
for mu in $MUTS; do
  if [ "$mu" != none ] && [ "$mu" != old ]; then
    python -I -X utf8 - "$F" "$mu" <<'EOF'
import sys
p, mu = sys.argv[1], sys.argv[2]
b = open(p, 'rb').read()
R = {
 'm1': [(b"PoliticalQuantities.Clamp01((threshold - pc) / threshold) : 1.0;", b"(1.0 - 0.3) + 0.3 * PoliticalQuantities.Clamp01((threshold - pc) / threshold) : 1.0;")],
 'm2': [(b"RouteViaPool(r, w, m, avgPerCap, p, 2, c.UpperFallRatePerQuarter.Value * depth * p.Size,", b"RouteViaPool(r, w, m, avgPerCap, p, 2, (isCapitalist && pc < 0.1 * anchor ? 0.15 : c.UpperFallRatePerQuarter.Value) * depth * p.Size,")],
 'm3': [(b"c.MiddleFallRatePerQuarter.Value * depth6 * artisan.Size", b"(pc < 0.1 * anc6 ? 0.15 : c.MiddleFallRatePerQuarter.Value) * depth6 * artisan.Size")],
 'm4': [(b"PoliticalQuantities.Clamp01((threshold - pc) / threshold) : 1.0;", b"PoliticalQuantities.Clamp01(pc / threshold) : 1.0;")],
 'm5': [(b"PoliticalQuantities.Clamp01((threshold - pc) / threshold) : 1.0;", b"1.0 : 1.0;")],
}[mu]
for a, n in R:
    assert b.count(a) == 1, (mu, a[:40])
    b = b.replace(a, n)
open(p, 'wb').write(b)
EOF
  fi
  ( cd "$TREE" && dotnet build PriceOfBread.Tests -c Release --artifacts-path "$ART" -v q -nologo > "$OUT/build_$mu.log" 2>&1 )
  echo "build_exit $?" >> "$OUT/build_$mu.log"
  ( cd "$TREE" && dotnet test PriceOfBread.Tests -c Release --no-build --artifacts-path "$ART" --filter "FullyQualifiedName~FallContinuousTests" \
      --logger "trx;LogFileName=$OUT/$mu.trx" > "$OUT/test_$mu.log" 2>&1 )
  python -I -X utf8 - "$OUT/$mu.trx" "$mu" >> "$OUT/table.tsv" <<'EOF'
import sys, re
t = open(sys.argv[1], encoding='utf-8').read()
res = dict((m.group(1).split('.')[-1].split('_')[0], m.group(2)) for m in re.finditer(r'testName="([^"]+)"[^>]*outcome="([^"]+)"', t))
print(sys.argv[2] + '\t' + '\t'.join(f'{k}={"緑" if v == "Passed" else "赤"}' for k, v in sorted(res.items())))
EOF
  if [ "$mu" != none ] && [ "$mu" != old ]; then ( cd "$TREE" && git checkout -q -- PriceOfBread.SimCore/Meritocracy.cs ); fi
done
echo done > "$OUT/mut.done"
