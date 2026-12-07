#!/usr/bin/env bash
# (1690) c204fj 注：旗 PriceSupplyImportOnce・PriceDemandExportOnce・PriceSupplyCapWithExport は (1690) で焼き込んだ（定義と旗 0 の道は消えた）＝この台本は過去の記録で、今の木では当てる字が無い。字は変えていない。
# (1576) c178im 突然変異の台本（scripts/instruments/c160im/mut.sh の形・μ1〜μ5 を今の式の字へ・⑨ の μ6〜μ8 を足した）。
#   使い捨ての木 <木> で 1 本ずつ当て、PriceSupplyImportOnceImTests の各試験の合否を <出力>/mu?.txt へ書く（trx も残す）。
#   bash mut.sh <木> <出力フォルダ> <artifacts> [名...]（名を渡せばその突然変異だけ・無ければ全て＋突然変異なし）
set -u
T="$1"; O="$2"; A="$3"; shift 3; mkdir -p "$O"
SEL="$*"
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
  ( cd "$T" && dotnet test PriceOfBread.Tests -c Release --artifacts-path "$A" --filter "FullyQualifiedName~PriceSupplyImportOnceImTests" --logger "trx;LogFileName=$O/$nm.trx" ) > "$O/$nm.log" 2>&1
  python -X utf8 - "$O/$nm.trx" >> "$O/$nm.txt" <<'PY'
import sys, re
s=open(sys.argv[1],encoding='utf-8').read()
r=re.findall(r'testName="[^"]*?\.T(\d+)_[^"]*" [^>]*outcome="(\w+)"', s)
for n, out in sorted(r, key=lambda x: int(x[0])): print('T' + n, out)
PY
}
MF=PriceOfBread.SimCore/MarketFlow.cs
IM='(coef.PriceSupplyImportOnce > 0 ? m.LastProduced : flowIn) + m.Stock;'
EX='if (coef.PriceDemandExportOnce > 0) stockSide += m.LastExport;'
FI='double flowIn = m.LastProduced + m.LastImport;'
DR='double demandRaw = totalDemand + m.LastExport;'
run mu0 $MF "$IM" "$IM"
run mu1 $MF "$IM" '(coef.PriceSupplyImportOnce > 0 ? flowIn : flowIn) + m.Stock;'
run mu2 $MF "$IM" '(coef.PriceSupplyImportOnce > 0 ? 0.0 : flowIn) + m.Stock;'
run mu3 $MF "$FI" 'double flowIn = m.LastProduced;'
run mu4 $MF "$IM" '(coef.PriceSupplyImportOnce > 0 ? m.LastProduced : flowIn + m.Stock);'
run mu5 $MF "$IM" '(coef.PriceSupplyImportOnce > -1 ? m.LastProduced : flowIn) + m.Stock;'
run mu6 $MF "$EX" 'if (coef.PriceDemandExportOnce > 9) stockSide += m.LastExport;'
run mu7 $MF "$FI" 'double flowIn = m.LastProduced + m.LastImport + (coef.PriceDemandExportOnce > 0 ? m.LastExport : 0.0);'
run mu8 $MF "$EX" '' $MF "$DR" 'double demandRaw = totalDemand + (coef.PriceDemandExportOnce > 0 ? 0.0 : m.LastExport);'
( cd "$T" && git checkout -q -- . )
echo done > "$O/done.mark"
