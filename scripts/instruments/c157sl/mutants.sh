#!/usr/bin/env bash
# (1458) c157sl 突然変異：使い捨ての木（引数 1）で 1 本ずつ変えてビルドし、ImmigrationLawTargetTests の各試験の赤と緑を表にする。
# 使い方：bash mutants.sh <使い捨ての木> <作業フォルダ> <出力の表>
set -u
T="$1"; W="$2"; OUT="$3"
mkdir -p "$W"
: > "$OUT"
run_one() {
  local name="$1" file="$2" old="$3" new="$4"
  if [ -n "${ONLY:-}" ] && ! echo " $ONLY " | grep -q " $name "; then return; fi   # ONLY="M0 M4"＝名指した物だけ回す（形の変え直しの後の取り直し）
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
  dotnet test "$T/PriceOfBread.Tests" -c Release --artifacts-path "$W/art" --filter "FullyQualifiedName~ImmigrationLawTargetTests" --logger "trx;LogFileName=$W/$name.trx" > "$W/$name.log" 2>&1
  python -X utf8 - "$W/$name.trx" "$name" >> "$OUT" <<'EOF'
import sys, re
s = open(sys.argv[1], encoding='utf-8').read()
res = re.findall(r'testName="([^"]+)"[^>]*outcome="(\w+)"', s)
print(sys.argv[2], ' '.join(f"{n.split('.')[-1].split('_')[0][:12]}{('(' + n.split('(')[1]) if '(' in n else ''}={o}" for n, o in sorted(res)))
EOF
}
SP=PriceOfBread.SimCore/SelfPlay.cs
TT=PriceOfBread.Tests/ImmigrationLawTargetTests.cs
MAX='immWant = System.Math.Max(immWant, lawTarget);'
run_one M0 - - -
run_one F0 $TT "private const double Flag = 1.0;" "private const double Flag = 0.0;"
run_one M1 $SP "$MAX" "if (lawTarget > 0) immWant = System.Math.Max(immWant, (int)w.ImmigrationRestriction + 1);"
run_one M2 $SP "double rc = Territory.CrossBorderRecvCap(r, w.Coef, 1.0);" "double rc = Territory.CrossBorderRecvCap(r, w.Coef, w.ImmigrationRestriction == ImmigrationLaw.Open ? 1.0 : w.Coef.ImmigrationSelectiveFrac.Value);"
run_one M3 $SP "$MAX" "immWant = lawTarget;"
run_one M4 $SP ">= w.Coef.ImmigrationSelectiveFrac ? (int)ImmigrationLaw.Selective" ">= w.Coef.ImmigrationClosedFrac ? (int)ImmigrationLaw.Selective"   # 形の変え直し（2026-11-29）の後の文字列
run_one M5 $SP ": (int)ImmigrationLaw.Closed;
                    immWant" ": (int)ImmigrationLaw.Selective;
                    immWant"
run_one M6 $SP "if (rc > 0) capOpen += rc;" "capOpen += rc;"
git -C "$T" checkout -q -- PriceOfBread.SimCore PriceOfBread.Tests
echo done >> "$OUT"
