import pickle
B='D:/PoB_work/keep_2207/base_ins/'
N=['フランス','イギリス','プロイセン','オーストリア','ロシア','アメリカ','日本','清','ネーデルラント','スペイン']
out={}
for s in range(1,11):
    with open(B+f'pop_s{s}.tsv',encoding='utf-8') as f:
        h=f.readline().rstrip('\n').split('\t'); ix={k:i for i,k in enumerate(h)}
        ci=[ix[k] for k in('popK','poolK','share0to14','fertileWomenShare','share60plus')]
        for l in f:
            if l[0]!='C': continue
            a=l.rstrip('\n').split('\t')
            if a[4] not in N: continue
            out[(s,a[4],int(a[1]),int(a[5]))]=[float(a[i]) if a[i] not in('','-') else float('nan') for i in ci]
    print(s,len(out),flush=True)
pickle.dump(out,open('pool.pkl','wb'),4)
