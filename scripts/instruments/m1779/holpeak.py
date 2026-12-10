import sys,csv
# 使い方: holpeak.py <ins> <種> <州>  → ピーク・最小（ピーク後）・最後・比
ins,s,reg=sys.argv[1],sys.argv[2],sys.argv[3]
rows=[]
with open(f'{ins}/region_s{s}.tsv',encoding='utf-8') as f:
    r=csv.DictReader(f,delimiter='\t')
    for x in r:
        if x['region']==reg:
            rows.append((int(x['quarter']),float(x['year']),float(x['populationK']),x['nation']))
d={}
for q,y,p,n in rows: d[q]=(y,d.get(q,(y,0,n))[1]+p,n)
qs=sorted(d); pk=max(qs,key=lambda q:d[q][1]); after=[q for q in qs if q>=pk]
mn=min(after,key=lambda q:d[q][1])
print(f'{ins} s{s} {reg}: peak {d[pk][1]:.2f}({d[pk][0]:.0f}) min-after {d[mn][1]:.2f}({d[mn][0]:.0f}) ratio {d[mn][1]/d[pk][1]:.3f} last {d[qs[-1]][1]:.2f}({d[qs[-1]][0]:.0f}) {d[qs[-1]][2]}')
