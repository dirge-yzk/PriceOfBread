# (2262) 突然変異 mu14（講和の後も敵の売り手を飛ばす錠）と mu1 の回し直し（試験〈講和の次の探す番で成約が戻る〉）。使い方：python -I -X utf8 mutG3.py <使い捨ての木の道> <測る木>（使い捨ての木は消してから作り直す）
import os,shutil,subprocess,sys
t=sys.argv[1]; R=sys.argv[2]
D=['PriceOfBread.SimCore','PriceOfBread.Display','PriceOfBread.Runner','PriceOfBread.App','PriceOfBread.Tests','goods.json','PriceOfBread.slnx']
if os.path.isdir(t): shutil.rmtree(t)
os.makedirs(t); subprocess.run(['git','-C',R,'archive','-o',t+'.tar','HEAD',*D],check=True); shutil.unpack_archive(t+'.tar',t); os.remove(t+'.tar')
shutil.copy(R+'/PriceOfBread.Tests/EnemyTradeTests.cs',t+'/PriceOfBread.Tests/EnemyTradeTests.cs')
p=t+'/PriceOfBread.SimCore/BilateralMarket.cs'; b=open(p,'rb').read(); s=b.decode('utf-8')
L='if (enemy is not null && enemy[ni * nn + trL[sn].nation]) { prevS = s2; s2 = nextS![s2]; continue; }'
def go(n,a,c):
    assert s.count(a)==1,(n,s.count(a)); open(p,'wb').write(s.replace(a,c).encode('utf-8'))
    r=subprocess.run(['dotnet','test',t+'/PriceOfBread.Tests/PriceOfBread.Tests.csproj','-c','Release','-p:NuGetAudit=false','-nodeReuse:false','--filter','FullyQualifiedName~講和の次'],capture_output=True,cwd=t)
    o=r.stdout.decode('utf-8','replace'); print('==',n); print('\n'.join(l for l in o.splitlines() if 'warning' not in l and ('失敗' in l or 'error' in l or 'Assert' in l or 'Failure' in l))[:1500],flush=True)
go('mu1 敵の組を飛ばす行を消す',L,'')
K='(mktOf[t], trL[sn].r)'
s=s.replace(L,'{ bool en9 = enemy is not null && enemy[ni * nn + trL[sn].nation]; if (en9) Lk9.Add(%s); if (en9 || Lk9.Contains(%s)) { prevS = s2; s2 = nextS![s2]; continue; } }'%(K,K))
import re
m=re.search(r'sealed partial class InternationalMarket[^{]*\{',s); a=s[m.start():m.end()]
go('mu14 敵として飛ばした売り手を、講和の後も飛ばし続ける（錠）',a,a+' private static readonly System.Collections.Generic.HashSet<(object, object)> Lk9 = new(System.Collections.Generic.EqualityComparer<(object, object)>.Default);')
shutil.rmtree(t)
