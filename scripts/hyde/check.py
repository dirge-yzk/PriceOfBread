import pickle,numpy as np,json
import os
B=os.environ.get('HYDE_WORK','D:/PoB_work/spare_1205/hyde1222').rstrip('/')+'/'   # 作業の置き場（in/・出力）
A=pickle.load(open(B+'agg.pkl','rb'));U=A['units'];R=A['res'];n=len(U)
O=pickle.load(open(B+'old_v3/agg.pkl','rb'))['res']
ix={u[0]:i for i,u in enumerate(U)}
print('名\t旧max1950\t新max1950\t新max1970\t新年和最大1950')
for nm in ['ジブラルタル','ポンディシェリ','バハマ','ザンジバル','チロエ','ラサ','カトマンズ','内陸ベンガル','中核ベンガル','マドラス','ボンベイ','ケープタウン','南アフリカ','スコーネ','コペンハーゲン','マレー','バタヴィア','マカッサル','パレルモ','キューバ','ジャマイカ','台北','上海','パース','バルナウル','アスンシオン','カンパラ','アイグン']:
    if nm in ix:
        i=ix[nm];print(nm,*['%.0f'%(v/10) for v in (O['max'][i],R['max50'][i],R['max70'][i],R['ysmax50'][i])],sep='\t')
    else:print(nm,'無し')
z=np.load(B+'assign_cells.npz',allow_pickle=True)
print('how share Mha',A['how_share'])
