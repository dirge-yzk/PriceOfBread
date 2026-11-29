#!/usr/bin/env bash
# (1449) c156mp 突然変異 2（左辺を計画の流入へ替えた後）：使い捨ての木（引数 1）で 1 本ずつ変えてビルドし、ImmigrationPrefRoomCapTests の各試験の赤と緑を表にする。
# 使い方：bash mutants.sh <使い捨ての木> <作業フォルダ> <出力の表>
set -u
T="$1"; W="$2"; OUT="$3"
mkdir -p "$W"
: > "$OUT"
run_one() {
  local name="$1" file="$2" old="$3" new="$4"
  git -C "$T" checkout -q -- PriceOfBread.SimCore PriceOfBread.Tests
  if [ "$name" != M0 ]; then
    python -X utf8 - "$T/$file" "$old" "$new" <<'EOF' || { echo "$name 置き換え失敗" >> "$OUT"; return; }
import sys
p, o, n = sys.argv[1], sys.argv[2].encode('utf-8'), sys.argv[3].encode('utf-8')
b = open(p, 'rb').read()
assert b.count(o) == 1, b.count(o)
open(p, 'wb').write(b.replace(o, n))
EOF
  fi
  dotnet test "$T/PriceOfBread.Tests" -c Release --artifacts-path "$W/art" --filter "FullyQualifiedName~ImmigrationPrefRoomCapTests|FullyQualifiedName~AiFirstWaveTests.移民" --logger "trx;LogFileName=$W/$name.trx" > "$W/$name.log" 2>&1
  python -X utf8 - "$W/$name.trx" "$name" >> "$OUT" <<'EOF'
import sys, re
s = open(sys.argv[1], encoding='utf-8').read()
res = re.findall(r'testName="([^"]+)"[^>]*outcome="(\w+)"', s)
print(sys.argv[2], ' '.join(f"{n.split('.')[-1].split('_')[0][:12]}{('(' + n.split('(')[1]) if '(' in n else ''}={o}" for n, o in sorted(res)))
EOF
}
SP=PriceOfBread.SimCore/SelfPlay.cs
MN=PriceOfBread.SimCore/MultiNationSim.cs
AF=PriceOfBread.Tests/AiFirstWaveTests.cs
RC='double rc = Territory.CrossBorderRecvCap(r, w.Coef, lawCap);'
run_one M0 - - -
run_one F0 PriceOfBread.Tests/ImmigrationPrefRoomCapTests.cs "private const double Flag = 1.0" "private const double Flag = 0.0"
run_one M1 $SP "$RC" "double rc = w.Coef.ImmigrationReceiveCapPerQuarter.Value * lawCap * r.SumPopulation();"
run_one M2 $SP "double lawCap = w.ImmigrationRestriction == ImmigrationLaw.Open ? 1.0 : w.Coef.ImmigrationSelectiveFrac.Value;" "double lawCap = 1.0;"
run_one M3 $SP "if (w.Coef.ImmigrationPrefReadsRoomCap > 0)" "if (false)"
run_one M4 $SP "$RC" "double rc = w.Coef.ImmigrationReceiveCapPerQuarter.Value * r.SumPopulation() * lawCap * Territory.AbsorbCap(r, w.Coef);"
run_one M5 $SP "double inflow = w.LastImmigrationDemand;" "double inflow = w.LastImmigration;"
run_one M6 $MN "World.LastImmigrationDemand += toX[x];" "World.LastImmigrationDemand += Math.Min(toX[x], dst[x].Cap);"
run_one M7 $SP "if (rc > 0) capSum += rc;" "capSum += rc;"
run_one M8 $MN "if (_coef.ImmigrationPrefReadsRoomCap > 0)   // (1449)" "if (false)   // (1449)"
run_one A0 $AF "w.LastImmigration = w.LastImmigrationDemand = w.TotalPopulation * inflow;" "w.LastImmigration = w.TotalPopulation * inflow;"
run_one A1 $AF "w.LastImmigration = w.LastImmigrationDemand = w.TotalPopulation * 0.05;" "w.LastImmigration = w.TotalPopulation * 0.05;"
git -C "$T" checkout -q -- PriceOfBread.SimCore PriceOfBread.Tests
echo done >> "$OUT"
