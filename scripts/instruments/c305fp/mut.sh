#!/usr/bin/env bash
# (2069) c305fp 突然変異 μ1・μ2（使い捨ての木 D:/PoB_work/c305fp_work/mut・出力は引数のファイル）
M=D:/PoB_work/c305fp_work/mut; A=D:/PoB_work/c305fp_work/mut_art; OUT=${1:?出力}
cd $M || exit 1
echo "# mu1 名簿の行は残し、消した名 FactoryBuildProgress を Coefficients に戻す（行を外す形は番人自体が消えるので意味が無い）" > $OUT
python -I -X utf8 - <<'PY'
p='PriceOfBread.Tests/RetiredNameRosterTests.cs'; b=open(p,'rb').read()
pass
p='PriceOfBread.SimCore/Coefficients.p04_trade.cs'; b=open(p,'rb').read()
o=b'    public double FactoryBuildAfford('
open(p,'wb').write(b.replace(o,b'    public double FactoryBuildProgress(double a, double b) => FactoryBuildAfford(a, b);\n'+o,1))
PY
dotnet test PriceOfBread.Tests -c Release --artifacts-path $A -nologo --filter "FullyQualifiedName~RetiredNameRosterTests" 2>&1 | grep -E "合格|失敗|Passed|Failed|エラー" | head -6 >> $OUT
git checkout -q -- . 
echo "# mu2 EconomyStep の buildAfford に region.PriceLevel を掛ける" >> $OUT
python -I -X utf8 - <<'PY'
p='PriceOfBread.SimCore/EconomyStep.cs'; b=open(p,'rb').read()
o=b'coef.FactoryBuildAfford(costPerUnit, costPerUnitRef);'; assert b.count(o)==1
open(p,'wb').write(b.replace(o,b'coef.FactoryBuildAfford(costPerUnit, costPerUnitRef) * region.PriceLevel;'))
PY
dotnet test PriceOfBread.Tests -c Release --artifacts-path $A -nologo --filter "FullyQualifiedName~StateFractionalBuildTests|FullyQualifiedName~FactoryTierTests|FullyQualifiedName~StateBuild" 2>&1 | grep -E "合格|失敗|Passed|Failed|エラー" | head -10 >> $OUT
git checkout -q -- .
echo done >> $OUT
