import sys
root='D:/PoB_work/wt_c319tc/PriceOfBread.SimCore/'
m=sys.argv[1]
edits={
 'M1':('Fiscal.cs','{ kPoll = c.PollTaxRate * pollRate * p.Size; tax += kPoll; }','{ kPoll = 0; tax += kPoll; }'),
 'M2':('Politics.cs','        return refv - s;','        return 0.0;'),
 'M3':('Politics.cs','return PoliticalQuantities.Clamp01(c.WantWeight * PoliticalQuantities.Pos(want));','return 0.0;'),
 'M4':('Coefficients.cs','public double LivingRefSpeed = 0.03;','public double LivingRefSpeed = 1.0;'),
 'M5':('Coefficients.cs','public double LivingRefSpeed = 0.03;','public double LivingRefSpeed = 0.0;'),
 'M6':('EconomyStep.cs','                        p.NeedMet += met * needW;','                        p.NeedMet += 0 * met * needW;'),
}
f,a,b=edits[m]
s=open(root+f,'rb').read().decode('utf-8'); assert s.count(a)==1,(m,s.count(a)); open(root+f,'wb').write(s.replace(a,b).encode('utf-8'))
