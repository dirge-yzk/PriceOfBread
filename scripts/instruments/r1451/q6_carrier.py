# (1451) 問い 1・3：発見の四半期の transmit を運び手の財で割り、〈機関車の輸入の分を分子から抜いたら発見できたか〉を紙で数える（近似＝分母は据え置き・同じ四半期の disccontact_s）。
# python q6_carrier.py <名=フォルダ> [年=1850]
import sys, csv, os
csv.field_size_limit(10**9)
name,d=sys.argv[1].split('=',1); Y=int(sys.argv[2]) if len(sys.argv)>2 else 1850
H=0.05
def f(x):
    try: return float(x)
    except: return 0.0
tot=0; need_x=0; lost=0; nocontact=0; sh=[]; byn={}
for s in range(1,11):
    E=[]
    with open(os.path.join(d,'disc_s%d.tsv'%s),encoding='utf-8') as fh:
        r=csv.reader(fh,delimiter='\t'); next(r)
        for row in r:
            if row[0]=='E' and row[4]=='機関車' and int(row[2])<=Y: E.append((int(row[1]),row[3],f(row[5]),f(row[6]),f(row[7])))
    C={}
    p=os.path.join(d,'disccontact_s%d.tsv'%s)
    if os.path.exists(p):
        with open(p,encoding='utf-8') as fh:
            r=csv.reader(fh,delimiter='\t'); next(r)
            for row in r:
                if row[3]!='機関車': continue
                k=(int(row[0]),row[2]); e=C.setdefault(k,[0,0]); e[0 if row[5]=='機関車' else 1]+=f(row[6])
    for q,n,t,nd,x in E:
        tot+=1
        if t+nd>=100: continue
        need_x+=1
        c=C.get((q,n)) or C.get((q-1,n))
        if not c or c[0]+c[1]<=0: nocontact+=1; continue
        share=c[0]/(c[0]+c[1]); sh.append(share)
        cc=x*H/(70-x) if x<70 else 1e9      # x=70c/(c+H) の逆
        c2=cc*(1-share); x2=70*c2/(c2+H)
        if t+nd+x2<100: lost+=1; byn[n]=byn.get(n,0)+1
print('=====',name,'%d 年までの発見 %d・うち transmit が要った（tech+need<100）%d・その四半期の接触の行が無い %d'%(Y,tot,need_x,nocontact))
if sh:
    sh.sort(); print(' 機関車の輸入が接触の額に占める割合：中央 %.3f・p10 %.3f・1.0 の件 %d／%d'%(sh[len(sh)//2],sh[len(sh)//10],sum(1 for v in sh if v>=0.999),len(sh)))
print(' 機関車の輸入の分を抜くと 100 に届かない発見 %d／%d（近似）'%(lost,need_x))
print(' 国ごと（多い順・上位 12）',sorted(byn.items(),key=lambda kv:-kv[1])[:12])
