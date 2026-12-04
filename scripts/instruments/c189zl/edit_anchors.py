import sys
p='docs/機能の台帳.md'
b=open(p,'rb').read().decode('utf-8')
reps=[('MarketFlow.cs:257:double eD = demandRaw * System.Math.Pow(dev, -e)','MarketFlow.cs:262:double eD = demandRaw * DetMath.Pow(dev, -e)'),
('MarketFlow.cs:360:double p = rp * System.Math.Exp(L * (t + eh))','MarketFlow.cs:365:double p = rp * DetMath.Exp(L * (t + eh))'),
('MarketFlow.cs:42:double lnFloorWage = -System.Math.Log(coef.WageClampMin)','MarketFlow.cs:42:double lnFloorWage = -DetMath.Log(coef.WageClampMin)'),
('Discovery.cs:690:System.Math.Log(ratio)','Discovery.cs:655:DetMath.Log(ratio)'),
('Discovery.cs:923:s = x > 1.0 ? System.Math.Log(x) : 0','Discovery.cs:868:s = x > 1.0 ? DetMath.Log(x) : 0'),
('Meritocracy.cs:389:share[i] = Math.Exp(','Meritocracy.cs:384:share[i] = DetMath.Exp(')]
for a,c in reps:
    assert b.count(a)==1,a
    b=b.replace(a,c)
open(p,'wb').write(b.encode('utf-8'))
