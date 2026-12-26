# (2302) 事前登録 [15]c の紙の台本の写し。D:/PoB_work/c359el_paper（q1.py）と、その下の M（q2.py・設計の台本 opt.py と ext*.pkl が要る）で走らせた
# (2302) 紙のやり直し（追記 2）：エンジンの式そのもの（行政＝0.48×行政の値段・専売＝届きで割り戻して充足 0 の届き 0.4・船＝在る船腹÷(1＋負担)×参照の値段×自己費用の物価）を、1818〜50 年の全ての年×21 標的へ当て、一度でも正なら取ると数える。門（陸の余り・遠征の船）は入れない
import opt as o,pickle,statistics as st,collections as C
T,P,_,A=pickle.load(open('../q1.pkl','rb'))
pk=[c['popK'] for g in o.w['abstractTargets'] for c in g['colonies']]
for n in o.w['nations']:
    for c in n.get('initialColonies',[]) or []: pk.append(c['popK'])
U=sum(pk)/len(pk);REF=1.625   # 帆船の参照の値段＝0.06＋0.25＋0.016＋0.866×1.5
def dist(n,g):
    k=sum(c['popK'] for c in g['colonies']);return sum(c['popK']/k*o.gc(o.cap[n],(o.pl[c['name']]['lat'],o.pl[c['name']]['lon']))/1e4 for c in g['colonies'])
def adp(s,y,n):
    v=[(abs(yy-y),o.G[(s,yy,n,'行政')][:2]) for yy in range(1783,1871) if (s,yy,n,'行政') in o.G and o.G[(s,yy,n,'行政')][0]>0]
    return min(v)[1] if v else None
def terms(n,s,y):
    p=o.par(n,[(s,y)]);a=adp(s,y,n);t=T.get((s,y,n));q=P.get((s,y,n));f=A.get((s,y,n))
    if not p or not a or not t or not q or f is None: return None
    leak=1-.6*(1-f);cpl=st.mean(x[2] for x in q);fx=a[1] if a[1]>0 else 1
    return dict(p,adm=.48*a[0]/fx),p['mono']/leak*.4,.12/U*t[1]*t[2]*.02*12/30*REF*cpl,p['mono']
if __name__=='__main__':
    print('植民地 1 単位',U)
    for n in('清','日本','イギリス','フランス','スペイン','ポルトガル','ネーデルラント','ロシア','アメリカ','マラータ同盟','ソコト','シク王国','アワド'):
        if n not in o.cap: print(n,'座標なし');continue
        for lab in('新しい形','船なし','専売の漏れなし'):
            E=[];L=[];W=C.Counter();M=[]
            for s in range(1,11):
                e=set()
                for y in range(1818,1851):
                    z=terms(n,s,y)
                    if not z: continue
                    p,mono,ship,m0=z;M.append((p['t'],mono,p['adm'],ship))
                    for g in o.w['abstractTargets']:
                        gt,_,co=o.ev(n,g,p)
                        if gt+(m0 if lab=='専売の漏れなし' else mono)-co-(0 if lab=='船なし' else ship*dist(n,g))>0: e.add(g['name'])
                E.append(len(e));L.append(sum(len(g['colonies']) for g in o.w['abstractTargets'] if g['name'] in e));W.update(e)
            if not M: print(n,'材料なし');break
            print(n,lab,'標的',E,'州',L,'平均 %.1f'%st.mean(L),'中央（千人・年）税の満額 %.2f 専売 %.2f 行政 %.2f 船（1 万 km）%.3f'%tuple(st.median(m[i] for m in M) for i in range(4)),W.most_common(6) if lab=='新しい形' else '')
    import csv
    R=C.Counter();al=C.Counter();reg=C.defaultdict(set);neg=C.Counter()
    TG={t['name']:t for t in o.w['abstractTargets']}
    for s in range(1,11):
        for r in csv.DictReader(open(f'D:/PoB_work/keep_2301/base_ins/invade_s{s}.tsv',encoding='utf-8-sig'),delimiter='\t'):
            y=int(r['year']);n=r['invader']
            if r['targetIsNation']!='0' or y>1850: continue
            al[n]+=1;z=terms(n,s,y) if n in o.cap else None
            if not z: neg['材料なし']+=1;continue
            p,mono,ship,_=z;g=TG[r['target']];gt,_,co=o.ev(n,g,p)
            if gt+mono-co-ship*dist(n,g)>0: R[n]+=1;reg[(n,s)].update(c['name'] for c in g['colonies'])
    print('基線の件',sum(al.values()),dict(al),'材料なし',neg['材料なし'],'式で正',sum(R.values()),dict(R),'清の種ごとの州',[len(reg[('清',s)]) for s in range(1,11)])
