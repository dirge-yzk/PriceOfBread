# (2447) m2441 と m2444 の写し：採った後の既定の基線は、種 1〜10 が keep_2447/base_ins、種 11〜20 が keep_2444/a11 のまま（(2447) は S11 を回していない＝2 つの組は別の木の世界）。
# (2328) 基M＝keep_2447/base_ins・基S11＝keep_2444/a11（今の基線）。腕の 2 つの引数は必須で、基線と同じ道（samefile）・存在しない道なら終了 2。
# 本土の州で、人口が千人以上のまま工場労働者がピークの 1/10 未満になった州：最初の四半期・前の 8 四半期の持ち主・人口・その後 40 四半期の戻り
import sys,os,collections
from concurrent.futures import ProcessPoolExecutor
def fl(x):
    try: v=float(x)
    except: return 0.
    return v if v==v else 0.
def one(a):
    d,s=a; T=collections.defaultdict(list)
    with open(f'{d}/merch_s{s}.tsv',encoding='utf-8') as f:
        h=f.readline().rstrip('\n').split('\t'); ix=[h.index(c) for c in ('quarter','year','nation','region','tier','popK','workerK')]
        for l in f:
            v=l.split('\t'); v=[v[i] for i in ix]
            if int(v[0])>=0 and int(v[1])<=1950: T[v[3]].append((int(v[0]),int(v[1]),v[2],v[4],fl(v[5]),fl(v[6])))
    o=[]
    for r,L in T.items():
        pk=0; hit=None
        for i,(q,y,n,t,p,w) in enumerate(L):
            pk=max(pk,w)
            if t!='Colonial' and pk>=1 and p>=1 and w<.1*pk and hit is None: hit=(i,pk)
        if hit:
            i,pk=hit; q,y,n,t,p,w=L[i]; low=sum(1 for x in L[i:] if x[5]<.1*pk); pp=max(x[4] for x in L[:i+1])
            prev=[f'{x[5]:.1f}' for x in L[max(0,i-3):i+1]]; o.append((s,r,y,n,L[max(0,i-1)][2],f'人口{p:.0f}/峰{pp:.0f}',f'労働者 峰{pk:.1f}→'+'→'.join(prev),f'低い四半期 {low}/{len(L)-i}',f'末 {L[-1][5]:.1f}'))
    return o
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
if __name__=='__main__':
    M,S11=_need(sys.argv[1:],('keep_2447/base_ins','keep_2444/a11')); OUT=(sys.argv[3] if len(sys.argv)>3 else 'D:/PoB_work/m2371_work').rstrip('/')   # (2328) 引数 3＝出力先（既定 D:/PoB_work/m2371_work）
    os.makedirs(OUT,exist_ok=True)
    import glob
    for x in glob.glob(f'{OUT}/low10_*.txt')+[f'{OUT}/low10_arms.tsv']:   # (2338) 頭で自分の古い出力を消す＝途中で落ちた時に、新しい札と古い表が並ばない
        if os.path.exists(x): os.remove(x)
    for nm,d,ss in (('基準M','D:/PoB_work/keep_2447/base_ins',range(1,11)),('腕M',M,range(1,11)),('基準S11','D:/PoB_work/keep_2444/a11',range(11,21)),('腕S11',S11,range(11,21))):
        with ProcessPoolExecutor(4) as ex: R=[x for o in ex.map(one,[(d,s) for s in ss]) for x in o]
        c=collections.Counter(x[1] for x in R); print('##',nm,len(R),c.most_common(14)); e=collections.Counter(min(4,(x[2]-1783)//35) for x in R); print('時期(35年刻み)',sorted(e.items()),'持ち主が替わった四半期',sum(x[3]!=x[4] for x in R),'後も低いまま(9割)',sum(int(x[7].split()[1].split('/')[0])>.9*int(x[7].split('/')[1]) for x in R))
        open(f'{OUT}/low10_{nm}.txt','w',encoding='utf-8').write('\n'.join('\t'.join(map(str,x)) for x in R)+'\n')
    open(f'{OUT}/low10_arms.tsv','w',encoding='utf-8').write(''.join(f'{k}\t{v}\n' for k,v in (('基準M','D:/PoB_work/keep_2447/base_ins'),('腕M',M),('基準S11','D:/PoB_work/keep_2444/a11'),('腕S11',S11))))   # (2334) ext.py が腕の名と道を突き合わせる（(2338) 腕の札は最後に書く＝札が在れば 4 つの表が全て揃っている）
