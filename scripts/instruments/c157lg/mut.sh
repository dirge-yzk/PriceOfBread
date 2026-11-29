#!/usr/bin/env bash
# (1457) c157lg 突然変異の台本：使い捨ての木 <木> で M1〜M3 を 1 本ずつ当て、RailBuyGateWorldTests の各試験の合否を <出力>/M?.txt へ書く（trx も残す）。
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
  ( cd "$T" && dotnet test PriceOfBread.Tests -c Release --artifacts-path "$A" --filter "FullyQualifiedName~RailBuyGateWorldTests" --logger "trx;LogFileName=$O/$1.trx" ) > "$O/$1.log" 2>&1
  grep -E "^\s+(成功|失敗) |^\s+(Passed|Failed) |合計:|Total" "$O/$1.log" >> "$O/$1.txt"
}
run M1 PriceOfBread.SimCore/Transport.cs 'Discovery.RailTransport(c.RailBuyGateWorld > 0 ? w.WorldDiscovered ?? w.Discovered : w.Discovered)' 'Discovery.RailTransport(w.Discovered)'
run M2 PriceOfBread.SimCore/Transport.cs 'double railGate = Discovery.RailTransport(c.RailBuyGateWorld > 0 ? w.WorldDiscovered ?? w.Discovered : w.Discovered) ? 1.0 : 0.0;' 'double railGate = 1.0;'
run M3 PriceOfBread.SimCore/BilateralMarket.cs 'if (Discovery.Known(ks, r) && !Discovery.Known(kb, r))' 'if (Discovery.Known(ks, r))'
( cd "$T" && git checkout -q -- . )
echo done > "$O/done.mark"
