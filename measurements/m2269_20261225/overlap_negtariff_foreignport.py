import csv,collections,os
D='D:/PoB_work/keep_2266/base_ins/'
def rows(f):
    with open(f,encoding='utf-8',newline='') as fh:
        r=csv.reader(fh,delimiter='\t'); h=next(r)
        for x in r: yield dict(zip(h,x))
tot=0; out=[]
for s in range(1,11):
    neg=set()
    for r in rows(D+f'scalars_s{s}.tsv'):
        try:
            if float(r['tariffTargetIndex'])<0: neg.add((r['nation'],r['year']))
        except: pass
    ports=set((r['nation'],r['region']) for r in rows(D+f'port_s{s}.tsv'))
    fp=set()
    for r in rows(D+f'rule_s{s}.tsv'):
        try:
            if float(r['ruleForeignShare'])>0 and (r['nation'],r['region']) in ports: fp.add((r['nation'],r['year']))
        except: pass
    ov=sorted(neg&fp,key=lambda k:(k[0],k[1]))
    out.append((s,len(neg),len(fp),ov))
for s,a,b,ov in out:
    print(s,'負の関税の国×年',a,'外国の持つ港の国×年',b,'重なり',len(ov),ov[:6],'最初の年',min([y for _,y in ov],default='-'))
