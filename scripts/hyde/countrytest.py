# 国の照らし（足し算の確かめ）：州の和（州の表）と、同じ格子の生の箱の和。HYDE どうしの比べで、史料との比べではない（史料の表 1 も HYDE 由来）。
import pickle,numpy as np,h5py
import os
B=os.environ.get('HYDE_WORK','D:/PoB_work/spare_1205/hyde1222').rstrip('/')+'/'   # 作業の置き場（in/・出力）
A=pickle.load(open(B+'agg.pkl','rb'));U=A['units'];R=A['res']
f=h5py.File('D:/PoB_work/hyde_raw_1222/cropland.nc','r');y=1+f['time'][:].astype(float)/365.0;lat=f['lat'][:];lon=f['lon'][:]
def box(yr,a,b,c,d):
    i=int(np.argmin(abs(y-yr)));r=np.nonzero((lat>=a)&(lat<=b))[0];q=np.nonzero((lon>=c)&(lon<=d))[0]
    s=f['cropland'][i][r[0]:r[-1]+1,q[0]:q[-1]+1].astype(float);s[s<0]=0;return s.sum()/1e4
IND=lambda i:U[i][2] in('マラータ同盟','マイソール','ハイデラバード','シク連邦','デリー','アワド') or U[i][0] in('中核ベンガル','内陸ベンガル','マドラス','ボンベイ','ポンディシェリ')
ind=[i for i in range(len(U)) if IND(i)]
print('印：州の和（6 国＋英領 4 州＋ポンディシェリ）対 箱（北緯 8〜37・東経 66〜93。パキスタン・バングラデシュ・ネパールの一部を含む）百万 ha')
for yr in (1780,1900):
    s=sum(R[yr][i] for i in ind)/1e4;b=box(yr,8,37,66,93);print(yr,'州の和 %.1f 箱 %.1f 比 %.2f'%(s,b,s/b))
