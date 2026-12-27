# (2347) 紙の台本：基線の armsfill_s×equipden_s の戦時の行に、発注の 3 つの形を当てる（跳ね返りは入らない・配り率と値段の門は基線のまま）
# ★ rifleAffordShare を基本段の 1 つの割りとして読む＝(2347) より前の生だけに使う（後は財ごとに違う数）
# 使い方：python -I -X utf8 paper_mh.py <生> <種の始> <種の終>
import sys,json,statistics as st
raw,a,b=sys.argv[1],int(sys.argv[2]),int(sys.argv[3])
N=['rifle','ammo','artillery','horse']; DUR={'rifle','artillery'}
def rd(p):
    with open(p,encoding='utf-8-sig') as f:
        h=f.readline().rstrip('\n').split('\t')
        for l in f: yield dict(zip(h,l.rstrip('\n').split('\t')))
def F(x):
    try: return float(x)
    except: return float('nan')
REF=dict(rifle=1.9834,ammo=1.486,artillery=4.077345,horse=0.894)   # Catalog.RefPrices（木 c7dfde6e4 で出した）
print('refs',REF)
rows=[];peace=0
from collections import Counter,defaultdict
for s in range(a,b+1):
    W={(r['quarter'],r['nation']):F(r['warMultRatio']) for r in rd(f'{raw}/equipden_s{s}.tsv')}
    for r in rd(f'{raw}/armsfill_s{s}.tsv'):
        w=W.get((r['quarter'],r['nation']))
        if w is None: peace+=1; continue
        r['W']=w; r['seed']=s; rows.append(r)
print('戦時の行',len(rows),'平時の行',peace)
out=defaultdict(list); reg=Counter(); per=defaultdict(lambda:defaultdict(list))
tot=defaultdict(float)
for r in rows:
    w=r['W']; rt={n:F(r[n+'WeightRate']) for n in N}
    sp=F(r['rifleArmoryTargetQty'])*0.02/rt['rifle'] if rt['rifle']>0 else F(r['ammoWantQty'])/rt['ammo']/w
    if not sp>0: continue
    P={n:F(r[n+'CapitalPriceOverRefLevelRatio'])*REF[n] for n in N}   # 物価の水準を 1 と置いた値段
    af=F(r['rifleAffordShare']); C=F(r['budgetCeilingQty'])
    if af<1: # 水準は見積もりから逆算しない：割合だけで読む。旧の見積もり×af＝予算
        old=sum(sp*w*rt[n]*P[n] for n in N); B=old*af
    else: B=float('inf')
    D=sum(sp*w*rt[n]*P[n] for n in DUR); K=sum(sp*rt[n]*P[n] for n in N if n not in DUR)
    PC=D/w+K; EX=D-D/w
    fA=min(1,B/(D+K)) if D+K>0 else 0
    f1=min(1,B/PC); f2=min(1,max(0,B-PC)/EX) if EX>0 else 0
    reg['旧の払いが平時の必要に届かない' if B<=PC else '間' if B<D+K else '新しい見積もりを賄える']+=1
    q={}
    for n in N:
        gate=F(r[n+'PriceGateShare']); ra=F(r[n+'RationShare'])
        need=sp*rt[n]
        o0=w*need*af
        oA=(w if n in DUR else 1)*need*fA
        oB=need*f1+((w-1)*need*f2 if n in DUR else 0)
        for k,o in (('旧',o0),('A',oA),('B',oB)):
            g=o*gate*ra; q[k,n]=g
            tot[k,n]+=g*P[n]; tot[k,n,'over']+=max(0,g-need)*P[n]
            if n not in DUR: out[k,n,'fill'].append(min(1,g/need) if need>0 else 0)
            tot[k,n,'q']+=g; tot[k,n,'qo']+=max(0,g-need)
    # 静的な充足：消耗品の寄与＋武器庫（基線の持ち分）÷必要の和
    nd=sum(sp*rt[n] for n in N)
    for k in ('旧','A','B'):
        held=sum(sp*rt[n]*F(r[n+'FillContribShare']) for n in DUR)
        out[k,'fill'].append((held+sum(min(q[k,n],sp*rt[n]) for n in N if n not in DUR))/nd)
        # 銃の流れが続いた時の定常の持ち分（減り＝min(0.9, 0.02×(1+scale×(w−1))) は同じなので比だけ）
        if q['旧','rifle']>0: out[k,'rif'].append(q[k,'rifle']/q['旧','rifle'])
    per[r['nation']]['n'].append(1); per[r['nation']]['d'].append(out['B','fill'][-1]-out['旧','fill'][-1])
    per[r['nation']]['r'].append(q['B','rifle']/q['旧','rifle'] if q['旧','rifle']>0 else 1)
