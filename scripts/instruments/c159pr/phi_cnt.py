import sys, csv
csv.field_size_limit(10**9)
YRS=('1820','1850','1880','1913','1950')
for arg in sys.argv[1:]:
    n,d=arg.split('=',1); c={y:0 for y in YRS}
    for s in range(1,11):
        for r in csv.DictReader(open('%s/trrail_s%d.tsv'%(d,s),encoding='utf-8'),delimiter='\t'):
            if r['year'] in c:
                try:
                    if float(r['phiEnd'])>0: c[r['year']]+=1
                except ValueError: pass
    print(n,'φ>0 の州×年（10 種の和）',' '.join('%s:%d'%(y,c[y]) for y in YRS))
