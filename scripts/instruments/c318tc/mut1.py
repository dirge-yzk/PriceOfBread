import sys
root='D:/PoB_work/c318tc_work/t_base/PriceOfBread.SimCore/'
m=sys.argv[1]
edits={'M1':('Fiscal.cs','{ kPoll = c.PollTaxRate * pollRate * p.Size; tax += kPoll; }','{ kPoll = 0; tax += kPoll; }'),
 'M2':('Model.cs','public double NeedFill => NeedTotal > 1e-9 ? PoliticalQuantities.Clamp01(NeedMet / NeedTotal) : 1.0;','public double NeedFill => 1.0;'),
 'M3':('Politics.cs','return PoliticalQuantities.Clamp01(c.WantWeight * PoliticalQuantities.Pos(want));','return 0.0;')}
f,a,b=edits[m]
s=open(root+f,'rb').read().decode('utf-8'); assert s.count(a)==1,(m,s.count(a)); open(root+f,'wb').write(s.replace(a,b).encode('utf-8'))
