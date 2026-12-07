#!/usr/bin/env bash
# (1690) c204fj 注：旗 PriceSupplyImportOnce・PriceDemandExportOnce・PriceSupplyCapWithExport は (1690) で焼き込んだ（定義と旗 0 の道は消えた）＝この台本は過去の記録で、今の木では当てる字が無い。字は変えていない。
# (1479) c160im 突然変異の台本：使い捨ての木 <木> で μ1〜μ5 を 1 本ずつ当て、PriceSupplyImportOnceImTests の各試験の合否を <出力>/mu?.txt へ書く（trx も残す）。
# bash mut.sh <木> <出力フォルダ> <artifacts>
set -u
T="$1"; O="$2"; A="$3"; mkdir -p "$O"
run() {   # $1＝名・$2＝ファイル・$3＝前・$4＝後
  ( cd "$T" && git checkout -q -- . )
  python -X utf8 - "$T/$2" "$3" "$4" <<'PY'
import sys
p,a,b=sys.argv[1],sys.argv[2].encode(),sys.argv[3].encode()
s=open(p,'rb').read(); n=s.count(a)
assert n==1, (p,n)
open(p,'wb').write(s.replace(a,b))
PY
  ( cd "$T" && git diff --stat ) > "$O/$1.txt"
  ( cd "$T" && dotnet test PriceOfBread.Tests -c Release --artifacts-path "$A" --filter "FullyQualifiedName~PriceSupplyImportOnceImTests" --logger "trx;LogFileName=$O/$1.trx" ) > "$O/$1.log" 2>&1
  python -X utf8 - "$O/$1.trx" >> "$O/$1.txt" <<'PY'
import sys, re
s=open(sys.argv[1],encoding='utf-8').read()
for name, out in sorted(re.findall(r'testName="[^"]*?\.(T\d)_[^"]*" [^>]*outcome="(\w+)"', s)): print(name, out)
PY
}
MF=PriceOfBread.SimCore/MarketFlow.cs
NEW='? System.Math.Max(flowIn, System.Math.Min(m.LastProduced + m.Stock, totalDemand))'
run mu1 $MF "$NEW" '? System.Math.Max(flowIn, System.Math.Min(flowIn + m.Stock, totalDemand))'
run mu2 $MF "$NEW" '? System.Math.Max(flowIn, System.Math.Min(m.Stock, totalDemand))'
run mu3 $MF 'double flowIn = m.LastProduced + m.LastImport;' 'double flowIn = m.LastProduced;'
run mu4 $MF "$NEW" '? System.Math.Max(flowIn, System.Math.Min(m.LastProduced, totalDemand))'
run mu5 $MF 'double supply = coef.PriceSupplyImportOnce > 0' 'double supply = coef.PriceSupplyImportOnce > -1'
( cd "$T" && git checkout -q -- . )
echo done > "$O/done.mark"
