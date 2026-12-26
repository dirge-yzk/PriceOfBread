# (2301) 記録だけ：初めから公教育の 5 か国と残りの正統性（crownpc_s の legitimacyIndex の種の中央・opm の事前登録 [13] d と同じ形）。python -I -X utf8 legit.py <生>:<起点> …
import sys,collections,statistics as st
Q=(0,4,20,40,80,148); P=('イギリス','アメリカ','プロイセン','ネーデルラント','ザクセン')
for g in sys.argv[1:]:
    d,b=g.rsplit(':',1); R=collections.defaultdict(list)
    for s in range(int(b),int(b)+10):
        with open(f'{d}/crownpc_s{s}.tsv',encoding='utf-8-sig') as f:
            h=f.readline().rstrip('\n').split('\t'); i,j,k=[h.index(c) for c in ('quarter','nation','legitimacyIndex')]
            for l in f:
                c=l.split('\t',k+1); q=int(c[i])
                if q>Q[-1]: break
                if q in Q and c[k] not in ('','nan','NaN'): R[c[j] if c[j] in P else '残り',q].append(float(c[k]))
    print('##',g); print('国',*Q,sep='\t')
    for n in P+('残り',): print(n,*(f'{st.median(R[n,q]):.3f}' if R[n,q] else '-' for q in Q),sep='\t')
