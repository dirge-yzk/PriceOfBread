# (1938) 合流の記録の台本：開幕の名目 GDP（nation_s の nominalGdpPerYear）の 腕÷基線 を国と種ごとに、1784〜1790 年の年の平均で並べる。
# ff の申し送り〈仏の GdpDrawdown〉と反証役 v の中を M で読む（記録だけ・門にしない）。
# 使い方：python -I -X utf8 frgdp.py <基線の生> <腕の生> <種の起点> [種の数 10] [国の名,...]
import sys, os, csv
from collections import defaultdict

base, arm = sys.argv[1], sys.argv[2]
s0 = int(sys.argv[3]); ns = int(sys.argv[4]) if len(sys.argv) > 4 else 10
NAT = sys.argv[5].split(',') if len(sys.argv) > 5 else ['フランス', 'イギリス', 'ロシア', '清', 'プロイセン', 'オーストリア']
YEARS = (os.environ.get('FRY') or '1784,1785,1787,1790').split(',')  # 読む年（FRY で替える）


def gdp(d, s):
    p = os.path.join(d, 'nation_s%d.tsv' % s)
    out = defaultdict(lambda: defaultdict(list))
    if not os.path.exists(p):
        return None
    with open(p, encoding='utf-8') as f:
        r = csv.reader(f, delimiter='\t'); h = next(r)
        iy, inn, ig = h.index('year'), h.index('nation'), h.index('nominalGdpPerYear')
        for x in r:
            if x[iy] in YEARS and x[inn] in NAT:
                try:
                    out[x[inn]][x[iy]].append(float(x[ig]))
                except ValueError:
                    pass
    return out


CA = {s: gdp(arm, s) for s in range(s0, s0 + ns)}
CB = {s: gdp(base, s) for s in range(s0, s0 + ns)}
print('国\t年\t' + '\t'.join('s%d' % s for s in range(s0, s0 + ns)) + '\t中央値')
for n in NAT:
    for y in YEARS:
        v = []
        for s in range(s0, s0 + ns):
            a, b = CA[s], CB[s]
            if not a or not b or not a[n][y] or not b[n][y]:
                v.append(None); continue
            ma = sum(a[n][y]) / len(a[n][y]); mb = sum(b[n][y]) / len(b[n][y])
            v.append(ma / mb if mb else None)
        ok = sorted(x for x in v if x is not None)
        med = ok[len(ok) // 2] if ok else None
        print('%s\t%s\t%s\t%s' % (n, y, '\t'.join('%.3f' % x if x is not None else '-' for x in v), '%.3f' % med if med is not None else '-'))
