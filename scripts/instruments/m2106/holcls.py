import csv,sys
csv.field_size_limit(1<<30)
cases=[('M','D:/PoB_work/keep_2103/base_ins','D:/PoB_work/keep_2106/base_ins',5,'ペトロパヴロフスク'),('M','D:/PoB_work/keep_2103/base_ins','D:/PoB_work/keep_2106/base_ins',10,'ホバート'),('S11','E:/PoB_work/keep_2103/a11','E:/PoB_work/keep_2106/a11',13,'マノクワリ'),('S11','E:/PoB_work/keep_2103/a11','E:/PoB_work/keep_2106/a11',18,'アクモラ')]
def ser(d,s,reg):
    out=[]
    with open(f'{d}/region_s{s}.tsv',encoding='utf-8',newline='') as f:
        r=csv.reader(f,delimiter='\t');h=next(r);ix={k:i for i,k in enumerate(h)}
        for row in r:
            if row[ix['region']]==reg:
                out.append((int(row[ix['year']]),float(row[ix['populationK']]),row[ix['nation']]))
    return out
for arm,b,a,s,reg in cases:
    for lab,d in (('基線',b),('腕',a)):
        x=ser(d,s,reg)
        pk=max(x,key=lambda t:t[1]); after=[t for t in x if t[0]>=pk[0]]; mn=min(after,key=lambda t:t[1])
        print(f'{arm} s{s} {reg} {lab}: ピーク {pk[1]:.1f}({pk[0]}) 後の最小 {mn[1]:.1f}({mn[0]}) 比 {mn[1]/pk[1]:.3f} 末 {x[-1][1]:.1f}({x[-1][0]}) 国 {x[-1][2]}')
