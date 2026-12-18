#!/bin/bash
# (2062) c303gs 突然変異 μ1〜μ4：使い捨ての木 $1 で 1 本ずつ適用→対象の試験→戻す。出力は $2 へ。
T=$1; O=$2; ART=$3
cd "$T" || exit 1
run() { # 名 filter
  dotnet test PriceOfBread.Tests -c Release --artifacts-path "$ART" --filter "$2" > "$O/$1.txt" 2>&1
  echo "$1 $(grep -E '^(失敗|成功|合格)!|Failed!|Passed!' "$O/$1.txt" | tail -1)" >> "$O/summary.txt"
}
py() { python -I -X utf8 -c "
import sys
p,a,b=sys.argv[1:4]
d=open(p,'rb').read().decode('utf-8'); assert a in d; open(p,'wb').write(d.replace(a,b,1).encode('utf-8'))" "$@"; }
P04=PriceOfBread.SimCore/Coefficients.p04_trade.cs
# μ1
py $P04 "=> FactoryBuildAfford(cpuNow, cpuRef);" "=> 1.0;"
run mu1 "FullyQualifiedName~DormantIdentityTests"
git checkout -q -- .
# μ2
py PriceOfBread.Tests/FactoryTierTests.cs "s.World.Coef.FactoryBuildPriceCeil = 0; Assert.Equal(1.0, s.World.Coef.FactoryBuildAfford(5.0, 1.0));" "Assert.Equal(1.0, s.World.Coef.FactoryBuildAfford(5.0, 1.0));"
run mu2 "FullyQualifiedName~FactoryTierTests"
git checkout -q -- .
# μ3
py $P04 "    public double FactoryBuildProgress(" "    public double FactoryBuildPriceGateScale = 1.0;
    public double FactoryBuildProgress("
run mu3 "FullyQualifiedName~RetiredNameRosterTests"
git checkout -q -- .
# μ4
printf 'FactoryBuildPriceGateScale\t1\t器\t-\t-\t-\t\t\tμ4\n' >> scripts/instruments/flags/flag_life.tsv
run mu4 "FullyQualifiedName~FlagLifeTableTests"
git checkout -q -- .
echo end >> "$O/summary.txt"; echo done > "$O/mut.done"
