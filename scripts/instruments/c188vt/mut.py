import sys
m=sys.argv[1]
def sub(p,a,b):
    d=open(p,'rb').read().decode('utf-8'); assert d.count(a)==1,(p,a); open(p,'wb').write(d.replace(a,b).encode('utf-8'))
S='PriceOfBread.SimCore/SelfPlay.cs'; I='PriceOfBread.SimCore/Instruments/InstrumentsAiBuild.cs'
if m=='A': sub(I,'return p is null || !FactoryEquipment.Eligible(p); }','return false; }')
if m=='B': sub(S,'Instruments.AiBuildPick(w, w.Regions[ri], oldGr[ri], bestGr[ri])','Instruments.AiBuildPick(w, w.Regions[ri], bestGr[ri], oldGr[ri])')
if m=='C': sub(S,'if (oldGr is not null && val.ScoreBeforeFill > oldScoreR![ri])','if (oldGr is not null && ReferenceEquals(World.FindFactory(rg, pr.GoodId), pr) && val.ScoreBeforeFill > oldScoreR![ri])')
