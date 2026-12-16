#!/bin/bash
# (1951) c277eq 突然変異 2 本（使い捨て：実行後に git checkout で戻す）
cd D:/PoB_work/wt_c277eq || exit 1
OUT=measurements/m1951_20261216_mut_eq.txt
: > $OUT
T="dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c277eq_art"
# (a) 欄を足し戻す
python -I -X utf8 - <<'PY'
f="PriceOfBread.SimCore/Coefficients.p04_trade.cs"; b=open(f,'rb').read().decode()
o="    // (1951) c277eq 旗 FactorySlots は焼き込んだ"; i=b.index(o); j=b.index("\n",i)
b=b[:i]+"    public double FactorySlots = 1;"+b[j:]; open(f,'wb').write(b.encode())
PY
echo "== (a) Coefficients に public double FactorySlots = 1; を足し戻す → RetiredNameRosterTests" >> $OUT
$T --filter "FullyQualifiedName~RetiredNameRosterTests" 2>&1 | grep -E "^\s+失敗 |失敗!|成功!|error" | cut -c1-200 >> $OUT
git checkout PriceOfBread.SimCore/Coefficients.p04_trade.cs
# (b) tsv に 1 行を戻す
git show 0f38423f8:scripts/instruments/flags/flag_life.tsv | grep -a "^FactorySlots	" > D:/PoB_work/c277eq_work/fs_row.txt
cat D:/PoB_work/c277eq_work/fs_row.txt >> scripts/instruments/flags/flag_life.tsv
echo "== (b) flag_life.tsv に消した 1 行（FactorySlots）を戻す → FlagLifeTableTests" >> $OUT
$T --filter "FullyQualifiedName~FlagLifeTableTests" 2>&1 | grep -E "^\s+失敗 |失敗!|成功!|error" | cut -c1-200 >> $OUT
git checkout scripts/instruments/flags/flag_life.tsv
echo "== 戻した後（元の木）で両方緑" >> $OUT
$T --filter "FullyQualifiedName~RetiredNameRosterTests|FullyQualifiedName~FlagLifeTableTests" 2>&1 | grep -E "失敗!|成功!|error" | cut -c1-200 >> $OUT
echo done > D:/PoB_work/c277eq_work/mut.done
