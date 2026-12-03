#!/usr/bin/env bash
# (1559) c175sc 突然変異の台本：使い捨ての木 <木>（StateInvestCapOffTests の入ったコミットを detached で）に μ0〜μ4 を 1 本ずつ当て、
#   StateInvestCapOffTests の T0〜T3 と ModernizeReturnAndScoreTests の書き換えた 1 本（M3＝既定の旗を読む）の緑と赤を出す。呼び方：bash mut_sc.sh <木> <成果物> <出力のファイル>
T="${1:?木}"; ART="${2:?成果物}"; OUT="${3:?出力}"
S=$(cd "$(dirname "$0")" && pwd)
: > "$OUT"
echo "木 $(git -C "$T" rev-parse HEAD)" >> "$OUT"
for m in none mu0 mu1 mu2 mu3 mu4; do
  git -C "$T" checkout -q -- PriceOfBread.SimCore/World.cs
  [ "$m" = none ] || python "$S/mut_apply.py" "$T/PriceOfBread.SimCore/World.cs" "$m" > /dev/null || { echo "$m 当てられない" >> "$OUT"; continue; }
  dotnet build "$T/PriceOfBread.Tests" -c Release --artifacts-path "$ART" -v q > "$ART.$m.build.log" 2>&1 || { echo "$m ビルド失敗" >> "$OUT"; continue; }
  dotnet test "$T/PriceOfBread.Tests" -c Release --artifacts-path "$ART" --no-build --filter "FullyQualifiedName~StateInvestCapOffTests|FullyQualifiedName~適格の州が無ければ信号は0で" --logger "trx;LogFileName=$m.trx" --results-directory "$ART.res" > "$ART.$m.test.log" 2>&1
  python - "$ART.res/$m.trx" "$m" >> "$OUT" <<'PY'
import sys, re
sys.stdout.reconfigure(encoding='utf-8')
t = open(sys.argv[1], encoding='utf-8').read()
r = {}
for n, o in re.findall(r'<UnitTestResult [^>]*testName="([^"]+)"[^>]*outcome="([^"]+)"', t):
    k = n.split('.')[-1].split('_')[0]; k = 'M3' if k.startswith('適格') else k; r[k] = '緑' if o == 'Passed' else '赤'
print(sys.argv[2], ' '.join(f'{k}:{r[k]}' for k in sorted(r)))
PY
done
git -C "$T" checkout -q -- PriceOfBread.SimCore/World.cs
