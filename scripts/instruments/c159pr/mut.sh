#!/usr/bin/env bash
# (1473) c159pr 突然変異の台本：使い捨ての木 <木> で M0〜M10 を 1 本ずつ当て、RailPairedBuyTests の各試験の合否を <出力>/M?.txt へ書く（trx も残す）。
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
  ( cd "$T" && dotnet test PriceOfBread.Tests -c Release --artifacts-path "$A" --filter "FullyQualifiedName~RailPairedBuyTests" --logger "trx;LogFileName=$O/$1.trx" ) > "$O/$1.log" 2>&1
  python -X utf8 - "$O/$1.trx" >> "$O/$1.txt" <<'PY'
import sys, re
s=open(sys.argv[1],encoding='utf-8').read()
for name, out in re.findall(r'testName="[^"]*?\.(G\w+?)_[^"]*" [^>]*outcome="(\w+)"', s): print(name, out)
PY
}
TR=PriceOfBread.SimCore/Transport.cs
IT=PriceOfBread.SimCore/Instruments/InstrumentsTransport.cs
run M0 $TR 'if (byReg && c.RailPairedBuy > 0)' 'if (byReg && c.RailPairedBuy > 99)'
run M1 $TR 'x = System.Math.Min(x, loc[k] + natQ[k]);' 'x = k == 0 ? System.Math.Min(want, loc[k] + natQ[k]) : System.Math.Max(x, System.Math.Min(want, loc[k] + natQ[k]));'
run M2 $TR 'double cap = x;' 'double cap = 0;'
run M3 $TR 'double q = cap;' 'double q = System.Math.Min(want, loc[k] + natQ[k]);'
run M4 $TR 'buy = InternationalMarket.Procure(w, r, gi, req, investor); }' 'buy = InternationalMarket.Procure(w, r, gi, req, investor); if (k == 0) m.Stock = 0; }'
run M5 $TR 'Discovery.RailTransport(c.RailBuyGateWorld > 0 ? w.WorldDiscovered ?? w.Discovered : w.Discovered)' 'Discovery.RailTransport(w.Discovered)'
run M6 $TR 'double q = cap;' 'double q = k == 0 ? cap : cap * 0.5;'
run M7 $TR 'if (nat[k].Src is { } s) natQ[k] = s.Markets[gi].Stock;' 'if (nat[k].Src is { } s) natQ[k] = 0;'
run M8 $TR 'else m.LastDemand += want;' 'else m.LastDemand += q;'
run M9 $IT 'a.UnpRail += gR - pq;' 'a.UnpRail += 0;'
run M10 $TR 'double sav = Budget(investor);' 'double sav = Budget(investor) * 2;'
( cd "$T" && git checkout -q -- . )
echo done > "$O/done.mark"
