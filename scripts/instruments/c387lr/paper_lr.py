# (2425) c387lr 紙の台本：1 つの買い手の行で、海で通らなかった量の数え（着手前の規則 old と新しい規則 new）を手で歩く。エンジンは呼ばない。
# 売り手＝(名, 海の着値 or None, 陸の着値 or None, 在庫, 海が開いているか, 売り値)。海の着値≦陸の着値。値段と払いは簡単のため払い＝単価/倍。
import math
INF=math.inf
def row(rule,want0,lp,sellers,buyer_cap,budget=INF):
    left={s[0]:s[3] for s in sellers}; stock=0.0; cap=buyer_cap; cut={}; seen={}; pot=dict.fromkeys(left,0.0); pot['買い手']=0.0
    S=B=SP=BP=0.0; aS=aB=pS=pB=0.0; bought=dict.fromkeys(left,0.0)
    while True:
        cand=[]
        for n,sea,land,_,op,p in sellers:
            if left[n]<=1e-12: continue
            if sea is not None and op and cap>1e-12: cand.append((sea,n,'海',p,sea/p))
            elif sea is not None:
                cut.setdefault(n,(sea,p))
                if land is not None: cand.append((land,n,'替',p,land/p))
            elif land is not None: cand.append((land,n,'陸',p,land/p))
        cand.sort(); best=cand[0] if cand else None; lim=min(best[0] if best else INF,lp)
        # 走査は最良の着値より売り値の高い売り手へ進まない＝控えるのは lim より安い海の荷だけ（この台本では同じ事）
        w0=want0-stock; wS=max(0,w0+(aS if rule=='new' else 0)); wB=max(0,w0+(aB if rule=='new' else 0))
        for n,(sea,p) in sorted(cut.items(),key=lambda x:x[1][0]):
            if not sea<lim: continue
            if wS-S>0 and not seen.get(n,0)&1:
                seen[n]=seen.get(n,0)|1; q=min(left[n],(budget+(pS if rule=='new' else 0)-SP)/p,wS-S)
                if q>0: pot[n]+=q; S+=q; SP+=q*p
            if cap<=1e-12 and wB-B>0 and not seen.get(n,0)&2:
                seen[n]=seen.get(n,0)|2; q=min(left[n],(budget+(pB if rule=='new' else 0)-BP)/p,wB-B)
                if q>0: pot['買い手']+=q; B+=q; BP+=q*p
        if not best or not lp>best[0]: break
        unit=min(lp,cand[1][0] if len(cand)>1 else lp); pay=unit/best[4]; q=min(want0-stock,left[best[1]],budget/pay,cap if best[2]=='海' else INF)
        if q<=1e-12: break
        stock+=q; left[best[1]]-=q; budget-=q*pay; bought[best[1]]+=q
        if best[2]=='海': cap-=q; pot[best[1]]+=q; pot['買い手']+=q
        if best[2]=='替':
            aS+=q; pS+=q*pay
            if cap<=1e-12: aB+=q; pB+=q*pay
    return pot,bought
def show(name,*a,**k):
    for r in('old','new'):
        pot,b=row(r,*a,**k); print(name,'着手前' if r=='old' else '新    ','海の潜在量',{n:round(v,6) for n,v in pot.items()},'成約',{n:round(v,6) for n,v in b.items()})
s1=('甲',1.2,1.5,50,False,1.0); s2=('乙',1.65,2.0,50,False,1.3)
show('L1 両端の海 0・陸へ替えた荷',100,3.0,[s1,s2],0)
show('L2 売り手の海だけ 0',100,3.0,[s1,s2],INF)
show('L3 陸でつながらない',100,3.0,[('甲',1.2,None,50,False,1.0),('乙',1.65,None,50,False,1.3)],0)
show('L4 初めから陸の売り手が安い',80,3.0,[('陸',None,1.1,50,False,1.0),('乙',1.65,None,100,False,1.3)],0)
show('L5 予算 100（甲の売り値 1.0 で 100 単位）',1000,2.8,[('甲',1.2,1.5,50,False,1.0),('乙',1.65,2.0,1000,False,1.3)],0,budget=100.0)
show('L6 途中で買い手の海が尽きる',10,3.0,[('甲',1.2,1.5,100,True,1.0)],4)
show('L7 買い手の海が開いている間の陸の荷',100,3.0,[('甲',1.1,1.4,30,False,1.0),('乙',1.5,2.0,100,True,1.3)],20)
