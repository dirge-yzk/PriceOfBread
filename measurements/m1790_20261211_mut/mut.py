import sys,subprocess
p='PriceOfBread.SimCore/Instruments/InstrumentsPopClose.cs'
M={'M1':(b'ShadowFamineK = 4.9',b'ShadowFamineK = 4.0'),
 'M2':(b'if (!p.IsSoldier) men +=',b'men +='),
 'M3':(b'DetMath.Exp(-ShadowFamineH1 * DetMath.Pow(def, ShadowFamineK))',b'(ShadowFamineH1 * DetMath.Pow(def, ShadowFamineK))'),
 'M4':(b'ShadowBaseDeathTarget = 0.030',b'ShadowBaseDeathTarget = 0.035'),
 'M5':(b'natBirths * sh.Couples / natCouples',b'natBirths / w.Regions.Count')}
k=sys.argv[1]; a,c=M[k]
b=open(p,'rb').read(); assert b.count(a)==1; open(p,'wb').write(b.replace(a,c))
