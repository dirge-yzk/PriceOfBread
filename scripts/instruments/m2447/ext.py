# (2447) m2441 と m2444 の写し：採った後の既定の基線は、種 1〜10 が keep_2447/base_ins、種 11〜20 が keep_2444/a11 のまま（(2447) は S11 を回していない＝2 つの組は別の木の世界）。
# (2328) 基M＝keep_2447/base_ins・基S11＝keep_2444/a11（今の基線）。腕の 2 つの引数は必須で、基線と同じ道（samefile）・存在しない道なら終了 2。
import statistics as st,math,collections
W='D:/PoB_work/'
def _need(a,base):   # (2334) 腕の 2 つの引数（M の生・S11 の生）は必須。無い・存在しない・基線と同じ道・2 つが同じ道なら終了 2。同じ道かは os.path.samefile（絶対の道・大文字小文字・区切りの違いも同じと見る）。絶対の道（/ 区切り）で返す
    import sys,os
    W='D:/PoB_work/'
    def use(m):
        print(m+'\n使い方：<腕の M の生> <腕の S11 の生>（基線 '+' ・ '.join(base)+' と違う道を 2 つとも）',file=sys.stderr); sys.exit(2)
    if len(a)<2: use('腕の引数が 2 つ無い')
    n=[]
    for x in a[:2]:
        p=x.replace('\\','/')
        if not (len(p)>1 and p[1]==':') and not p.startswith('/'): p=W+p
        if not os.path.isdir(p): use('腕の道が無い：'+x)
        n.append(os.path.abspath(p).replace('\\','/'))
    def same(u,v):
        try: return os.path.samefile(u,v)
        except OSError: return os.path.normcase(os.path.abspath(u))==os.path.normcase(os.path.abspath(v))
    if same(n[0],n[1]): use('腕の M と S11 が同じ道')
    for x,b in zip(n,base):
        if same(x,W+b): use('基線と同じ道：'+x)
    return n
M,S11=_need(__import__('sys').argv[1:],('keep_2447/base_ins','keep_2444/a11'))
WORK=(__import__('sys').argv[3] if len(__import__('sys').argv)>3 else W+'m2371_work').rstrip('/')+'/'   # (2328) low10.py の出力先（引数 3・既定 D:/PoB_work/m2371_work）
A=[('基M',W+'keep_2447/base_ins',range(1,11)),('腕M',M,range(1,11)),('基S11',W+'keep_2444/a11',range(11,21)),('腕S11',S11,range(11,21))]   # 引数 1＝M の生・2＝S11 の生
def _low(nm,d):   # (2334) low10 の出力が読めない・腕の道が low10 を回した時と違う＝〈読めない〉で終了 3（空の表を 0 と読まない）
    import sys,os
    def die(m): print('読めない：'+m+'（先に low10.py を同じ腕で回す）',file=sys.stderr); sys.exit(3)
    lab=nm.replace('基','基準')
    try:
        arms=dict(l.rstrip('\n').split('\t') for l in open(WORK+'low10_arms.tsv',encoding='utf-8') if l.strip())
        pth=arms[lab]
    except Exception as e: die(f'{WORK}low10_arms.tsv：{type(e).__name__}')
    try: same=os.path.samefile(pth,d)
    except OSError: same=False
    if not same: die(f'腕 {lab} の道が low10 の時（{pth}）と違う（{d}）')
    try: return collections.Counter(l.split('\t')[0] for l in open(WORK+f'low10_{lab}.txt',encoding='utf-8'))
    except Exception as e: die(f'{WORK}low10_{lab}.txt：{type(e).__name__}')
LOW={nm:_low(nm,d) for nm,d,S in A}   # 数を出す前に 4 つとも確かめる
R={}
for nm,d,S in A:
    ext=[];wars=[];who=collections.Counter()
    for s in S:
        seen={};lastq=0
        with open(f'{d}/nation_s{s}.tsv',encoding='utf-8-sig') as f:
            h=f.readline().rstrip('\n').split('\t');iq,iu,inn,iy=[h.index(c) for c in('quarter','nationUid','nation','year')]
            for l in f:
                c=l.split('\t',max(iq,iu,inn,iy)+1);q=int(c[iq]);seen[c[iu]]=(q,c[inn],int(c[iy]));lastq=max(lastq,q)
        g=[v for v in seen.values() if v[0]<lastq]; ext.append(len(g)); who.update(v[1] for v in g)
        with open(f'{d}/wars_s{s}.tsv',encoding='utf-8-sig') as f: wars.append(sum(1 for _ in f)-1)
    low=LOW[nm]
    R[nm]=(ext,wars,[low.get(str(s),0) for s in S]); print(nm,'消えた国',ext,st.mean(ext),'戦争の行',st.mean(wars),'労働者1/10',R[nm][2],who.most_common(14))
for i,k in enumerate(('消えた国','戦争','労働者1/10')):
    b=R['基M'][i];a=R['腕M'][i];se=math.sqrt((st.variance(a)+st.variance(b))/10)
    print(k,f'{st.mean(b):.2f}→{st.mean(a):.2f} 差 {st.mean(a)-st.mean(b):+.2f} ± {2.10*se:.2f}（両側 5%・10 対 10）')
