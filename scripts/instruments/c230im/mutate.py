import sys,subprocess,shutil
# 使い方: python -I -X utf8 mutate.py <worktree> <μ名>   本体を一時に書き換えて T7/T8 を回し、元へ戻す（コミットしない）
wt,mu=sys.argv[1],sys.argv[2]
p=wt+'/PriceOfBread.SimCore/World.cs'
orig=open(p,'rb').read()
old=b'? NearestColonyKm(t) / Coef.InvadeSailKmPerMonth : NearestColonyKm(t, sea: false) / Coef.InvadeMarchKmPerMonth;'
assert old in orig
new={'mu1':b'? NearestColonyKm(t, sea: false) / Coef.InvadeMarchKmPerMonth : NearestColonyKm(t) / Coef.InvadeSailKmPerMonth;',
     'mu2':b'? NearestColonyKm(t) / Coef.InvadeSailKmPerMonth : NearestColonyKm(t, sea: false) / Coef.InvadeSailKmPerMonth;',
     'mu3':b'? NearestColonyKm(t, sea: false) / Coef.InvadeSailKmPerMonth : NearestColonyKm(t, sea: false) / Coef.InvadeMarchKmPerMonth;'}[mu]
try:
    open(p,'wb').write(orig.replace(old,new))
    r=subprocess.run(['dotnet','test',wt+'/PriceOfBread.Tests','-c','Release','--artifacts-path','D:/PoB_work/c230im_art','--filter','FullyQualifiedName~InvadeRationTests.T7|FullyQualifiedName~InvadeRationTests.T8'],capture_output=True,text=True,encoding='utf-8',errors='replace')
    out=r.stdout
    open('D:/PoB_work/c230im_work/'+mu+'.log','w',encoding='utf-8').write(out)
    print(mu,[l for l in out.splitlines() if l.startswith('失敗 ') or '成功!' in l or '失敗!' in l or l.strip().startswith('失敗')][:6])
finally:
    open(p,'wb').write(orig)
