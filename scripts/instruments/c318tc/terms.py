# (2117) c318tc 財ごとの項の集計（terms_raw.tsv → terms.tsv）。使い方：python -I -X utf8 terms.py <work> <goods.json>
import json,collections,sys
work,gj=sys.argv[1],sys.argv[2]
d=json.load(open(gj,encoding='utf-8-sig'))
gl=d.get('goods',d) if isinstance(d,dict) else d
names={g['id']:g['name'] for g in gl}
seen=set(); acc={'base':collections.defaultdict(float),'md':collections.defaultdict(float)}
for ln in open(work+'/terms_raw.tsv',encoding='utf-8'):
    f=ln.rstrip('\n').split('\t')
    if f[1]=='TOTAL': continue
    key=(f[0],f[1],f[2])
    if key in seen: continue   # Theory の 2 行目（外挿の重み 0）は既定と同じ値
    seen.add(key); acc[f[0]][int(f[2])]+=float(f[5])
med={i for i,n in names.items() if n in ('医薬品','キニーネ')}
rows=[]; shifts={}
for g in sorted(set(acc['base'])|set(acc['md'])):
    b=acc['base'][g]; m=acc['md'][g]; shifts[g]=m-b
    rows.append((g,names.get(g,'?'),b,m,m-b))
out=['good_id\tname\tdSat_base\tdSat_md\tshift_md_minus_base']+[f"{g}\t{n}\t{b:.6f}\t{m:.6f}\t{s:.6f}" for g,n,b,m,s in rows]
tb=sum(r[2] for r in rows); tm=sum(r[3] for r in rows)
sa=sum(abs(v) for v in shifts.values()); sm=sum(abs(shifts[g]) for g in med if g in shifts)
out.append(f"TOTAL\tsum_dSat\t{tb:.6f}\t{tm:.6f}\t{tm-tb:.6f}")
out.append(f"MED\tids={sorted(med)}\tsum_abs_shift_all={sa:.6f}\tmed={sm:.6f}\tf={sm/sa if sa else 0:.4f}")
open(work+'/terms.tsv','w',encoding='utf-8',newline='\n').write('\n'.join(out)+'\n')
top=sorted(rows,key=lambda r:-abs(r[4]))[:8]
for r in top: print(r)
print(out[-2]); print(out[-1])
