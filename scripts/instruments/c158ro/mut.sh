#!/usr/bin/env bash
# (1466) c158ro 突然変異の台本：使い捨ての木 <木> で F0（試験の旗を 0）・M1〜M4 を 1 本ずつ当て、RailOpsFromTrackTests の各試験の合否を <出力>/<名>.txt へ書く（trx も残す）。
# bash mut.sh <木> <出力フォルダ> <artifacts>
set -u
T="$1"; O="$2"; A="$3"; mkdir -p "$O"
run() {   # $1＝名・$2＝ファイル・$3＝前・$4＝後・$5＝置き換えの数（既定 1）
  ( cd "$T" && git checkout -q -- . )
  python -X utf8 - "$T/$2" "$3" "$4" "${5:-1}" <<'PY'
import sys
p,a,b,k=sys.argv[1],sys.argv[2].encode(),sys.argv[3].encode(),int(sys.argv[4])
s=open(p,'rb').read(); n=s.count(a)
assert n==k, (p,n,k)
open(p,'wb').write(s.replace(a,b))
PY
  ( cd "$T" && git diff --stat ) > "$O/$1.txt"
  ( cd "$T" && dotnet test PriceOfBread.Tests -c Release --artifacts-path "$A" --filter "FullyQualifiedName~RailOpsFromTrackTests" --logger "trx;LogFileName=$O/$1.trx" ) > "$O/$1.log" 2>&1
  grep -E "^\s+(成功|失敗) |^\s+(Passed|Failed) |合計:|Total" "$O/$1.log" >> "$O/$1.txt"
}
run F0 PriceOfBread.Tests/RailOpsFromTrackTests.cs '    [InlineData(1.0)]' '    [InlineData(0.0)]' 3
run M1 PriceOfBread.SimCore/EconomyStep.cs 'railOps = opsGate * region.RailTrack * coef.TransportDecay;' 'railOps = opsGate * maintWant;'
run M2 PriceOfBread.SimCore/EconomyStep.cs 'double opsGate = railLoco && Discovery.RailTransport(region.Discovered) ? 1.0 : 0.0;' 'double opsGate = railLoco ? 1.0 : 0.0;'
run M3 PriceOfBread.SimCore/EconomyStep.cs '                    investDemand[Catalog.AdvLaborId] += railOps * coef.MaintAdvLaborRate;
                    investDemand[Catalog.LaborId] += railOps * coef.MaintLaborRate;' '                    investDemand[Catalog.AdvLaborId] += maintenance * coef.MaintAdvLaborRate;
                    investDemand[Catalog.LaborId] += maintenance * coef.MaintLaborRate;'
run M4 PriceOfBread.SimCore/EconomyStep.cs '                revenue[Catalog.CoalId] += coalQ * clearPrice[Catalog.CoalId];' '                revenue[Catalog.CoalId] += 0.0;'
( cd "$T" && git checkout -q -- . )
echo done > "$O/done.mark"
