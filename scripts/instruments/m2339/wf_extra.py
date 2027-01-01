# (2339) 給付の線の合流の足し（腕の前に決めた読み・予言の 1 の足しと 3・4）：python -I -X utf8 wf_extra.py <基M> <基S11> <腕M> <腕S11>
#  ① 引き算をしない不足の合計（f2_s の unmetFoodQty）÷必要（1.1×人口）と、W1（unmetFoodQty−unmetAboveMinQty）÷必要：9 か国・1850〜1929 年・同じ種の比の 20 対の中央
#  ② 国×月で、払った額（国庫の台帳−薬代）と 請求×支払い率 が 0.1% を超えて合わない月の数と、その月を除いた比（腕だけ）
#     (2450) 列 claimMedicineSubsidyPerMonth の生（(2445) から）は薬代が払った額ちょうどでない（約 3% のずれ）＝② の突き合わせは出さず〈この生では読めない〉と 1 行出す。月の飛びと ①③ は今のまま
#  ③ 現金の給付（請求×支払い率・社会保障と年金）÷名目 GDP %（国の平均・桁を落とさない・種の和の比）
import collections as C, csv, math, sys
from concurrent.futures import ProcessPoolExecutor
N9=['イギリス','フランス','プロイセン','オーストリア','ロシア','日本','アメリカ','清','オスマン']
PER=((1816,1849),(1850,1899),(1900,1929),(1930,1949)); per=lambda y:next((a for a,b in PER if a<=y<=b),None)
def f(x):
    try: v=float(x); return v if v==v else 0.0
    except ValueError: return 0.0
def rd(d,t,s):
    with open(f'{d}/{t}_s{s}.tsv',encoding='utf-8') as h:
        r=csv.reader(h,delimiter='\t'); I={k:i for i,k in enumerate(next(r))}
        for x in r: yield I,x
def one(a):
    d,s=a; tot=w1=need=0.0; O=C.Counter(); R=C.defaultdict(list); G={}
    for I,x in rd(d,'f2',s):
        if x[I['nation']] in N9 and 1850<=int(x[I['year']])<=1929:
            u=f(x[I['unmetFoodQty']]); tot+=u; w1+=u-f(x[I['unmetAboveMinQty']]); need+=1.1*f(x[I['allPopK']])
    for I,x in rd(d,'nation',s): G[x[I['nation']],int(x[I['quarter']])]=f(x[I['nominalGdpPerYear']])/12
    m0=None
    for I,x in rd(d,'fiscal',s):
        if 'claimMedicineSubsidyPerMonth' in I: O['薬代が近い値']=1
        I.setdefault('claimLastMonthWelfareSubsidyPerMonth',I.get('claimMedicineSubsidyPerMonth'))   # (2445) 新しい名も受ける（新しい生では先月の量×今の値段＝薬代の近い値）
        if m0 is None: m0=int(x[I['monthIndex']])
        if x[I['nation']] in N9: R[x[I['nation']]].append((int(x[I['monthIndex']]),int(x[I['year']]),*[f(x[I[c]]) for c in ('claimWelfarePerMonth','claimPensionPerMonth','payRateShare','ledgerWelfarePerMonth','ledgerPensionPerMonth','claimLastMonthWelfareSubsidyPerMonth')]))
    for n,v in R.items():
        for x,y in zip(v,v[1:]):
            c=(x[2]+x[3])*min(1,x[4]); led=-x[5]-x[6]-y[7]*x[4]; p=per(x[1])
            if y[0]!=x[0]+1: O['飛び']+=1; continue
            g=G.get((n,(x[0]-m0)//3),0)
            if p and g>0: O['gdp',n,p]+=1; O['cash',n,p]+=100*c/g
            if c<=0 and abs(led)<=1e-9*max(1,abs(x[5])+abs(x[6])): continue
            O['月',n]+=1; O['全 請',n]+=c; O['全 台',n]+=led
            if abs(led-c)>1e-3*max(c,1e-12): O['外れ',n]+=1
            else: O['合 請',n]+=c; O['合 台',n]+=led
    return s,tot/need,w1/need,O
if __name__=='__main__':
    bm,bs,am,as_=sys.argv[1:5]; J=[(bm,s) for s in range(1,11)]+[(bs,s) for s in range(11,21)]+[(am,s) for s in range(1,11)]+[(as_,s) for s in range(11,21)]
    with ProcessPoolExecutor(5) as ex: Z=list(ex.map(one,J))
    B,A=Z[:20],Z[20:]; med=lambda l:(sorted(l)[(len(l)-1)//2]+sorted(l)[len(l)//2])/2
    for i,nm in ((1,'① 不足の合計÷必要'),(2,'① W1 の不足÷必要')):
        q=[a[i]/b[i] for a,b in zip(A,B)]; print(nm,'20 対の中央 %.3f 倍（種 1〜10 %.3f・11〜20 %.3f・減った種 %d/20）'%(med(q),med(q[:10]),med(q[10:]),sum(x<1 for x in q)),'％の中央 %.4f→%.4f'%(100*med([b[i] for b in B]),100*med([a[i] for a in A])),'種ごと',' '.join('%.2f'%x for x in q))
    T=C.Counter()
    for z in A: T.update(z[3])
    if T['薬代が近い値']: print('② この生では読めない（薬代の列 claimMedicineSubsidyPerMonth は先月の量×今の値段＝払った薬代ちょうどでない）')
    else: print('② 払いが請求×支払い率と 0.1% を超えて合わない国×月（この線・20 種の和）')
    for n in ([] if T['薬代が近い値'] else N9): print('  ',n,f"外れ {T['外れ',n]}/{T['月',n]}",'全部の比 %.4f'%(T['全 台',n]/T['全 請',n]) if T['全 請',n] else '請求 0','除いた比 %.6f'%(T['合 台',n]/T['合 請',n]) if T['合 請',n] else '')
    print('   月の飛び',T['飛び'])
    print('③ 現金の給付÷名目 GDP %（基線→この線）')
    for p,e in PER:
        for g,k in (('1〜10',slice(0,10)),('11〜20',slice(10,20))):
            r=[]
            for X in (B,A):
                q=C.Counter()
                for z in X[k]: q.update(z[3])
                r.append({n:q['cash',n,p]/max(1,q['gdp',n,p]) for n in N9})
            print(f'  {p}〜{e} 種{g} 平均 {sum(r[0].values())/9:.4f}→{sum(r[1].values())/9:.4f}　'+' '.join(f'{n} {r[0][n]:.3f}→{r[1][n]:.4f}' for n in N9))
