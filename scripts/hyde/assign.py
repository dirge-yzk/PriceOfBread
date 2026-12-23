# 耕地の格子を州へ割る（版 4・1 本）。入力は in/ の写しと cropland.nc。出力は assign_cells.npz・agg.pkl。
# 決め方：窓＝1780〜1970 年 10 年ごと 20 枚（欠け−9999 は 0）。格子ごとの最大が正のマスを全て割る。
#  1) 単位の点は landmass.json の座標（places.json は港の座標の州がある）
#  2) 格子の陸の塊は landmask_land.bin（0.1 度）の陸のつながり（8 近傍）。同じつながりの中に別の陸の塊の名（landmass.json）の単位が混じる時だけ、格子の最も近い塊の名で絞る
#  3) 同じつながりの中で最も近い単位へ。つながりに単位が無い時だけ、旧の道（同じ塊の名の最も近い単位）
#  4) 飛び地（ENCLAVE）は半径 ENCLAVE_KM の内の格子だけを受ける。割り付け用の補い点（EXTRA）は、名簿の持ち主の単位へ渡す
import json,h5py,numpy as np,pickle,sys
import os
B=os.environ.get('HYDE_WORK','D:/PoB_work/spare_1205/hyde1222').rstrip('/')+'/'   # 作業の置き場（in/・出力）
ENCLAVE={'ジブラルタル':12.0,'ポンディシェリ':12.0}   # 〈AI の推奨・確認待ち〉都市だけの単位
EXTRA=[('アッサム(割り付け用の補い点)',26.14,91.74,'中核ベンガル','eurasia'),('フロリダ半島(割り付け用の補い点)',28.5,-81.5,'ルイジアナ・フロリダ','north-america')] # 〈AI の推奨・確認待ち〉アッサムはゲームに州が無い（1783 年の英領の側へ）。フロリダ半島は 1783 年にスペイン領（東フロリダ）で最も近い米の点が取っていた
p={x['name']:x for x in json.load(open(B+'in/places.json',encoding='utf8'))}
L=json.load(open(B+'in/landmass.json',encoding='utf8'));Ld={x['name']:x for x in L};w=json.load(open(B+'in/world.json',encoding='utf8'))
def xyz(la,lo):
    la=np.radians(la);lo=np.radians(lo);return np.stack([np.cos(la)*np.cos(lo),np.cos(la)*np.sin(lo),np.sin(la)],-1)
units=[]
for n in w['nations']:
    for pr in n['provinces']: units.append((pr['city'],'本国州',n['name']))
    for c in n.get('initialColonies',[]): units.append((c['name'],'初期植民地',n['name']))
for a in w['abstractTargets']:
    for c in a['colonies']: units.append((c['name'],'標的の植民地','標的:'+a['name']))
assert len({u[0] for u in units})==len(units)
n=len(units);uidx={u[0]:i for i,u in enumerate(units)}
# 陸のつながり：まず landmask.bin（細かい・Chiloé などの島が離れる）を 0.2 度まで寄せて引く。引けない時だけ landmask_land.bin（海峡をつなげる版）で 0.6 度まで寄せ、番号を 1e7 ずらす
import sys;sys.path.insert(0,B)
from lab import label,Nx,Ny
compA=label(B+'in/landmask.bin',True);compB=label(B+'in/landmask_land.bin',True)
offsA=sorted([(dy,dx) for dy in range(-2,3) for dx in range(-2,3)],key=lambda t:t[0]**2+t[1]**2)
offsB=sorted([(dy,dx) for dy in range(-6,7) for dx in range(-6,7)],key=lambda t:t[0]**2+t[1]**2)
def snap(comp,offs,lat,lon):
    yi=np.clip(((90-lat)/0.1).astype(int),0,Ny-1);xi=np.floor((lon+180)/0.1).astype(int)%Nx
    out=comp[yi,xi].copy()
    for dy,dx in offs:
        todo=out<0
        if not todo.any():break
        out[todo]=comp[np.clip(yi[todo]+dy,0,Ny-1),(xi[todo]+dx)%Nx]
    return out
def comp_of(lat,lon):
    lat=np.asarray(lat,float);lon=np.asarray(lon,float)
    return snap(compA,offsA,lat,lon),snap(compB,offsB,lat,lon)
# 点（単位＋補い）
ptn=[u[0] for u in units];ptl=[(Ld[u[0]]['lat'],Ld[u[0]]['lon']) for u in units];ptlm=[Ld[u[0]]['landmass'] for u in units];ptown=list(range(n))
for nm,la,lo,own,lmn in EXTRA:
    ptn.append(nm);ptl.append((la,lo));ptlm.append(lmn);ptown.append(uidx[own])
