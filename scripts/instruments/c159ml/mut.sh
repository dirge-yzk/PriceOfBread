#!/usr/bin/env bash
# (1471) c159ml 突然変異：使い捨ての木（引数 1）で 1 本ずつ変えてビルドし、移民の試験 2 クラスの赤と緑を表にする（c157sl/mutants.sh の型）。
# 使い方：bash mut.sh <使い捨ての木> <作業フォルダ（D:/…）> <出力の表>
set -u
T="$1"; W="$2"; OUT="$3"
mkdir -p "$W"
: > "$OUT"
run_one() {
  local name="$1" file="$2" old="$3" new="$4"
  git -C "$T" checkout -q -- PriceOfBread.SimCore PriceOfBread.Tests
  if [ "$name" != M0 ]; then
    python -X utf8 - "$T/$file" "$old" "$new" <<'PY' || { echo "$name 置き換え失敗" >> "$OUT"; return; }
import sys
p, o, n = sys.argv[1], sys.argv[2].encode('utf-8'), sys.argv[3].encode('utf-8')
b = open(p, 'rb').read()
assert b.count(o) == 1, b.count(o)
open(p, 'wb').write(b.replace(o, n))
PY
  fi
  dotnet test "$T/PriceOfBread.Tests" -c Release --artifacts-path "$W/art" --filter "FullyQualifiedName~ImmigrationLawTargetTests|FullyQualifiedName~ImmigrationPrefRoomCapTests" --logger "trx;LogFileName=$W/$name.trx" > "$W/$name.log" 2>&1
  python -X utf8 - "$W/$name.trx" "$name" >> "$OUT" <<'PY'
import sys, re
s = open(sys.argv[1], encoding='utf-8').read()
res = re.findall(r'testName="([^"]+)"[^>]*outcome="(\w+)"', s)
def short(n):
    parts = n.split('.')
    cls = 'LT' if 'ImmigrationLawTargetTests' in n else 'RC'
    m = re.search(r'(T\d+)_', n)
    arg = ('(' + n.split('(', 1)[1]) if '(' in n else ''
    return f"{cls}.{m.group(1) if m else parts[-1][:10]}{arg}"
red = sorted(short(n) for n, o in res if o != 'Passed')
print(f"{sys.argv[2]}\t本数 {len(res)}\t赤 {len(red)}\t{' '.join(red) if red else '（全て緑）'}")
PY
}
SP=PriceOfBread.SimCore/SelfPlay.cs
MN=PriceOfBread.SimCore/MultiNationSim.cs
run_one M0 - - -
run_one M1 $SP "int lawTarget = capOpen >= inflow ? (int)ImmigrationLaw.Open" "int lawTarget = capOpen > inflow ? (int)ImmigrationLaw.Open"
run_one M2 $MN "        for (int x = 0; x < m; x++) Nations[dst[x].D].World.LastImmigrationDemand += toX[x];
" ""
run_one M3 $SP "immWant = System.Math.Max(immWant, lawTarget);" "if (lawTarget > 0) immWant = System.Math.Max(immWant, (int)w.ImmigrationRestriction + 1);"
git -C "$T" checkout -q -- PriceOfBread.SimCore PriceOfBread.Tests
echo done >> "$OUT"