print('予算の区分',dict(reg))
w=sorted(r['W'] for r in rows); print('戦時の倍率 中央・90%',w[len(w)//2],w[len(w)*9//10])
for k in ('旧','A','B'):
    print(k,'充足（静的）平均 %.4f'%st.mean(out[k,'fill']),'銃の納入÷旧 平均 %.3f 中央 %.3f 総量比 %.3f'%(st.mean(out[k,'rif']),st.median(out[k,'rif']),tot[k,'rifle','q']/tot['旧','rifle','q']),
      ' '.join('%s 充足の平均 %.4f・効かない量の割合 %.4f・量÷旧 %.3f'%(n,st.mean(out[k,n,'fill']),tot[k,n,'qo']/tot[k,n,'q'],tot[k,n,'q']/tot['旧',n,'q']) for n in ('ammo','horse')))

# 上の表は配り率を固定した下の端。下は〈国だけが買い手・その月に売れる量は基線のまま〉の端：配り率<0.999 の財の納入＝min(新しい発注×門, 基線の納入)。武器庫は定常の割合（買えた量の比だけ動く・満杯で止まる）
S=defaultdict(list); rat=defaultdict(list); lack=Counter()
for r in rows:
    w=r['W']; rt={n:F(r[n+'WeightRate']) for n in N}
    if not rt['rifle']>0: continue
    sp=F(r['rifleArmoryTargetQty'])*0.02/rt['rifle']
    if not sp>0: continue
    P={n:F(r[n+'CapitalPriceOverRefLevelRatio'])*REF[n] for n in N}; af=F(r['rifleAffordShare'])
    D=sum(sp*w*rt[n]*P[n] for n in DUR); K=sum(sp*rt[n]*P[n] for n in N if n not in DUR); PC=D/w+K; EX=D-D/w
    B=(D+K*w)*af if af<1 else float('inf')
    f1=min(1,B/PC); f2=min(1,max(0,B-PC)/EX) if EX>0 else 0; fA=min(1,B/(D+K)); nd=sum(sp*rt[n] for n in N)
    for n in N: rat[n].append(F(r[n+'RationShare'])); rat[n+'門'].append(F(r[n+'PriceGateShare']))
    for k in ('旧','A','B'):
        c=0;h=0
        for n in N:
            need=sp*rt[n]; g=F(r[n+'PriceGateShare']); ra=F(r[n+'RationShare'])
            o0=w*need*af*g
            o={'旧':o0,'A':(w if n in DUR else 1)*need*fA*g,'B':(need*f1+((w-1)*need*f2 if n in DUR else 0))*g}[k]
            got=o*ra if ra>=0.999 else min(o,o0*ra)
            if n in DUR:
                sh=F(r[n+'FillContribShare']); h+=need*(min(1,sh*got/(o0*ra)) if o0*ra>0 else sh)
            else:
                c+=min(got,need); S[k,n].append(min(1,got/need))
        S[k].append((c+h)/nd)
print('〈国だけが買い手〉の端：',' '.join('%s 充足 %.4f〔弾薬 %.4f・馬 %.4f〕'%(k,st.mean(S[k]),st.mean(S[k,'ammo']),st.mean(S[k,'horse'])) for k in ('旧','A','B')))
print('配り率と値段の門（平均・1 未満の行の割合）',' '.join('%s %.3f・%.2f'%(n,st.mean(v),sum(x<0.999 for x in v)/len(v)) for n,v in rat.items()))
print('B の多い国：行・充足の差・銃の比')
for n,v in sorted(per.items(),key=lambda x:-len(x[1]['n']))[:14]: print(n,len(v['n']),'%.4f %.3f'%(st.mean(v['d']),st.mean(v['r'])))
