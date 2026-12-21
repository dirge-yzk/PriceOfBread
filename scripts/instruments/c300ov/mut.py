# 突然変異 μ1〜μ3：引数 1〜3 で InstrumentsOpening.cs を書き換える（使い捨て＝試験の後 git checkout で戻す）
import sys
p='PriceOfBread.SimCore/Instruments/InstrumentsOpening.cs'
b=open(p,'rb').read().decode()
m=sys.argv[1]
def rep(a,c):
    global b
    assert b.count(a)==1,a
    b=b.replace(a,c)
if m=='1': rep('famMonth = d >= 0 ? d : double.NaN;','famMonth = 0;')
elif m=='2': rep('C(sStock[k] / sDem[k]);','C(sStock[k] / sN[k]);')
elif m=='3': rep('\\tdTaxRateFromOpened");','\\tdTaxRateFromOpened\\tnavalFuelWant");'); rep('for (int k = 0; k < 5; k++) C(ow.OpenedBudget is { } ob ? bud[k] - ob[k] : double.NaN);','for (int k = 0; k < 5; k++) C(ow.OpenedBudget is { } ob ? bud[k] - ob[k] : double.NaN); C(0.0);')
open(p,'wb').write(b.encode())
