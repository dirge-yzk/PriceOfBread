cd D:/PoB_work/wt_c266tq
O=D:/PoB_work/c266tq_work/mut_out.txt; : > $O
run(){ dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c266tq_art --filter "FullyQualifiedName~CrimeTests|FullyQualifiedName~PriceRoundTripTests" 2>&1 | grep -E "^ *(失敗|Failed|成功|失敗!)|合格|error" | head -8 >> $O; }
python -I -X utf8 - <<'PY'
p='PriceOfBread.SimCore/Crime.cs'
b=open(p,'rb').read().decode('utf-8')
a='c.CrimeBase * (1.0 - order) *'
assert a in b
b=b.replace(a,'c.CrimeBase * (1.0 - PoliticalQuantities.Clamp01(order / Math.Max(1e-9, criminal / regionPop))) *')
open(p,'wb').write(b.encode('utf-8'))
PY
echo "== M1 crime" >> $O; git diff -- PriceOfBread.SimCore > D:/PoB_work/c266tq_work/M1_crime.diff; run
git checkout -- PriceOfBread.SimCore
python -I -X utf8 - <<'PY'
p='PriceOfBread.SimCore/MarketFlow.cs'
b=open(p,'rb').read().decode('utf-8')
a='double flowIn = m.LastProduced;'
assert a in b
b=b.replace(a,'double flowIn = m.LastProduced + m.LastImport;')
open(p,'wb').write(b.encode('utf-8'))
PY
echo "== M2 flowIn" >> $O; git diff -- PriceOfBread.SimCore > D:/PoB_work/c266tq_work/M2_flow.diff; run
git checkout -- PriceOfBread.SimCore
echo "rc=0 done" > D:/PoB_work/c266tq_work/mut.done
