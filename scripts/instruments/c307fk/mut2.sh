#!/bin/bash
# μ1（倒産の機構を試験する FactoryEquipmentTests へ）と μ2（名簿の行は残し、名を書き戻す）のやり直し。
cd D:/PoB_work/wt_c307fk || exit 1
OUT=D:/PoB_work/c307fk_work/mut; mkdir -p $OUT; rm -f $OUT/mut2.done
run(){ dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c307fk_art --filter "$2" > $OUT/$1.txt 2>&1; grep -E "^(成功|失敗)!|失敗 PriceOf" $OUT/$1.txt > $OUT/$1.res; }
python -I -X utf8 - <<'PY'
p='PriceOfBread.SimCore/EconomyStep.cs'; b=open(p,'rb').read()
o=b'else if (s.SmoothedMargin < coef.FactoryBankruptcyMargin'; assert b.count(o)==1
open(p,'wb').write(b.replace(o,b'else if (false && s.SmoothedMargin < coef.FactoryBankruptcyMargin'))
PY
run mu1b "FullyQualifiedName~FactoryEquipmentTests"
git checkout PriceOfBread.SimCore/EconomyStep.cs
python -I -X utf8 - <<'PY'
p='PriceOfBread.SimCore/Coefficients.cs'; b=open(p,'rb').read()
i=b.index(b'    public double ')
open(p,'wb').write(b[:i]+b'    public bool FactoryBankruptcyEnabled = true;\n'+b[i:])
PY
run mu2b "FullyQualifiedName~RetiredNameRosterTests"
git checkout PriceOfBread.SimCore/Coefficients.cs
echo done > $OUT/mut2.done
