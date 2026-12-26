import sys
R='ペトロパヴロフスク'
for g in sys.argv[1:]:
    d,b=g.rsplit(':',1)
    for s in range(int(b),int(b)+10):
        o={};pk=0;mn=9e9;ow=[]
        with open(f'{d}/region_s{s}.tsv',encoding='utf-8-sig') as f:
            h=f.readline().rstrip('\n').split('\t'); i={c:k for k,c in enumerate(h)}
            if s==int(b) and g==sys.argv[1]: print(h)
            pc=next(c for c in h if c in('popK','populationK')); 
            for l in f:
                if R not in l: continue
                c=l.rstrip('\n').split('\t'); q=int(c[i['quarter']]); p=float(c[i[pc]])
                if p>pk: pk=p;mn=p
                mn=min(mn,p)
                if q%80==68: o[1783+q//4]=round(p,1)
                n=c[i['nation']]
                if not ow or ow[-1][1]!=n: ow.append((1783+q//4,n))
        print(d.split('/')[1],s,'ピーク',round(pk,1),'後の底÷ピーク',round(mn/pk,3),o,ow[-3:])
