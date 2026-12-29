# (2406) 線 6 の読み替えの確かめ：popfix80 の畳んだ表（作った量 careMadeQty と、買えた量 doctorCareMean×popMeanK の両方が在る）で、2 つの数え方が同じ国を〈戻らない〉と言うか。
#   python -I -X utf8 proxy6.py <E:/PoB_work/popfix80/out_arms80>
import csv, io, os, statistics as st, sys, tarfile
sys.stdout.reconfigure(encoding='utf-8'); D = sys.argv[1]; X = {}; kn = {}
for g in 'abcd':
    with tarfile.open(f'{D}/pop_{g}_rd.tgz') as z:
        m = next(m for m in z.getmembers() if os.path.basename(m.name) == 'stk.tsv'); r = csv.DictReader(io.TextIOWrapper(z.extractfile(m), encoding='utf-8-sig'), delimiter='\t')
        for w in r:
            k = (w['s'], w['nation']); y = int(w['year']); X[(*k, y)] = (float(w['careMadeQty']), float(w['doctorCareMean']) * float(w['popMeanK']))
            if float(w['germKnownMonthsCount']) > 0: kn[k] = min(kn.get(k, 9999), y)
N = []
for (s, g), y in kn.items():
    v = [X.get((s, g, y + d)) for d in (-1, 0, 1, 2)]
    if None in v or not (v[0][0] > 0 and v[0][1] > 0): continue
    N.append([[v[d][i] / v[0][i] for d in (1, 2, 3)] for i in (0, 1)])
for i, n in enumerate(('作った量', '買えた量（読み替え）')): print(n, '数えた国', len(N), '戻らない国', sum(x[i][1] < .5 and x[i][2] < .5 for x in N), '中央 その年・翌年・翌々年', [round(st.median(x[i][d] for x in N), 2) for d in range(3)], '翌年の最小', round(min(x[i][1] for x in N), 2))
d = [abs(x[0][1] - x[1][1]) for x in N]; print('翌年の比の差：中央', round(st.median(d), 3), '最大', round(max(d), 3))
