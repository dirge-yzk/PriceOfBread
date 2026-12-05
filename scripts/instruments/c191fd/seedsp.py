# (1634) c191fd 追記 3：AI の着工・最良・枠で落ちた回・拒まれた回（1900〜1949 の和）の種ごとの値と中央値を、m1633 と gd の前の M・S11 の基線で並べる（W1 の 1.10 の出どころ）。
import csv,sys,statistics as st
csv.field_size_limit(10**9)
def agg(ins,s):
    d={}
    with open(f'{ins}/aib_s{s}.tsv',encoding='utf-8',newline='') as f:
        for r in csv.DictReader(f,delimiter='\t'):
            if 1900<=int(r['year'])<=1949:
                for c in ('startedCount','bestRegionCount','skipRoomCount','refusedCount','returnFundingCount'):
                    try: d[c]=d.get(c,0)+float(r[c])
                    except: pass
    return d
for ins,a,b in (('D:/PoB_work/keep_1633/base_ins',1,10),('E:/PoB_work/keep_1633/a11',11,20),('D:/PoB_work/keep_1629/base_ins',1,10),('E:/PoB_work/keep_1629/a11',11,20)):
    per=[agg(ins,s) for s in range(a,b+1)]
    print(ins, ' '.join(f"{c}:med={st.median([p[c] for p in per]):.0f}[{min(p[c] for p in per):.0f}-{max(p[c] for p in per):.0f}]" for c in ('startedCount','bestRegionCount','skipRoomCount','refusedCount')))
    print('  started per seed', [int(p['startedCount']) for p in per], 'skip/best', round(st.median([p['skipRoomCount']/p['bestRegionCount'] for p in per]),4))
