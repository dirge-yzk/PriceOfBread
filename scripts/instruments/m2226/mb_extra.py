"""(2226) c343mb の反証役の中への答え（記録だけ・門でない）。使い方：python -I -X utf8 mb_extra.py <基準の生> <腕の生> [種の起点]
商人（classId 10）が船と石炭へ払った額（flow_s の take・Transport.cs）÷荷の払い（flow_s の take・BilateralMarket.cs）を、国を絞った表の
〈全〉〈清抜き〉〈イギリス〉・1784〜1850 年と 1851〜1913 年で、種ごとと 10 種の平均で出す（％）。どちらも同じ表の額の和の比。"""
import sys
B, A = sys.argv[1:3]; SB = int(sys.argv[3]) if len(sys.argv) > 3 else 1
G = ('全', '清抜き', 'イギリス')
def load(d, s):
    z = {}
    with open(f'{d}/flow_s{s}.tsv', encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\n').split('\t')
        iy, n, c, k, fn, am = (h.index(x) for x in ('year', 'nation', 'classId', 'kind', 'sourceFile', 'amountPerMonth'))
        for l in f:
            v = l.rstrip('\n').split('\t')
            if v[c] != '10' or v[k] != 'take' or v[fn] not in ('Transport.cs', 'BilateralMarket.cs'): continue
            y = int(v[iy]); p = 0 if 1784 <= y <= 1850 else 1 if 1851 <= y <= 1913 else None
            if p is None: continue
            for g in G:
                if g == '清抜き' and v[n] == '清' or g == 'イギリス' and v[n] != 'イギリス': continue
                w = z.setdefault((g, p), [0.0, 0.0]); w[v[fn] == 'BilateralMarket.cs'] -= float(v[am])
    return z
R = {t: {s: load(d, s) for s in range(SB, SB + 10)} for t, d in (('基準', B), ('腕', A))}
print('国の組\t期\t側\t10 種の平均（％）\t種ごと')
for g in G:
    for p, pn in ((0, '1784-1850'), (1, '1851-1913')):
        for t in ('基準', '腕'):
            v = [100 * R[t][s].get((g, p), [0, 0])[0] / x if (x := R[t][s].get((g, p), [0, 0])[1]) else float('nan') for s in R[t]]
            print(f'{g}\t{pn}\t{t}\t{sum(v)/len(v):.3f}\t' + ' '.join(f'{x:.2f}' for x in v))
