# (1777) 合流の記録の読み手（採否に使わない）：ow の反証役 v 中 (b) の扱い。
# 5 行の〈最初の年から 20 年の内に開いた国〉を、disc_s の E 行（開いた行）の techTerm と transmitTerm のどちらが大きいかで分けて数える。
# 使い方：python -I -X utf8 ow_split.py <基線の生> <腕の生> <種の起点> <種の数>
# 数え方は read_ow.py の [A] と同じ（年≦初年＋20・国は名で 1 回）。国ごとの項はその国の最初の E 行の値。
import sys, csv, collections, statistics
base, arm, s0, ns = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
ROWS = ['ルブラン法', '甜菜糖', 'ガス灯', '機関車', '転炉鋼']

def f(x):
    try:
        return float(x)
    except ValueError:
        return float('nan')

def run(d, label):
    tech = collections.defaultdict(list); trans = collections.defaultdict(list); tot = collections.defaultdict(list)
    for s in range(s0, s0 + ns):
        try:
            fh = open(f'{d}/disc_s{s}.tsv', encoding='utf-8')
        except FileNotFoundError:
            continue
        with fh:
            r = csv.reader(fh, delimiter='\t'); h = next(r); ix = {k: i for i, k in enumerate(h)}
            first = {}
            ev = collections.defaultdict(list)
            for x in r:
                if x[ix['kind']] != 'E' or x[ix['row']] not in ROWS:
                    continue
                ev[x[ix['row']]].append((int(x[ix['year']]), int(x[ix['quarter']]), x[ix['nation']], f(x[ix['techTerm']]), f(x[ix['transmitTerm']])))
        for row in ROWS:
            L = sorted(ev[row])
            if not L:
                tech[row].append(0); trans[row].append(0); tot[row].append(0); continue
            y0 = L[0][0]; seen = set(); nt = nr = 0
            for y, q, n, t, m in L:
                if y > y0 + 20 or n in seen:
                    continue
                seen.add(n)
                if t >= m:
                    nt += 1
                else:
                    nr += 1
            tech[row].append(nt); trans[row].append(nr); tot[row].append(nt + nr)
    print(f'[{label}] {d}')
    for row in ROWS:
        if not tot[row]:
            continue
        print(f'  {row}: 20 年の内 {tot[row]}・中央 {statistics.median(tot[row])}／技術の項が大 {tech[row]}・中央 {statistics.median(tech[row])}／伝わりの項が大 {trans[row]}・中央 {statistics.median(trans[row])}')

run(base, '基線'); run(arm, '腕')
