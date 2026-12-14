#!/usr/bin/env bash
# (1881) c260tt 門の突然変異：使い捨ての木で Transport.Target の式を 1 本ずつ壊し、TransportTargetTests の 5 本の赤と緑を数える。
# 使い方: bash mut_tt.sh <使い捨ての木> <成果物の置き場> <出力の表>
# 木は c260tt の実装のコミットの detached の worktree。壊すのは Transport.cs の Target の 1 行だけ（python でバイトの置き換え）。
set -u
TREE=$1; ART=$2; OUT=$3
ORIG='        => ShareBasis(w).TotalPot * (1.0 + w.ColonialShipBurden);'
declare -a NAMES BODIES
NAMES+=("M1_脅威の掛け算を戻す");  BODIES+=('        => ShareBasis(w).TotalPot * (1.0 + w.ColonialShipBurden) * (w.SecurityThreatOwnMass > 1e-9 && w.SecurityThreat > 0 ? 1.0 + 16.6 * w.SecurityThreat / w.SecurityThreatOwnMass : 1.0);')
NAMES+=("M2_混雑の項を戻す");      BODIES+=('        => ShareBasis(w).TotalPot * (1.0 + w.ColonialShipBurden) * (1.0 + System.Linq.Enumerable.Average(w.Regions, r => 1.0 - r.LastTradeThrottle));')
NAMES+=("M3_人口×係数の目標に戻す"); BODIES+=('        => PreRailCapacity(w, c);')
NAMES+=("M4_船の負担を落とす");    BODIES+=('        => ShareBasis(w).TotalPot;')
NAMES+=("M5_max0を落とす");        BODIES+=('        => System.Linq.Enumerable.Sum(w.Regions, r => r.LastTradePotential) * (1.0 + w.ColonialShipBurden);')
F="$TREE/PriceOfBread.SimCore/Transport.cs"
printf '突然変異\tA\tB\tC\tD\tE\tビルド\n' > "$OUT"
run_one() {
  local name=$1
  ( cd "$TREE" && dotnet build PriceOfBread.Tests -c Release --artifacts-path "$ART" -v q -nologo > "$ART/../mut_build_$name.log" 2>&1 ) || { printf '%s\t-\t-\t-\t-\t-\t失敗\n' "$name" >> "$OUT"; return; }
  ( cd "$TREE" && dotnet test PriceOfBread.Tests -c Release --artifacts-path "$ART" --no-build --filter "FullyQualifiedName~TransportTargetTests" --logger "trx;LogFileName=mut_$name.trx" --results-directory "$ART/../mut_trx" > "$ART/../mut_test_$name.log" 2>&1 )
  python -I -X utf8 - "$ART/../mut_trx/mut_$name.trx" "$name" >> "$OUT" <<'EOF'
import sys, re
t = open(sys.argv[1], encoding='utf-8').read()
res = {}
for m in re.finditer(r'<UnitTestResult [^>]*testName="([^"]+)"[^>]*outcome="(\w+)"', t):
    res[m.group(1).split('.')[-1][0]] = '緑' if m.group(2) == 'Passed' else '赤'
print('\t'.join([sys.argv[2]] + [res.get(k, '?') for k in 'ABCDE'] + ['成功']))
EOF
}
python -I -X utf8 -c "import sys; d=open(sys.argv[1],'rb').read(); assert d.count(sys.argv[2].encode())==1; print('orig ok')" "$F" "$ORIG"
run_one "M0_無変異"
for i in "${!NAMES[@]}"; do
  python -I -X utf8 -c "import sys; p=sys.argv[1]; d=open(p,'rb').read(); o=sys.argv[2].encode(); n=sys.argv[3].encode(); assert d.count(o)==1; open(p,'wb').write(d.replace(o,n))" "$F" "$ORIG" "${BODIES[$i]}"
  run_one "${NAMES[$i]}"
  python -I -X utf8 -c "import sys; p=sys.argv[1]; d=open(p,'rb').read(); o=sys.argv[3].encode(); n=sys.argv[2].encode(); assert d.count(o)==1; open(p,'wb').write(d.replace(o,n))" "$F" "$ORIG" "${BODIES[$i]}"
done
( cd "$TREE" && git diff --stat ) >> "$OUT"
echo done > "$OUT.done"
