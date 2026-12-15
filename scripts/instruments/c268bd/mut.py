import subprocess,sys
R='D:/PoB_work/wt_c268bd_mut/'
import os
FIRST=os.environ.get('ONLY','')
M=[
 ('Ma','PriceOfBread.SimCore/Catalog.cs','public static bool IsScarceMineral(int id) => id == SulfurId;','public static bool IsScarceMineral(int id) => id is GoldOreId or SulfurId or TinOreId or SaltpeterId or SilverId;','ResourceRowsTests'),
 ('Mb','PriceOfBread.SimCore/Catalog.cs','public static bool IsScarceMineral(int id) => id == SulfurId;','public static bool IsScarceMineral(int id) => false;','ResourceRowsTests'),
 ('Mc','PriceOfBread.SimCore/BilateralMarket.cs','        land = viaLand < viaSea;\n        return Math.Min(viaSea, viaLand);','        land = false;\n        return viaSea;','TransitTests'),
 ('Md','PriceOfBread.SimCore/BilateralMarket.cs','            landNode[t0] = nd;','            landNode[t0] = -1;','TransitTests'),
 ('Me','PriceOfBread.SimCore/Transport.cs','                if (!(terrLay > 0)) terrLay = 1.0;\n','                if (!(terrLay > 0)) terrLay = 1.0; terrLay = 1.0;\n','RailPairedBuyTests'),
]
out=[]
for name,f,o,n,flt in M:
    if FIRST and name not in FIRST.split(','): continue
    p=R+f; b=open(p,'rb').read().decode('utf8')
    assert b.count(o)>=1,(name,b.count(o))
    open(p,'wb').write(b.replace(o,n).encode('utf8'))
    r=subprocess.run(['dotnet','test','PriceOfBread.Tests','-c','Release','--artifacts-path','D:/PoB_work/c268bd_mart','--filter','FullyQualifiedName~'+flt],cwd=R,capture_output=True,text=True,encoding='utf8')
    lines=[l for l in r.stdout.split('\n') if l.strip().startswith('失敗 ') or '失敗!' in l or '成功!' in l or 'error CS' in l]
    out.append(name+' '+flt+' :: '+' | '.join(l.strip()[:160] for l in lines[:6]))
    open(p,'wb').write(b.encode('utf8'))
open('D:/PoB_work/c268bd_work/mut_out.txt','wb').write('\n'.join(out).encode('utf8'))
open('D:/PoB_work/c268bd_work/mut.done','wb').write(b'done')
