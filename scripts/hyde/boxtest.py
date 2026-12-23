# 耕地の地域の箱ごとに、期待する州（または国）が過半を取るかの確かめ。州の和の側の試験（HYDE どうしの足し算の確かめとは別）
import pickle,numpy as np,h5py,collections
import os
B=os.environ.get('HYDE_WORK','D:/PoB_work/spare_1205/hyde1222').rstrip('/')+'/'   # 作業の置き場（in/・出力）
A=pickle.load(open(B+'agg.pkl','rb'));U=A['units'];n=len(U)
z=np.load(B+'assign_cells.npz',allow_pickle=True);ri,ci,asg=z['ri'],z['ci'],z['asg']
f=h5py.File('D:/PoB_work/hyde_raw_1222/cropland.nc','r');y=1+f['time'][:].astype(float)/365.0
lat=f['lat'][:];lon=f['lon'][:]
mx=np.zeros(len(ri))
for a in z['yrs']:
    s=f['cropland'][int(np.argmin(abs(y-a)))][ri,ci].astype(float);s[s<0]=0;s[~np.isfinite(s)]=0;mx=np.maximum(mx,s)
la=lat[ri];lo=lon[ci]
# (名,lat0,lat1,lon0,lon1,期待する単位名の集合 or 国名の集合)
T=[('ビハール',24.5,26.4,83.4,88.2,{'内陸ベンガル'},set()),
('アッサム',25.5,27.5,90,95,{'中核ベンガル'},set()),
('チベット高原',29,33,88,96,{'ラサ'},set()),
('ネパールの山(北緯28.3以北)',28.3,30,81,88,{'カトマンズ'},set()),
('台湾',22,25.4,120,122.1,{'台北'},set()),
('北海道',41.5,45.6,139.8,145.9,{'蝦夷地'},set()),
('本州四国九州',31,41.4,129.5,142.2,set(),{'日本'}),
('アイルランド',51.4,55.4,-10.6,-6.0,{'ダブリン'},set()),
('スコーネ',55.4,56.4,12.6,14.4,set(),{'スウェーデン'}),
('ジャマイカ',17.7,18.6,-78.4,-76.2,{'ジャマイカ'},set()),
('キューバ',20,23.3,-85,-74.1,{'キューバ'},set()),
('ユカタン',19.8,21.4,-90.3,-87.5,set(),{'スペイン'}),
('フロリダ',25,30.5,-87.5,-81,{'ルイジアナ・フロリダ'},set()),
('シチリア',36.6,38.4,12.3,15.7,{'パレルモ','メッシーナ'},set()),
('ブリテン島',50,58,-5.5,1.7,set(),{'イギリス'}),
('ジャワ',-8.9,-6.0,105,114.6,set(),set()),
('ザンジバル島',-6.5,-5.7,39.1,39.6,{'ザンジバル'},set()),
('ジブラルタル周辺',36.0,36.3,-5.5,-5.2,set(),set()),
('ポンディシェリ周辺(12km)',11.7,12.1,79.6,79.95,set(),set()),
('フロリダ南端',25,27,-82,-80,{'ルイジアナ・フロリダ'},set()),
('ガンジス中流',25,27,78,83,set(),{'アワド','デリー','マラータ同盟'}),
('スマトラ',-5.5,5.7,95,106,set(),set()),
('ボルネオ',-4,7,108.7,119,set(),set()),
('朝鮮半島',34,42.5,125,129.5,set(),{'朝鮮'}),
]
own=lambda k:U[k][2]
print('箱\t和(百万ha)\t期待の取り分\t上位3\t判定')
bad=0
for nm,a,b,c,d,eu,eo in T:
    m=(la>=a)&(la<=b)&(lo>=c)&(lo<=d);tot=mx[m].sum()
    cnt=collections.Counter()
    for k,v in zip(asg[m],mx[m]):cnt[U[k][0] if k>=0 else '-']+=v
    share=None
    if eu or eo:
        share=sum(v for k,v in zip(asg[m],mx[m]) if k>=0 and (U[k][0] in eu or own(k) in eo))/tot
    top=sorted(cnt.items(),key=lambda t:-t[1])[:3]
    ok='' if share is None else ('OK' if share>0.5 else 'NG');bad+=ok=='NG'
    print('%s\t%.2f\t%s\t%s\t%s'%(nm,tot/1e4,'' if share is None else '%.2f'%share,' '.join('%s%.2f'%(k,v/1e4) for k,v in top),ok))
print('NG',bad)
