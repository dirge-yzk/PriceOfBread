# (2335) 国の無い標的への仕掛けと屈服の数（10 種の和・年の区切りごと）と種ごとの最初の年（invade_s・記録だけ・腕の後に選んだ読み）：python -I -X utf8 first_land.py <生>:<種の起点> …
import csv,sys,collections as C
for g in sys.argv[1:]:
    d,b=g.rsplit(':',1);b=int(b);o=C.Counter();u=C.Counter();first=[]
    for s in range(b,b+10):
        ys=[]
        for r in csv.DictReader(open(f'{d}/invade_s{s}.tsv',encoding='utf-8-sig'),delimiter='\t'):
            if r['targetIsNation']!='0': continue
            y=int(r['year']);k=next(e for e in(1793,1800,1820,1850,1880,1913,1950) if y<=e);o[k]+=1;ys.append(y)
            if r['submitted']=='1':u[k]+=1
        first.append(min(ys) if ys else None)
    print(g,'仕掛け',dict(sorted(o.items())),'屈服',dict(sorted(u.items())),'最初の年',first)
