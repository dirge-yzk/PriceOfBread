#!/bin/bash
# 使い捨ての突然変異（μ1〜μ3）。出力は $OUT へ。実行後に変えた木を git checkout で戻す。
cd D:/PoB_work/wt_c307fk || exit 1
OUT=D:/PoB_work/c307fk_work/mut; mkdir -p $OUT
run(){ dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c307fk_art --filter "$2" > $OUT/$1.txt 2>&1; grep -E "^(成功|失敗)!" $OUT/$1.txt > $OUT/$1.res; }
python -I -X utf8 - <<'PY'
p='PriceOfBread.SimCore/EconomyStep.cs'; b=open(p,'rb').read()
o=b'else if (s.SmoothedMargin < coef.FactoryBankruptcyMargin'; assert b.count(o)==1
open(p,'wb').write(b.replace(o,b'else if (false && s.SmoothedMargin < coef.FactoryBankruptcyMargin'))
PY
run mu1 "FullyQualifiedName~BankruptReentryShortageTests|FullyQualifiedName~BuildFillOutsideTests|FullyQualifiedName~BuildAffordPriceLevelTests|FullyQualifiedName~BuildFillSignalTests|FullyQualifiedName~BuildSeesVacancyTests|FullyQualifiedName~AbsenteeReignitionTests"
git checkout PriceOfBread.SimCore/EconomyStep.cs
python -I -X utf8 - <<'PY'
p='PriceOfBread.Tests/RetiredNameRosterTests.cs'; L=open(p,'rb').read().decode('utf-8').split('\n')
L=[l for l in L if '"DeletedFk2078"' not in l]; open(p,'wb').write('\n'.join(L).encode('utf-8'))
p='PriceOfBread.SimCore/Coefficients.cs'; b=open(p,'rb').read()
o=b'    public double ';  i=b.index(o)
open(p,'wb').write(b[:i]+b'    public bool FactoryBankruptcyEnabled = true;\n'+b[i:])
PY
run mu2 "FullyQualifiedName~RetiredNameRosterTests"
git checkout PriceOfBread.SimCore/Coefficients.cs PriceOfBread.Tests/RetiredNameRosterTests.cs
python -I -X utf8 - <<'PY'
p='PriceOfBread.SimCore/Coefficients.cs'; b=open(p,'rb').read()
o=b'    public double ';  i=b.index(o)
open(p,'wb').write(b[:i]+b'    public bool MutatedBoolField = true;\n'+b[i:])
PY
run mu3 "FullyQualifiedName~FlagLifeTableTests"
git checkout PriceOfBread.SimCore/Coefficients.cs
echo done > $OUT/mut.done
