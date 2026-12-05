import subprocess,sys,shutil
root='D:/PoB_work/wt_c184fc/'
f=root+'PriceOfBread.SimCore/Instruments/InstrumentsSlotcmp.cs'
orig=open(f,'rb').read()
muts={
 'M1':[("* s.Productivity * boost * 1.0 *","* s.Productivity * 1.0 *")],
 'M2':[("double share = slotsOn ? (sumScale > 1e-300 ? s.Scale / sumScale : 0.0) : s.Scale;","double share = s.Scale;")],
 'M3':[("        if (!Tg.Slotcmp) return;\n        var acc","        var acc"),("        if (!Tg.Slotcmp) return;\n        if (!SlotcmpAccs.TryGetValue","        if (!SlotcmpAccs.TryGetValue")],
}
for k,reps in muts.items():
    b=orig.decode('utf-8')
    for a,c in reps:
        assert a in b,(k,a)
        b=b.replace(a,c)
    open(f,'wb').write(b.encode('utf-8'))
    log='D:/PoB_work/c184fc_work/mut_%s.log'%k
    with open(log,'wb') as o:
        subprocess.run(['dotnet','test','PriceOfBread.Tests','-c','Release','--artifacts-path','D:/PoB_work/c184fc_art','--filter','FullyQualifiedName~InstrumentsSlotcmpTests|FullyQualifiedName~InstrumentHookClosureTests'],cwd=root,stdout=o,stderr=subprocess.STDOUT)
    open(f,'wb').write(orig)
open('D:/PoB_work/c184fc_work/mut.done','w').write('done')
