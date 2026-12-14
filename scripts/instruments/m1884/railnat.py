# (1884) 合流（波260）：国ごとの 1913 年の線路（trrail_s の railTrackEnd の和）の腕÷基線と清÷普（反証役 v2 の中の記録・門にしない）。python -I -X utf8 railnat.py <基線の生> <腕の生> <種の起点>
import sys,os,statistics as st
def rd(d,s):
    p=os.path.join(d,f'trrail_s{s}.tsv'); L=open(p,'rb').read().decode('utf-8').split('\n'); h=L[0].rstrip('\r').split('\t')
    iy,ino,it=h.index('year'),h.index('nation'),h.index('railTrackEnd'); out={}
    for l in L[1:]:
        c=l.rstrip('\r').split('\t')
        if len(c)<=it or int(c[iy])!=1913: continue
        try: out[c[ino]]=out.get(c[ino],0)+float(c[it])
        except: pass
    return out
base,arm,s0=sys.argv[1],sys.argv[2],int(sys.argv[3])
N=['プロイセン','ドイツ','清','ロシア','イギリス','アメリカ','フランス','日本']
B={n:[] for n in N}; A={n:[] for n in N}; qb=[]; qa=[]
for s in range(s0,s0+10):
    b,a=rd(base,s),rd(arm,s)
    for n in N:
        if n in b: B[n].append(b[n])
        if n in a: A[n].append(a[n])
    pb=b.get('ドイツ',b.get('プロイセン',0)); pa=a.get('ドイツ',a.get('プロイセン',0))
    if pb>0: qb.append(b.get('清',0)/pb)
    if pa>0: qa.append(a.get('清',0)/pa)
for n in N:
    if B[n] and A[n]: print(f'{n}\t1913 線路 基線 {st.median(B[n]):.4g}（{len(B[n])} 種）\t腕 {st.median(A[n]):.4g}（{len(A[n])} 種）\t腕÷基線 {st.median(A[n])/st.median(B[n]):.3g}')
print(f'清÷普（独）1913 基線 {st.median(qb):.3g} 腕 {st.median(qa):.3g}' if qb and qa else 'n/a')
