import collections as C
B='D:/PoB_work/keep_2366/'; L={'基M':(B+'base_ins',range(1,11)),'線M':('D:/PoB_work/keep_2371/base_ins',range(1,11)),'基S':(B+'a11',range(11,21)),'線S':('D:/PoB_work/keep_2371/a11',range(11,21))}
keep={}
for a,(d,S) in L.items():
    for s in S:
        c=C.defaultdict(lambda:C.Counter()); 
        with open(f'{d}/fiscal_s{s}.tsv',encoding='utf-8-sig') as f:
            h=f.readline().rstrip('\r\n').split('\t'); I={k:h.index(k) for k in h}
            for l in f:
                x=l.rstrip('\r\n').split('\t')
                if float(x[I['devaluedPerMonth']] or 0)>0:
                    c[x[1]][int(x[2])//10*10]+=1; 
        for n,k in c.items():
            if sum(k.values())>=20: print(a,s,n,sum(k.values()),dict(sorted(k.items())))