ptl=np.array(ptl);P=xyz(ptl[:,0],ptl[:,1]);ptlm=np.array(ptlm);ptown=np.array(ptown);pta,ptb=comp_of(ptl[:,0],ptl[:,1])
import collections as _co
_cnt=_co.Counter(x['landmass'] for x in L)
isl=np.array([_cnt[ptlm[i]]==1 for i in range(len(ptn))]) # 島の単位＝その陸の塊の名の点が 1 つだけ（landmass.json）。島は細かい陸マスク、それ以外は海峡と川をつなげる陸マスクでつながりを見る
print('島の単位',[ptn[i] for i in range(len(ptn)) if isl[i]])
enc=np.array([ptn[i] in ENCLAVE for i in range(len(ptn))]);enckm=np.array([ENCLAVE.get(ptn[i],0.0) for i in range(len(ptn))])
Lx=xyz(np.array([x['lat'] for x in L]),np.array([x['lon'] for x in L]));Llm=np.array([x['landmass'] for x in L])
f=h5py.File('D:/PoB_work/hyde_raw_1222/cropland.nc','r')
y=1+f['time'][:].astype(float)/365.0
yrs=list(range(1780,1971,10));idx=[int(np.argmin(abs(y-a))) for a in yrs]
lat=f['lat'][:];lon=f['lon'][:];cr=f['cropland']
data=np.zeros((len(yrs),2160,4320),np.float32)
for k,i in enumerate(idx):
    a=cr[i];a[a<-1000]=0;a[~np.isfinite(a)]=0;data[k]=a
mx=data.max(0);print('world max-sum Mha (20 frames)',mx.sum()/1e4)
ri,ci=np.nonzero(mx>0);print('cells',len(ri))
la=lat[ri];lo=lon[ci];C=xyz(la,lo);cca,ccb=comp_of(la,lo)
asg=np.full(len(ri),-1);dist=np.zeros(len(ri));lmc=np.empty(len(ri),object);how=np.zeros(len(ri),np.int8)
for s in range(0,len(ri),20000):
    c=C[s:s+20000];m=len(c)
    d=((c[:,None,:]-Lx[None])**2).sum(-1);lmc[s:s+m]=Llm[d.argmin(1)]
    d2=((c[:,None,:]-P[None])**2).sum(-1);km=2*6371*np.arcsin(np.sqrt(d2.clip(0,4))/2)
    clm=lmc[s:s+m];ca=cca[s:s+m];cb=ccb[s:s+m]
    sameC=np.where(isl[None],((ca[:,None]==pta[None])&(ca[:,None]>=0))|(((ca[:,None]<0)|(pta[None]<0))&(cb[:,None]==ptb[None])&(cb[:,None]>=0)),(cb[:,None]==ptb[None])&(cb[:,None]>=0))
    # 塊の名の絞り：同じつながりの点の中に同じ塊の名の点があれば絞る
    sameL=sameC&(clm[:,None]==ptlm[None])
    use=np.where(sameL.any(1,keepdims=True),sameL,sameC)
    ok_enc=(~enc[None])|(km<=enckm[None])
    use=use&ok_enc
    dd=np.where(use,d2,9.0);k=dd.argmin(1);good=dd[np.arange(m),k]<8
    # 旧の道（つながりに点が無い）：同じ塊の名の最も近い点
    old=(clm[:,None]==ptlm[None])&ok_enc;do=np.where(old,d2,9.0);ko=do.argmin(1);goodo=do[np.arange(m),ko]<8
    kk=np.where(good,k,ko);gg=good|goodo
    asg[s:s+m]=np.where(gg,ptown[kk],-1);dist[s:s+m]=km[np.arange(m),kk];how[s:s+m]=np.where(good,1,np.where(goodo,2,0))
np.savez_compressed(B+'assign_cells.npz',ri=ri,ci=ci,asg=asg,dist=dist,lmc=lmc.astype(str),how=how,yrs=yrs)
vals=data[:,ri,ci].astype(np.float64);mxv=vals.max(0)
def agg(v):
    out=np.zeros(n+1);ok=asg>=0;np.add.at(out,asg[ok],v[ok]);out[n]=v[~ok].sum();return out
i50=yrs.index(1950)
res={'max70':agg(mxv),'max50':agg(vals[:i50+1].max(0))}
for k,a in enumerate(yrs): res[a]=agg(vals[k])
res['ysmax70']=np.max([res[a] for a in yrs],0);res['ysmax50']=np.max([res[a] for a in yrs if a<=1950],0)
d500=agg(np.where(dist>500,mxv,0));d1000=agg(np.where(dist>1000,mxv,0))
pickle.dump(dict(units=units,res=res,d500=d500,d1000=d1000,yrs=yrs,how_share={int(h):float(mxv[how==h].sum()/1e4) for h in (0,1,2)}),open(B+'agg.pkl','wb'))
# 確かめ（割り付け漏れ 0）：州の和＋割り付けなし＝格子の生の和
tot=float(mx.sum()/1e4);s70=float(res['max70'].sum()/1e4)
print('max70 sum(units+unassigned) Mha %.3f  grid raw %.3f  diff %.6f'%(s70,tot,s70-tot))
print('unassigned max70 Mha %.3f ; via comp %.1f fallback-old %.1f none %.1f'%(res['max70'][n]/1e4,*[mxv[how==h].sum()/1e4 for h in (1,2,0)]))
print('max50 units %.1f max70 units %.1f'%(res['max50'][:n].sum()/1e4,res['max70'][:n].sum()/1e4))
