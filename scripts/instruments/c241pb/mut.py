import subprocess,sys
p='PriceOfBread.SimCore/Instruments/InstrumentsPricecost.cs'
orig=open(p,'rb').read().decode('utf-8')
muts={
'mu1':('if (pr.Capacity != 0.0 || pr.Output != 0.0 ||','if (pr.Output != 0.0 ||'),
'mu2':('if (pr.LaborPopIndex >= 0 && pr.LaborPopIndex < r.Pops.Count && r.Pops[pr.LaborPopIndex].Size == 0.0) continue;',''),
'mu3':('a.BkDeadMoving[g] += bd[g]; } else { a.BkFrozen[g] += bk[g]; a.BkDeadFrozen[g] += bd[g]; }','a.BkDeadFrozen[g] += bd[g]; } else { a.BkFrozen[g] += bk[g]; a.BkDeadMoving[g] += bd[g]; }'),
'mu4':('if (priced) { a.BkMoving[g] += bk[g];','if (priced) { a.BkMoving[g] += bk[g]; a.BkMoving[g] += 0; a.BkFrozen[g] += bd[g];'),
}
for k in sys.argv[1:]:
    a,c=muts[k]; assert orig.count(a)==1,k
    open(p,'wb').write(orig.replace(a,c).encode('utf-8'))
    r=subprocess.run(['dotnet','test','PriceOfBread.Tests','-c','Release','--artifacts-path','D:/PoB_work/c241pb_art','--filter','FullyQualifiedName~InstrumentsPricecostTests'],capture_output=True,text=True,encoding='utf-8',errors='replace')
    lines=[l for l in r.stdout.splitlines() if '失敗 PriceOfBread' in l or '成功!' in l or '失敗!' in l]
    open(f'measurements/m1811_20261212/mut_{k}.txt','w',encoding='utf-8',newline='\n').write(f'{k}\n'+'\n'.join(lines)+'\n')
    open(p,'wb').write(orig.encode('utf-8'))
