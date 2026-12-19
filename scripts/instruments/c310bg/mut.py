import subprocess,sys
R='D:/PoB_work/wt_c310bg/'
def unused():
    b=open(R+p,'rb').read().decode('utf-8'); assert b.count(old)==1,(p,old); open(R+p,'wb').write(b.replace(old,new).encode('utf-8'))
M={
'mu1':('PriceOfBread.SimCore/EconomyStep.cs',"        int n = r.Markets.Length;\n        if (!(Catalog.BuildingId < n","        return ConsBundle.Steel(c);\n        int n = r.Markets.Length;\n        if (!(Catalog.BuildingId < n",'BuildingGoodBundleTests'),
'mu2':('PriceOfBread.SimCore/Simulation.cs',"            bool isFactory = d.Inputs.Length > 0;\n","            if (d.Id == Catalog.BuildingId) continue;\n            bool isFactory = d.Inputs.Length > 0;\n",'BuildingGoodBundleTests|FullChainTests'),
'mu3':('PriceOfBread.SimCore/EconomyStep.cs',"        => c.ConsBuilding * Catalog.RefPrices[Catalog.BuildingId] + c.ConsMachine * Catalog.RefPrices[c.MachineGoodId];","        => c.ConsSteel * Catalog.RefPrices[c.SteelGoodId] + c.ConsMachine * Catalog.RefPrices[c.MachineGoodId] + c.ConsCement * Catalog.RefPrices[c.CementGoodId] + c.ConsLumber * Catalog.RefPrices[c.LumberGoodId];",'BuildingGoodBundleTests|FactorySlotTests|PrivateInvestmentScaleTests'),
'mu4':('PriceOfBread.SimCore/EconomyStep.cs',"if (!(Catalog.BuildingId < n && c.MachineGoodId < n)) return ConsBundle.Steel(c);","",'BuildingGoodBundleTests'),
}

import os
out=open('D:/PoB_work/c310bg_work/mut_out.txt','wb')
def log(t): out.write((t+'\n').encode('utf-8')); out.flush()
for k,(p,old,new,flt) in M.items():
    # mu2 の isFactory 行は 1 か所だけとは限らない＝最初の 1 か所だけ
    b=open(R+p,'rb').read().decode('utf-8')
    assert b.count(old)>=1,(k,'no match')
    i=b.rindex(old) if k=='mu2' else b.index(old)
    open(R+p,'wb').write((b[:i]+new+b[i+len(old):]).encode('utf-8'))
    f='|'.join('FullyQualifiedName~'+x for x in flt.split('|'))
    r=subprocess.run(['dotnet','test','PriceOfBread.Tests','-c','Release','--artifacts-path','D:/PoB_work/c310bg_art','--no-restore','--filter',f],cwd=R,capture_output=True)
    t=r.stdout.decode('utf-8','replace')
    lines=[l for l in t.splitlines() if ('失敗' in l and '合格' in l) or 'error' in l.lower()]
    failed=[l.strip() for l in t.splitlines() if l.strip().startswith('失敗 ')][:6]
    log(k+' exit='+str(r.returncode)+' '+' / '.join(lines[:2])); [log('   '+x[:160]) for x in failed]
    subprocess.run(['git','checkout','--',p],cwd=R)
log('done')
