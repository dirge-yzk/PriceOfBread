# (2311) 線 sh の記録の足し（反証の中 2 件への答え・記録だけ・門でない）：python -I -X utf8 extra_sh.py <生>:<種の起点> …（rule_s だけを読む）
# ① 1 州の国（1 つ前の記録も同じ国・同じ州・1 州）で外国の区分が上がった種の数・記録の数・いちばん高い値
# ② 1850 年の末に仲介者の権利の残高が 1 未満の 1 州の国：在地の割合と開幕の在地の割合
import sys,collections
from concurrent.futures import ProcessPoolExecutor
def one(a):
    d,s=a; Q=collections.defaultdict(lambda:collections.defaultdict(list))
    with open(f'{d}/rule_s{s}.tsv',encoding='utf-8-sig') as f:
        h=f.readline().rstrip('\n').split('\t'); ix=[h.index(c) for c in('quarter','nation','region','ruleForeignShare','ruleLocalShare','ruleInitLocalShare','intermediaryDegreeIndex','foreignRulerCount')]
        for l in f:
            c=l.rstrip('\n').split('\t'); v=[c[i] for i in ix]; Q[int(v[0])][v[1]].append((v[2],*map(float,v[3:])))
    up=collections.Counter(); top={}; prev={}; low=[]
    for q in sorted(Q):
        now={n:r[0] for n,r in Q[q].items() if len(r)==1}
        for n in Q[q]:
            if n not in now: prev.pop(n,None)   # 州が 2 つ以上になった国は切る
        for n,r in now.items():
            if n in prev and prev[n][0]==r[0] and r[1]>prev[n][1]+1e-9:
                up[n]+=1
                if r[1]>top.get(n,(0,))[0]: top[n]=(round(r[1],3),1783+q//4)
        prev.update(now)   # 小さい国の行は毎四半期は出ない＝その国の 1 つ前の記録と比べる
        if q==271: low=[(n,round(r[2],3),round(r[3],3),round(r[4],3)) for n,r in now.items() if r[4]<1-1e-9]
    return s,up,top,low
if __name__=='__main__':
    with ProcessPoolExecutor(5) as ex:
        for g in sys.argv[1:]:
            d,b=g.rsplit(':',1); R=list(ex.map(one,[(d,s) for s in range(int(b),int(b)+10)]))
            print('##',g,'① 1 州の国で外国の区分が上がった種',sum(1 for r in R if r[1]),'/10')
            for s,up,top,_ in R: print('  種',s,'国の数',len(up),'上がった記録',sum(up.values()),sorted(((v[0],n,v[1]) for n,v in top.items()),reverse=True)[:4])
            print('  ② 1850 年の末・権利の残高 1 未満の 1 州の国（国・在地・開幕の在地・残高）')
            for s,_,_,low in R: print('  種',s,low)
