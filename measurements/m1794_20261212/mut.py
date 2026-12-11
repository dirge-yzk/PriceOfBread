import sys
p='PriceOfBread.SimCore/Instruments/InstrumentsPricecost.cs'
b=open(p,'rb').read().decode('utf-8')
if sys.argv[1]=='A':
    l="                    capSeat[ri][g] += p.Capacity;   // (1794) 席の側の能力は充足 0 の作り手も数える（倒産でない全て）\n"
    assert l in b; b=b.replace(l,'')
    a="                    if (!(wt > 0)) continue;\n"; assert a in b
    b=b.replace(a,a+"                    capSeat[ri][g] += p.Capacity;\n")
else:
    a="if (p.Bankrupt || (uint)g"; assert b.count(a)==1
    b=b.replace(a,"if ((uint)g")
open(p,'wb').write(b.encode('utf-8'))
