# (2420) プロイセンが州を全て失った種と年・本国の州を最後に取った国（結果を見た後に組んだ・記録だけ）。読むだけ。
#   python -I -X utf8 side_prussia.py <基線 M> <基線 S11> <線 M> <線 S11>
import sys
from concurrent.futures import ProcessPoolExecutor
def one(a):
    d,s=a; own={}; last={}; ev=[]; init=set(); lastq=None
    with open(f'{d}/region_s{s}.tsv',encoding='utf-8-sig') as f:
        h=f.readline().rstrip('\r\n').split('\t'); q,y,n,r=(h.index(c) for c in('quarter','year','nation','region'))
        for l in f:
            t=l.split('\t',6)
            if t[q]=='0' and t[n]=='プロイセン': init.add(t[r])
            if t[r] in init or t[n]=='プロイセン':
                if own.get(t[r],t[n])!=t[n] and 'プロイセン' in(own[t[r]],t[n]): ev.append((int(t[y]),t[r],own[t[r]],t[n]))
                own[t[r]]=t[n]
    return s,sorted(init),ev,[r for r,o in own.items() if o=='プロイセン']
if __name__=='__main__':
    for nm,d,ss in (('基',sys.argv[1],range(1,11)),('基',sys.argv[2],range(11,21)),('線',sys.argv[3],range(1,11)),('線',sys.argv[4],range(11,21))):
        with ProcessPoolExecutor(5) as ex:
            for s,i,ev,own in ex.map(one,[(d,s) for s in ss]): print(nm,s,'開幕',len(i),'終わり',len(own),' '.join(f'{y}:{r}:{a}→{b}' for y,r,a,b in ev))
