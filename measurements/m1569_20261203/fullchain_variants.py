# 使い捨て：FullChain の工員の消滅の切り分け（pd の木の Catalog.cs と goods.json を 1 つずつ戻す）
import sys
v=sys.argv[1]; R='D:/PoB_work/wt_c177s2_pd/PriceOfBread.SimCore/'
def rep(f,o,n):
    p=R+f; b=open(p,'rb').read(); o=o.encode(); n=n.encode(); assert b.count(o)>=1,(f,o); b=b.replace(o,n,1); open(p,'wb').write(b)
if v=='rice04': rep('Catalog.cs','RiceId => 0.88,','RiceId => 0.4,')
if v=='labor05': rep('Catalog.cs','FlourId => 0.05, BreadId => 0.25,','FlourId => 0.5, BreadId => 0.5,')
if v=='bread05': rep('Catalog.cs','BreadId => 0.25,','BreadId => 0.5,')
if v=='flour05': rep('Catalog.cs','FlourId => 0.05,','FlourId => 0.5,')
if v=='yield10':
    rep('Catalog.cs','[I(WheatId,1.3)], GrainChain: true','[I(WheatId,1.0)], GrainChain: true')
    p=R+'goods.json'; b=open(p,'rb').read(); i=b.index('"name": "小麦粉"'.encode()); j=b.index(b'1.3',i); b=b[:j]+b'1.0'+b[j+3:]; open(p,'wb').write(b)
print('applied',v)
