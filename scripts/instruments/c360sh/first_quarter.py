# (2308) 線 c360sh の止める線 B と門 U6：python -I -X utf8 first_quarter.py <着手前の木の表> <この木の表>（種 1・2 四半期・61 国の rule_s_1）
# 最初の四半期に、2 州以上の国の支配の 4 区分が 1 つでも違えば赤。1 州の国は、着手前の行（開幕の値）から手の式で出した 1 歩と比べる（エンジンの関数は呼ばない）。設計の first_quarter.py の写しに終了の値を足した物。
import sys,collections as C
A,B=sys.argv[1:3]
def L(p): return open(p,encoding='utf-8-sig').read().split('\n')
h,*x=L(f'{A}/rule_s1.tsv'); y=L(f'{B}/rule_s1.tsv')[1:]; ix={k:i for i,k in enumerate(h.split('\t'))}
def G(x):
    d=C.defaultdict(lambda:C.defaultdict(dict))
    for l in x:
        if l: v=l.split('\t'); d[int(v[0])][v[2]][v[3]]=v
    return d
a,b=G(x),G(y); one={n for n,r in a[0].items() if len(r)==1}
R=[ix[k] for k in('ruleStateShare','ruleLocalShare','ruleForeignShare','ruleUngovShare')]; leak=None; moved=0
for q in sorted(a):
    two=[(n,g) for n in a[q] if n not in one for g in a[q][n]]
    m=[(n,g) for n,g in two if [a[q][n][g][i] for i in R]!=[b[q].get(n,{}).get(g,['']*99)[i] for i in R]]
    w=[(n,g) for n,g in two if a[q][n][g]!=b[q].get(n,{}).get(g)]
    o=[n for n in one if n in a[q] and [next(iter(a[q][n].values()))[i] for i in R]!=[next(iter(b[q][n].values()))[i] for i in R]]
    if q==0: leak=len(m); n2=len(two); moved=len(o)
    print(f'四半期 {q}：2 州以上の国 {len(a[q])-len(one)}・州 {len(two)}：4 区分の違う州 {len(m)}・行のどこかが違う州 {len(w)}｜1 州の国 {len(one)}：動いた国 {len(o)}・動かない {sorted(one-set(o))}')
worst=0
for n in one:
    r=next(iter(a[0][n].values())); s=next(iter(b[0][n].values())); f=[float(r[i]) for i in R]; g=[float(s[i]) for i in R]
    tl=min(1,float(r[ix['ruleInitLocalShare']])*float(r[ix['intermediaryDegreeIndex']])); fr=float(r[ix['portForeignShare']]); t=[max(0,1-tl-fr),tl,fr,0]
    o=[p+.025*(c-p) for p,c in zip(f,t)]; S=sum(o); worst=max(worst,max(abs(p/S-c) for p,c in zip(o,g)))
print(f'1 州の国の 1 歩：手の式との差の最大 {worst:.2e}')
ok=leak==0 and n2>=200 and moved>=10 and worst<=1e-9
print('線 B・門 U6：'+('通る' if ok else '赤')+f'（漏れ {leak}/{n2} 州・動いた 1 州の国 {moved}・手の式との差 {worst:.2e}）'); sys.exit(0 if ok else 1)
