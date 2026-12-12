import sys,subprocess
p='PriceOfBread.SimCore/BilateralMarket.cs'
orig=open('D:/PoB_work/c241sp_work/impl_final.cs','rb').read().decode('utf-8')
muts={
'mu1':("lbF > bestDelA && lbF >= secondDelA","lbF >= bestDelA && lbF >= secondDelA"),
'mu2':("if (!(plb < secondDelA || plb <= bestDelA)) {","if (true) {"),
'mu3':("if (!(plb < secondDelA || plb <= bestDelA)) {","if (!(plb <= bestDelA)) {"),
'mu4':("if (!(plb < secondDelA || plb <= bestDelA)) {","if (!(plb < secondDelA)) {"),
'mu5':("lbF > bestDelA && lbF >= secondDelA","lbF > bestDelA"),
}
for k,(a,b) in muts.items():
    assert orig.count(a)==1
    open(p,'wb').write(orig.replace(a,b).encode('utf-8'))
    r=subprocess.run(['dotnet','test','PriceOfBread.Tests','-c','Release','--artifacts-path','D:/PoB_work/c241sp_art','--filter','FullyQualifiedName~ClearingLazyFillTests'],capture_output=True,text=True,encoding='utf-8',errors='replace')
    lines=[l for l in r.stdout.splitlines() if '失敗' in l or '成功' in l or '[FAIL]' in l]
    print(k,'|',' ; '.join(l.strip()[:110] for l in lines),flush=True)
open(p,'wb').write(orig.encode('utf-8'))
