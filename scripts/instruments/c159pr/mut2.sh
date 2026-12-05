#!/usr/bin/env bash
# (1473) c159pr 突然変異の 2 回目（旗 1 の木）：M5 の当て直し（G5 の前提の直しの後）と MT（RailBuyGateWorldTests.T1 の書き換えを外す＝旧の盤面で線路の財 0）。
# bash mut2.sh <木（旗 1 のコミット）> <出力フォルダ> <artifacts> <書き換える前のコミット>
set -u
T="$1"; O="$2"; A="$3"; PRE="$4"; mkdir -p "$O"
res() {   # $1＝名
  python -X utf8 - "$O/$1.trx" >> "$O/$1.txt" <<'PY'
import sys, re
s=open(sys.argv[1],encoding='utf-8').read()
for name, out in re.findall(r'testName="([^"]*)"[^>]*outcome="(\w+)"', s):
    print(name.split('Tests.', 1)[-1][:60], out)
PY
}
( cd "$T" && git checkout -q -- . )
python -X utf8 - "$T/PriceOfBread.SimCore/Transport.cs" <<'PY'
import sys
p=sys.argv[1]; a=b'Discovery.RailTransport(c.RailBuyGateWorld > 0 ? w.WorldDiscovered ?? w.Discovered : w.Discovered)'; s=open(p,'rb').read()
assert s.count(a)==1
open(p,'wb').write(s.replace(a,b'Discovery.RailTransport(w.Discovered)'))
PY
( cd "$T" && git diff --stat ) > "$O/M5b.txt"
( cd "$T" && dotnet test PriceOfBread.Tests -c Release --artifacts-path "$A" --filter "FullyQualifiedName~RailPairedBuyTests" --logger "trx;LogFileName=$O/M5b.trx" ) > "$O/M5b.log" 2>&1
res M5b
( cd "$T" && git checkout -q -- . && git checkout -q "$PRE" -- PriceOfBread.Tests/RailBuyGateWorldTests.cs )
( cd "$T" && git diff --stat HEAD ) > "$O/MT.txt"
( cd "$T" && dotnet test PriceOfBread.Tests -c Release --artifacts-path "$A" --filter "FullyQualifiedName~RailBuyGateWorldTests" --logger "trx;LogFileName=$O/MT.trx" ) > "$O/MT.log" 2>&1
res MT
( cd "$T" && git checkout -q HEAD -- . )
echo done > "$O/done.mark"
