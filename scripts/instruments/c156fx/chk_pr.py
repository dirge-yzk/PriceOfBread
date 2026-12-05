import os,sys
d=sys.argv[1]
for s in range(1,11):
    p=os.path.join(d,f'nation_s{s}.tsv')
    f=open(p,encoding='utf-8'); h=f.readline().rstrip('\n').split('\t'); c={n:i for i,n in enumerate(h)}
    seen={}
    for line in f:
        a=line.rstrip('\n').split('\t'); n=a[c['nation']]
        if 'プロイセン' in n:
            u=a[c['nationUid']]; k=(n,u)
            if k not in seen: seen[k]=[a[c['year']] if 'year' in c else a[c['quarter']],None,a[c['totalPopulationK']]]
            seen[k][1]=a[c['year']] if 'year' in c else a[c['quarter']]
    print(s,[(k[0],k[1],v[0],v[1]) for k,v in seen.items()])
