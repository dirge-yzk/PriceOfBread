#!/usr/bin/env bash
# (1881) c260tt 門の突然変異（後半・鉄道の目標を RailTarget に分けた形）：使い捨ての木で 1 本ずつ壊し、TransportTargetTests の 8 本（A〜H）の赤と緑を数える。
# 使い方: bash mut_tt2.sh <使い捨ての木> <成果物の置き場> <出力の表>
# 壊すのは Transport.cs か BilateralMarket.cs の 1 行（python でバイトの置き換え・1 回だけ現れる字を確かめる）。
set -u
TREE=$1; ART=$2; OUT=$3
T=PriceOfBread.SimCore/Transport.cs; B=PriceOfBread.SimCore/BilateralMarket.cs
TO='        => RailTarget(w) * (1.0 + w.ColonialShipBurden);'
RO='    internal static double RailTarget(World w) => ShareBasis(w).TotalPot;'
declare -a NAMES FILES ORIGS BODIES
add() { NAMES+=("$1"); FILES+=("$2"); ORIGS+=("$3"); BODIES+=("$4"); }
add M1_脅威の掛け算を戻す "$T" "$TO" '        => RailTarget(w) * (1.0 + w.ColonialShipBurden) * (w.SecurityThreatOwnMass > 1e-9 && w.SecurityThreat > 0 ? 1.0 + 16.6 * w.SecurityThreat / w.SecurityThreatOwnMass : 1.0);'
add M2_混雑の項を戻す "$T" "$TO" '        => RailTarget(w) * (1.0 + w.ColonialShipBurden) * (1.0 + System.Linq.Enumerable.Average(w.Regions, r => 1.0 - r.LastTradeThrottle));'
add M3_人口×係数の目標に戻す "$T" "$TO" '        => PreRailCapacity(w, c);'
add M4_船の負担を落とす "$T" "$TO" '        => RailTarget(w);'
add M5_max0を落とす "$T" "$RO" '    internal static double RailTarget(World w) => System.Linq.Enumerable.Sum(w.Regions, r => r.LastTradePotential);'
add M6_線路の買いに船の目標 "$T" '        BuyToward(w, c, [c.RailGoodId, c.LocoGoodId], RailTarget(w) * railGate, rail: true, rm);' '        BuyToward(w, c, [c.RailGoodId, c.LocoGoodId], target * railGate, rail: true, rm);'
add M7_清算のneedに船の目標 "$B" '            railTgtN[i] = Transport.RailTarget(W); railEvenN[i]' '            railTgtN[i] = Transport.Target(W, W.Coef); railEvenN[i]'
printf '突然変異\tA\tB\tC\tD\tE\tF\tG\tH\tビルド\n' > "$OUT"
run_one() {
  local name=$1
  ( cd "$TREE" && dotnet build PriceOfBread.Tests -c Release --artifacts-path "$ART" -v q -nologo > "$ART/../mut2_build_$name.log" 2>&1 ) || { printf '%s\t-\t-\t-\t-\t-\t-\t-\t-\t失敗\n' "$name" >> "$OUT"; return; }
  ( cd "$TREE" && dotnet test PriceOfBread.Tests -c Release --artifacts-path "$ART" --no-build --filter "FullyQualifiedName~TransportTargetTests" --logger "trx;LogFileName=mut2_$name.trx" --results-directory "$ART/../mut2_trx" > "$ART/../mut2_test_$name.log" 2>&1 )
  python -I -X utf8 - "$ART/../mut2_trx/mut2_$name.trx" "$name" >> "$OUT" <<'PY'
import sys, re
t = open(sys.argv[1], encoding='utf-8').read()
res = {}
for m in re.finditer(r'<UnitTestResult [^>]*testName="([^"]+)"[^>]*outcome="(\w+)"', t):
    res[m.group(1).split('.')[-1][0]] = '緑' if m.group(2) == 'Passed' else '赤'
print('\t'.join([sys.argv[2]] + [res.get(k, '?') for k in 'ABCDEFGH'] + ['成功']))
PY
}
swap() { python -I -X utf8 -c "import sys; p=sys.argv[1]; d=open(p,'rb').read(); o=sys.argv[2].encode(); n=sys.argv[3].encode(); assert d.count(o)==1, (p, sys.argv[2]); open(p,'wb').write(d.replace(o,n))" "$1" "$2" "$3"; }
run_one "M0_無変異"
for i in "${!NAMES[@]}"; do
  swap "$TREE/${FILES[$i]}" "${ORIGS[$i]}" "${BODIES[$i]}"
  run_one "${NAMES[$i]}"
  swap "$TREE/${FILES[$i]}" "${BODIES[$i]}" "${ORIGS[$i]}"
done
( cd "$TREE" && git diff --stat ) >> "$OUT"
echo done > "$OUT.done"
