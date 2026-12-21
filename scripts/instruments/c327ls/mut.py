import sys, subprocess
F='PriceOfBread.SimCore/Instruments/InstrumentsLandsale.cs'
M={'M1':('double claimLand = kLand * mul;','double claimLand = kLand;'),
   'M2':('a.MPaidCopy += claimLand * rp;','a.MPaidCopy += claimLand;'),
   'M3':('p.Size <= 1e-12) a.MEmpty++','p.Size > 1e-12) a.MEmpty++')}
orig=open(F,'rb').read()
for k,(o,n) in M.items():
    s=orig.decode('utf8'); assert s.count(o)==1,(k,s.count(o))
    open(F,'wb').write(s.replace(o,n).encode('utf8'))
    r=subprocess.run(['dotnet','test','PriceOfBread.Tests','-c','Release','--artifacts-path','D:/PoB_work/c327ls_art','--filter','FullyQualifiedName~LandsaleInstrumentTests.T12|FullyQualifiedName~LandsaleInstrumentTests.T13'],capture_output=True,text=True,encoding='utf8',errors='replace')
    out=[l.strip()[:200] for l in r.stdout.splitlines() if ('失敗' in l or 'Failed' in l or '成功!' in l or 'Assert' in l)]
    print(k,'rc',r.returncode,*out[:6],sep='\n  ',flush=True)
open(F,'wb').write(orig)
print('restored')
