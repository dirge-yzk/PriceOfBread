import subprocess,sys
p='PriceOfBread.SimCore/Instruments/InstrumentsCapvan.cs'
orig=open(p,'rb').read().decode('utf8')
muts={
 'mu1':('if (!(gb > 0)) a[CvLockBudgetGate] += 1;','if (r.Pops[p.OwnerPopIndex].RemainingBudget <= 0) a[CvLockBudgetGate] += 1;'),
 'mu2':('a[CvUnsoldOld] += uns; ',''),
 'mu2b':('a[CvUnsoldNew] += uns; ',''),
 'mu3':('seatP = FactoryEquipment.SlotBundleCount(c) * EconomyStep.BundleCost(r, c) * (1.0 + c.ConstructionLaborWageFrac);','seatP = 1.0;'),
 'mu4':('double sm = z2.SInit ? PoliticalQuantities.Toward(z2.SmPrev, sv, c.FactoryMarginSmoothing) : sv;','double sm = sv;'),
}
for k,(a,b) in muts.items():
    assert orig.count(a)==1,k
    open(p,'wb').write(orig.replace(a,b).encode('utf8'))
    r=subprocess.run(['dotnet','test','PriceOfBread.Tests','-c','Release','--artifacts-path','D:/PoB_work/c225cv_art','--filter','FullyQualifiedName~CapvanInstrumentTests'],capture_output=True,text=True,encoding='utf8',errors='replace')
    out=[l.strip() for l in r.stdout.splitlines() if ('失敗' in l and '合格' in l) or l.strip().startswith('失敗 ') or 'CapvanInstrumentTests.T' in l and ('失敗' in l or 'Failed' in l)]
    print(k,out[:6],flush=True)
open(p,'wb').write(orig.encode('utf8'))
