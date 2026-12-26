# (2296) 国ごとの州の数と植民地の州の数（region_s・記録だけ・腕の後に選んだ読み）：python -I -X utf8 colony_count.py <生>:<種の起点> …
import sys,collections,statistics as st
from concurrent.futures import ProcessPoolExecutor
Q=(0,80,148,208,268,388,520,664)   # 1783・1803・1820・1835・1850・1880・1913・1949
def one(a):
    d,s=a;o=collections.Counter()
    with open(f'{d}/region_s{s}.tsv',encoding='utf-8-sig') as f:
        h=f.readline().rstrip('\n').split('\t');iq,inn,it=[h.index(c) for c in('quarter','nation','tier')]
        for l in f:
            c=l.split('\t',it+1);q=int(c[iq])
            if q in Q: o[q,c[inn]]+=1;o[q,'世界']+=1;o[q,c[inn]+'/植民地']+=c[it]=='Colonial'
    return o
if __name__=='__main__':
    with ProcessPoolExecutor(6) as ex:
        for g in sys.argv[1:]:
            d,b=g.rsplit(':',1);R=list(ex.map(one,[(d,s) for s in range(int(b),int(b)+10)]));print('##',g)
            print('国',*(1783+q//4 for q in Q),'（州の数の平均）｜1850 年の種ごと',sep='\t')
            for n in('世界','清','清/植民地','イギリス','スペイン','フランス','ポルトガル','ネーデルラント','ロシア','日本','アメリカ','オスマン','マラータ同盟'):
                print(n,*(f'{st.mean(r[q,n] for r in R):.1f}' for q in Q),' '.join(str(r[268,n]) for r in R),sep='\t')
