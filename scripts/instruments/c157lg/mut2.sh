#!/usr/bin/env bash
# (1457) c157lg 突然変異の台本 2（事前登録の追記 2）：使い捨ての木 <木>（7577905e4 以後）で
#   N0＝突然変異なし・直した T1／M4＝買った機関車を線路に足さない・直した T1／M4o＝M4・直す前の T1（c93132435 の試験）
#   を順に当て、RailBuyGateWorldTests の合否を <出力>/<名>.txt へ書く（trx も残す）。
# bash mut2.sh <木> <出力フォルダ> <artifacts>
set -u
T="$1"; O="$2"; A="$3"; mkdir -p "$O"
mutate() {   # $1＝ファイル・$2＝前・$3＝後
  python -X utf8 - "$T/$1" "$2" "$3" <<'PY'
import sys
p,a,b=sys.argv[1],sys.argv[2].encode(),sys.argv[3].encode()
s=open(p,'rb').read(); n=s.count(a)
assert n==1, (p,n)
open(p,'wb').write(s.replace(a,b))
PY
}
test1() {   # $1＝名
  ( cd "$T" && git diff --stat ) > "$O/$1.txt"
  ( cd "$T" && dotnet test PriceOfBread.Tests -c Release --artifacts-path "$A" --filter "FullyQualifiedName~RailBuyGateWorldTests" --logger "trx;LogFileName=$O/$1.trx" ) > "$O/$1.log" 2>&1
  grep -E "^\s+(成功|失敗) |^\s+(Passed|Failed) |合計:|Total|失敗!|成功!" "$O/$1.log" >> "$O/$1.txt"
}
M4A='                if (buy <= 1e-9) continue;
                double add = buy * c.TransportCapPerUnit * mult;'
M4B='                if (buy <= 1e-9) continue;
                if (rail && gi == c.LocoGoodId) continue;
                double add = buy * c.TransportCapPerUnit * mult;'
( cd "$T" && git checkout -q -- . )
test1 N0
mutate PriceOfBread.SimCore/Transport.cs "$M4A" "$M4B"
test1 M4
( cd "$T" && git show c93132435:PriceOfBread.Tests/RailBuyGateWorldTests.cs > PriceOfBread.Tests/RailBuyGateWorldTests.cs )
test1 M4o
( cd "$T" && git checkout -q -- . )
echo done > "$O/done2.mark"
