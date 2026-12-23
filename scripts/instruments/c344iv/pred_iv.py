# (2227) c344iv 予言の出し直し。用法: python -I -X utf8 pred_iv.py 資本家,技師,教師,官僚,医者,商人 0.3（基線の生だけ）：層を 貴族と聖職者 U・近代エリート M・ほか C に分け、票の声の倍を外した時の重みの取り分と族の割合の動きを手計算する
import sys,csv,statistics as st
from collections import defaultdict
raw='D:/PoB_work/keep_2226/base_ins'
U={'貴族','聖職者'};M=set(sys.argv[1].split(','));sub=float(sys.argv[2])
IDEO=['Traditionalism','Reactionism','Liberalism','Republicanism','Nationalism','Socialism','Communism','Anarchism','Imperialism','Fascism','Royalism'];FAM={2:1,3:1,5:2,6:2,7:2}
PER=lambda y:'1783-99' if y<1800 else '1800-49' if y<1850 else '1850-99' if y<1900 else '1900-50'
fU=(.79,.19,.02);fM=(.25,.65,.10)   # 層の型の重み BaseWeights から（貴族：地代 0〜1 の中ほど・近代エリート：豊かさ 0〜1 の中ほど）
def rows(n,s):
    with open(f'{raw}/{n}_s{s}.tsv',encoding='utf-8',newline='') as f:
        r=csv.reader(f,delimiter='\t');h=next(r);ix={k:i for i,k in enumerate(h)}
        for x in r:
            if x: yield ix,x
D=defaultdict(lambda:defaultdict(list));P=defaultdict(list)
for s in range(1,11):
    cl=defaultdict(lambda:[0.,0.,0.,0.]);suf={};lit={};nat={}
    for ix,x in rows('class',s):
        t=x[0]
        if t[0]!='q': continue
        c=x[4];g=0 if c in U else 1 if c in M else 3 if c=='兵士' else 2
        cl[x[1],int(t[1:])][g]+=float(x[5])
    for ix,x in rows('scalars',s): suf[x[ix['nation']],int(x[ix['quarter']])]=(int(x[ix['year']]),int(float(x[ix['suffrage']])))
    for ix,x in rows('reform',s): lit[x[ix['nation']],int(x[ix['quarter']])]=float(x[ix['literacyShare']])
    for ix,x in rows('ideology',s):
        f=[0.,0.,0.]
        for i,k in enumerate(IDEO): f[FAM.get(i,0)]+=float(x[ix['ideoNational'+k+'Share']])
        nat[x[ix['nation']],int(x[ix['quarter']])]=f
    acc=defaultdict(list)
    for k,z in cl.items():
        if k[1]%4!=3 or k not in suf or k not in nat or sum(nat[k])<.5: continue
        y,q=suf[k];tot=sum(z)
        if tot<=0: continue
        v=[.85,.7+.3*.5*(1 if q>=1 else sub),.85 if q>=2 else .7,1.0 if q==2 else .7]
        if q==3: v=[1]*4
        P[PER(y),q].append(z[0]/tot)
        for mode in (0,1):
            if mode==0: co=[1,1,1,1]
            else:
                L=lit.get(k)
                if L is None: continue
                up=z[0]+z[1];lc=max(.05,(L*tot-.93*up)/(tot-up)) if tot>up else .5
                co=[.93,.93*1.5,min(lc,.93),min(lc,.93)]
            new=[a*b for a,b in zip(z,co)];old=[a*b for a,b in zip(new,v)];sn=sum(new);so=sum(old)
            wn=[new[0]/sn,new[1]/sn];wo=[old[0]/so,old[1]/so];rc=1-wo[0]-wo[1];d=[]
            for i in range(3):
                fc=(nat[k][i]-wo[0]*fU[i]-wo[1]*fM[i])/rc
                d.append(wn[0]*fU[i]+wn[1]*fM[i]+(1-wn[0]-wn[1])*fc-nat[k][i])
            acc[PER(y),q,mode].append([wo[0],wn[0]-wo[0],wn[1]-wo[1]]+d)
    for k,a in acc.items():
        for i in range(6): D[k][i].append((st.fmean(r[i] for r in a),len(a)))
print('期\t参政権\t意識の置き方\t国×年\t貴族と聖職者の人口％〔中央・90%点〕\t旧の重み％\tその動き\tエリートの動き\t保守\t自由\t社会（ポイント・種の平均の平均と種の幅）')
for k in sorted(D):
    p=sorted(P[k[:2]]);a=D[k]
    print(k[0],['なし','制限','男子','男女'][k[1]],['等しい','識字の比'][k[2]],sum(n for _,n in a[0]),f'{100*st.median(p):.1f}・{100*p[int(.9*len(p))]:.1f}',*[f'{100*st.fmean(z for z,_ in a[i]):+.2f}[{100*min(z for z,_ in a[i]):+.2f},{100*max(z for z,_ in a[i]):+.2f}]' for i in range(6)],sep='\t')
