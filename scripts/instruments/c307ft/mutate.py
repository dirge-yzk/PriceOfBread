import sys
p='PriceOfBread.Display/FiscalTables.cs'
b=open(p,'rb').read().decode('utf8')
m=sys.argv[1]
if m=='1':   # 最後の月の値へ戻す
    old="if (taxSum > 0) { double k = taxLedger / taxSum;"; new="if (taxSum > 0) { double k = 1.0;"
elif m=='2': # 4 つに等しく分ける
    old="aIncome *= k; aProg *= k; aPoll *= k; aLand *= k; }"; new="aIncome = aProg = aPoll = aLand = taxLedger / 4.0; }"
else:        # 和 0 の枝を外す（0 で割る）
    old="if (taxSum > 0) { double k"; new="if (true) { double k"
assert b.count(old)==1
open(p,'wb').write(b.replace(old,new).encode('utf8'))
