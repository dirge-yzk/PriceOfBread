#!/usr/bin/env bash
# (1690) c204fj 注：旗 PriceSupplyImportOnce・PriceDemandExportOnce・PriceSupplyCapWithExport は (1690) で焼き込んだ（定義と旗 0 の道は消えた）＝この台本は過去の記録で、今の木では当てる字が無い。字は変えていない。
# (1592) c181im 突然変異の台本（scripts/instruments/c178im/mut.sh の形）。使い捨ての木 <木> で 1 本ずつ当て、3 つの試験のクラスの各試験の合否を <出力>/mu?.txt へ書く（trx も残す）。
#   bash mut.sh <木> <出力フォルダ> <artifacts> [名...]（名を渡せばその突然変異だけ・無ければ全て＋突然変異なし μ0）
#   終わりに <出力>/mutation.txt（突然変異×試験の赤と緑の表）と <出力>/done.mark を書く。
set -u
T="$1"; O="$2"; A="$3"; shift 3; mkdir -p "$O"
SEL="$*"
FILTER="FullyQualifiedName~PriceSupplyImportOnceImTests|FullyQualifiedName~TradeClearingTests|FullyQualifiedName~InstrumentsImcapTests"
run() {   # $1＝名・続けて〈ファイル 前 後〉の組を 1 つ以上
  local nm="$1"; shift
  case " $SEL " in *" $nm "*) ;; *) [ -n "$SEL" ] && return 0;; esac
  ( cd "$T" && git checkout -q -- . )
  while [ $# -ge 3 ]; do
    python -X utf8 - "$T/$1" "$2" "$3" <<'PY'
import sys
p,a,b=sys.argv[1],sys.argv[2].encode(),sys.argv[3].encode()
s=open(p,'rb').read(); n=s.count(a)
assert n==1, (p,n)
open(p,'wb').write(s.replace(a,b))
PY
    shift 3
  done
  ( cd "$T" && git diff --stat ) > "$O/$nm.txt"
  ( cd "$T" && dotnet test PriceOfBread.Tests -c Release --artifacts-path "$A" --filter "$FILTER" --logger "trx;LogFileName=$O/$nm.trx" ) > "$O/$nm.log" 2>&1
  python -X utf8 - "$O/$nm.trx" >> "$O/$nm.txt" <<'PY'
import sys, re
s=open(sys.argv[1],encoding='utf-8').read()
for n, out in sorted(set(re.findall(r'testName="[^"]*?\.([^".]+)" [^>]*outcome="(\w+)"', s))): print(n, out)
PY
}
MF=PriceOfBread.SimCore/MarketFlow.cs
IC=PriceOfBread.SimCore/Instruments/InstrumentsImcap.cs
CAP='if (coef.PriceSupplyCapWithExport > 0 && good.Tier != GoodTier.Service) capD += m.LastExport;'
EX='if (coef.PriceDemandExportOnce > 0) stockSide += m.LastExport;'
DR='double demandRaw = totalDemand + m.LastExport;'
SW='a.SumOld += oldS; a.SumNew += newS;'
run mu0 $MF "$CAP" "$CAP"
run mu1 $MF "$CAP" 'if (coef.PriceSupplyCapWithExport > 9 && good.Tier != GoodTier.Service) capD += m.LastExport;'
run mu2 $MF "$EX" 'if (coef.PriceDemandExportOnce > 9) stockSide += m.LastExport;'
run mu3 $MF "$CAP" 'if (coef.PriceSupplyCapWithExport > 0) capD += m.LastExport;'
run mu4 $IC "$SW" 'a.SumOld += newS; a.SumNew += oldS;'
run mu5 $MF "$CAP" 'if (coef.PriceSupplyCapWithExport > -1 && good.Tier != GoodTier.Service) capD += m.LastExport;'
run mu6 $MF "$DR" 'double demandRaw = totalDemand;'
( cd "$T" && git checkout -q -- . )
python -X utf8 - "$O" <<'PY' > "$O/mutation.txt"
import sys, os, re
o = sys.argv[1]
names = ['mu0', 'mu1', 'mu2', 'mu3', 'mu4', 'mu5', 'mu6']
rows = {}
tests = []
for nm in names:
    p = os.path.join(o, nm + '.txt')
    if not os.path.exists(p): continue
    r = {}
    for ln in open(p, encoding='utf-8'):
        m = re.match(r'^(\S+) (Passed|Failed|NotExecuted)$', ln.strip())
        if m:
            r[m.group(1)] = '緑' if m.group(2) == 'Passed' else '赤'
            if m.group(1) not in tests: tests.append(m.group(1))
    rows[nm] = r
print('# (1592) c181im 突然変異 × 試験（緑＝通った・赤＝落ちた・－＝走らなかった）')
for i, t in enumerate(tests): print(f'#  列{i + 1} {t}')
print('名\t' + '\t'.join(f'列{i + 1}' for i in range(len(tests))))
for nm in names:
    if nm in rows: print(nm + '\t' + '\t'.join(rows[nm].get(t, '－') for t in tests))
PY
echo done > "$O/done.mark"
