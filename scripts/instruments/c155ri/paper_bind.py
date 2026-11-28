# (1442) c155ri 紙の台本 P5：州の建設が予算で縛られた月の割合（consf_s・計器の国・10 種）＝建設の単価が下がった時に建設が増える余地。
import sys, csv, collections
raw, outp = sys.argv[1], sys.argv[2]
def fl(x):
    try:
        v = float(x); return v if v == v else 0.0
    except Exception: return 0.0
A = collections.defaultdict(lambda: [0.0, 0.0, 0.0, 0.0, 0.0])
for s in range(1, 11):
    with open(f"{raw}/consf_s{s}.tsv", newline='', encoding='utf-8') as f:
        rd = csv.reader(f, delimiter='\t'); h = next(rd); ix = {k: i for i, k in enumerate(h)}
        for row in rd:
            if row[ix['scope']] not in ('all', '全て', 'nation'): pass
            d = (int(row[ix['year']]) // 20) * 20
            e = A[d]; e[0] += fl(row[ix['desiringRegionMonthsCount']]); e[1] += fl(row[ix['budgetBoundRegionMonthsCount']])
            e[2] += fl(row[ix['desiredMoneySum']]); e[3] += fl(row[ix['budgetMoneySum']]); e[4] += fl(row[ix['plannedMoneySum']])
L = ["P5 consf_s（10 種の和・全ての scope の行）：予算で縛られた州×月÷建設を望んだ州×月・planned÷desired",
     "帯\t望んだ州月\t予算で縛られた州月\t縛られた割合\tdesired\tbudget\tplanned\tplanned÷desired"]
for d in sorted(A):
    e = A[d]
    L.append(f"{d}\t{e[0]:.4g}\t{e[1]:.4g}\t{e[1] / e[0] if e[0] else float('nan'):.3f}\t{e[2]:.4g}\t{e[3]:.4g}\t{e[4]:.4g}\t{e[4] / e[2] if e[2] else float('nan'):.3f}")
open(outp, 'w', encoding='utf-8', newline='\n').write("\n".join(L) + "\n")
print('ok')
