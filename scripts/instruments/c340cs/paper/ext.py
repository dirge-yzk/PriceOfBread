import pickle,sys
# 国×階級×四半期を抜く
B='D:/PoB_work/keep_2207/base_ins/'
N=['フランス','イギリス','プロイセン','オーストリア','ロシア','アメリカ','日本','清','ネーデルラント','スペイン']
out={}
for s in range(1,11):
    with open(B+f'clsflow_s{s}.tsv',encoding='utf-8') as f:
        h=f.readline().rstrip('\n').split('\t'); ix={k:i for i,k in enumerate(h)}
        cols=['sizeK','birthsK','deathsK','deathsFamineK','moveInK','moveOutK','riseFromMiddleK','riseFromMerchantK','riseFromArtisanK','fallOutK','jobSearchOutK','migrationInK','migrationOutK','draftInK','draftOutK','soldierRedistK','ruralUrbanInK','ruralUrbanOutK','xferOutK','xferInK','riseOutK']
        ci=[ix[c] for c in cols]
        for l in f:
            a=l.rstrip('\n').split('\t')
            if a[2] not in N: continue
            out[(s,a[2],int(a[0]),int(a[3]),a[-1])]=[float(a[i]) for i in ci]
    print(s,len(out),flush=True)
pickle.dump((cols,out),open('cls.pkl','wb'),4)
