# (1451) 問い 1：機関車の行の発見を tech・need・transmit の項に分ける。python q1_terms.py <名=フォルダ>... [--seeds a-b]
# 読む表：disc_s（T＝未発見の国の四半期ごとの項・E＝発見の四半期の項）・engineer_s（T＝8 四半期ごと・発見済みも）・clock_s（T）
import sys, csv, os, statistics as st
csv.field_size_limit(10**9)
args=[a for a in sys.argv[1:] if not a.startswith('--')]
s0,s1=1,10
for a in sys.argv[1:]:
    if a.startswith('--seeds='): s0,s1=map(int,a.split('=')[1].split('-'))
MAJ=['イギリス','フランス','プロイセン','アメリカ','ロシア','清','日本','オーストリア','オスマン']
def f(x):
    try: return float(x)
    except: return float('nan')
def med(v):
    v=[x for x in v if x==x]
    return st.median(v) if v else float('nan')
def route(t,n,x):
    if t+n>=100: return 'own'
    if n+x>=100: return 'contact'
    if t+x>=100: return 'tech+contact'
    return 'three'
for a in args:
    name,d=a.split('=',1)
    E={}          # (seed,nation)->(year,t,n,x,rep,cost)
    snap={}       # year->list of (t,n,x,rep,cost,nation) 未発見（第 1 四半期の行）
    nat=set()
    for s in range(s0,s1+1):
        p=os.path.join(d,'disc_s%d.tsv'%s)
        seen=set()
        with open(p,encoding='utf-8') as fh:
            r=csv.reader(fh,delimiter='\t'); next(r)
            for row in r:
                if row[4]!='機関車': continue
                y=int(row[2]); n=row[3]; nat.add((s,n))
                v=(f(row[5]),f(row[6]),f(row[7]),f(row[8]),f(row[9]))
                if row[0]=='E': E[(s,n)]=(y,)+v
                elif y%10==0 and (s,n,y) not in seen:
                    seen.add((s,n,y)); snap.setdefault(y,[]).append(v+(n,))
    print('=====',name,d,'種',s0,'-',s1)
    print('機関車の T か E の行がある国×種',len(nat),'・発見',len(E))
    for Y in (1820,1830,1840,1850,1870,1913):
        ev=[e for e in E.values() if e[0]<=Y]
        rc={}
        for e in ev: rc[route(e[1],e[2],e[3])]=rc.get(route(e[1],e[2],e[3]),0)+1
        print(' %d 年までに発見 %d  道 %s'%(Y,len(ev),sorted(rc.items())))
    print(' 発見の四半期の項（中央）tech %.1f need %.1f transmit %.1f replaced %.2f cost %.3f'%tuple(med([e[i] for e in E.values()]) for i in range(1,6)))
    print(' 未発見の国の項（各 10 年の最初の行・中央｜need+tech>=100 の国×種｜transmit>0 の国×種｜transmit>=35）')
    for y in sorted(snap):
        if y<1790 or y>1910: continue
        v=[q for q in snap[y] if q[4]>0]; print('   （cost>0 の国×種 %d／全 %d）'%(len(v),len(snap[y])),end='')
        if not v: print(); continue
        print(' %d n=%3d tech %5.1f need %5.1f transmit %5.1f replaced %.2f cost %.3f | tech の p90 %.1f | x>0 %d | x>=35 %d'%(y,len(v),med([q[0] for q in v]),med([q[1] for q in v]),med([q[2] for q in v]),med([q[3] for q in v]),med([q[4] for q in v]),sorted(q[0] for q in v)[int(len(v)*0.9)] if v else 0,sum(1 for q in v if q[2]>0),sum(1 for q in v if q[2]>=35)))
    print(' 主要国：発見の年と道（種の順）')
    for n in MAJ:
        out=[]
        for s in range(s0,s1+1):
            e=E.get((s,n))
            out.append('%d%s'%(e[0],{'own':'o','contact':'c','tech+contact':'m','three':'3'}[route(e[1],e[2],e[3])]) if e else '----')
        print('  ',n,' '.join(out))
    # engineer_s：発見済みも含む（選抜なし）＝ a と need と replaced と cost
    es={}
    for s in range(s0,s1+1):
        p=os.path.join(d,'engineer_s%d.tsv'%s)
        if not os.path.exists(p): continue
        with open(p,encoding='utf-8') as fh:
            r=csv.reader(fh,delimiter='\t'); next(r)
            for row in r:
                if row[0]!='T' or row[4]!='機関車': continue
                y=int(row[2])
                if y not in (1801,1811,1821,1831,1841,1851,1871,1911) and y not in (1800,1810,1820,1830,1840,1850,1870,1910): continue
                es.setdefault(y-(y%10),[]).append((f(row[6]),f(row[9]),f(row[10]),f(row[11]),row[3]))
    print(' engineer_s T（全ての国・発見済みも）：a＝親の産業の技師/月（中央・p90・和）・own=a/(a+12.5677) の中央｜need 中央｜replaced 中央｜cost 中央')
    for y in sorted(es):
        v=es[y]; vv=[q for q in v if q[3]>0]; aa=sorted(q[0] for q in v if q[0]==q[0])
        print('  %d n=%3d a 中央 %.3f p90 %.2f 和/種 %.1f | a>=16.8（own>=0.572）の国×種 %d | need %.1f | replaced %.2f | cost %.3f'%(y,len(v),med(aa),aa[int(len(aa)*0.9)],sum(aa)/(s1-s0+1),sum(1 for x in aa if x>=16.8),med([q[1] for q in vv]),med([q[2] for q in vv]),med([q[3] for q in vv])))
        print('      主要国の a の中央: '+' '.join('%s %.2f'%(n,med([q[0] for q in v if q[4]==n])) for n in MAJ))
        print('      主要国の need の中央: '+' '.join('%s %.1f'%(n,med([q[1] for q in v if q[4]==n])) for n in MAJ))
        print('      主要国の replaced/cost の中央: '+' '.join('%s %.2f/%.3f'%(n,med([q[2] for q in v if q[4]==n]),med([q[3] for q in v if q[4]==n])) for n in MAJ))
    # clock_s：世界の技師の総数と ClockStage
    ck={}
    for s in range(s0,s1+1):
        p=os.path.join(d,'clock_s%d.tsv'%s)
        if not os.path.exists(p): continue
        with open(p,encoding='utf-8') as fh:
            r=csv.reader(fh,delimiter='\t'); next(r)
            for row in r:
                if row[0]!='T' or row[3]!='機関車': continue
                y=int(row[2])
                if y%10 in (0,1) : ck.setdefault(y-(y%10),[]).append(f(row[5]))
    print(' clock_s T：世界の技師/月（中央）と ClockStage（d=4・W0 7854.08・幅 0.1）')
    for y in sorted(ck):
        if y>1910: continue
        w=med(ck[y]); stg=min(1,max(0,(w/(7854.08*4)-1)/0.1+0.5))
        print('  %d W %.0f stage %.3f'%(y,w,stg))
