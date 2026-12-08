import subprocess,sys
f='PriceOfBread.SimCore/Instruments/InstrumentsNationgood.cs'
orig=open(f,'rb').read().decode('utf8')
muts={
 'mu1':('a.ImpQ[bi * a.Gc + good] += qty;','a.ImpQ[bi * a.Gc + good] += value;'),
 'mu1b':('a.ExpQ[si * a.Gc + good] += qty;','a.ExpQ[si * a.Gc + good] += value;'),
 'mu2':('a.ImpV[bi * a.Gc + good] += value + freight;','a.ImpV[bi * a.Gc + good] += value;'),
 'mu3':('F(price / n * w.FxRate)','F(price / n)'),
}
out=open('measurements/m1722_20261209_mut_g4.txt','wb')
for name,(a,b) in muts.items():
    s=orig
    if name=='mu1':
        s=s.replace(a,b).replace('a.ExpQ[si * a.Gc + good] += qty;','a.ExpQ[si * a.Gc + good] += value;')
    else:
        assert a in s,name; s=s.replace(a,b)
    open(f,'wb').write(s.encode('utf8'))
    r=subprocess.run('dotnet test PriceOfBread.Tests -c Release --artifacts-path D:/PoB_work/c214g4_art --filter "FullyQualifiedName~TradeInstrumentTests.G4_"',shell=True,capture_output=True)
    t=r.stdout.decode('utf8','replace')
    lines=[l for l in t.splitlines() if 'warning' not in l and ('Assert' in l or '失敗' in l or '成功' in l or 'error' in l.lower() or '期待' in l or '相関' in l or '中央値' in l or '運賃' in l or '換算' in l or '平均の値段' in l)][:6]
    out.write(('=== '+name+' ('+a+' -> '+b+')\n'+'\n'.join(l[:240] for l in lines)+'\n').encode('utf8'))
    open(f,'wb').write(orig.encode('utf8'))
out.close()
