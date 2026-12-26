import pickle,numpy as np,json,collections
import os,sys
B=os.environ.get('HYDE_WORK','D:/PoB_work/spare_1205/hyde1222').rstrip('/')+'/'   # 作業の置き場（in/・出力）
A=pickle.load(open(B+'agg.pkl','rb'));units=A['units'];res=A['res'];n=len(units)
sys.path.insert(0,B)
from lab import landmass
Ld={x['name']:x for x in landmass(B+'in/landmass.json')}
ys=[1780,1800,1850,1900,1910,1950]
f=lambda v:'%.1f'%(v/10)  # km2 -> 千ha（1 km2＝100 ha）
hdr=['name','kind','owner','lat','lon','landmass','max1950_kha','max1970_kha','ysmax1950_kha','ysmax1970_kha']+['y%d_kha'%y for y in ys]+['far500km_share_of_max1970','far1000km_share_of_max1970']
rows=['\t'.join(hdr)]
for i,u in enumerate(units):
    mx=res['max70'][i];L=Ld[u[0]]
    rows.append('\t'.join([u[0],u[1],u[2],str(L['lat']),str(L['lon']),L['landmass'],f(res['max50'][i]),f(mx),f(res['ysmax50'][i]),f(res['ysmax70'][i])]+[f(res[y][i]) for y in ys]+['%.3f'%(A['d500'][i]/mx if mx else 0),'%.3f'%(A['d1000'][i]/mx if mx else 0)]))
open(B+'province_cropland.tsv','w',encoding='utf8').write('\n'.join(rows)+'\n')
own=collections.OrderedDict()
for i,u in enumerate(units): own.setdefault(u[2],[]).append(i)
S=lambda ix,k:sum(res[k][i] for i in ix)/1e4
print('国（本国州の和・百万ha）\t格子最大1950\t格子最大1970\t州年和最大1950\t州年和最大1970\t1780\t1900\t1910')
for o in ['日本','朝鮮','イギリス','フランス','オーストリア','プロイセン','ロシア','アメリカ','スペイン','清']:
    ix=[i for i in own[o] if units[i][1]=='本国州']
    print(o+'\t'+'\t'.join('%.2f'%S(ix,k) for k in ['max50','max70','ysmax50','ysmax70',1780,1900,1910]))
ind=[i for i,u in enumerate(units) if u[2] in('マラータ同盟','マイソール','ハイデラバード','シク連邦','デリー','アワド') or u[0] in('中核ベンガル','内陸ベンガル','マドラス','ボンベイ','ポンディシェリ')]
print('印（6 国＋英領 4 州＋ポンディシェリ）\t'+'\t'.join('%.2f'%S(ind,k) for k in ['max50','max70','ysmax50','ysmax70',1780,1900,1910]))
print('世界 格子最大1950/1970',res['max50'].sum()/1e4,res['max70'].sum()/1e4,'1780/1900',res[1780].sum()/1e4,res[1900].sum()/1e4)
