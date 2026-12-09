# (1754) dc §0-1 自国の項：国が行を開いた四半期（clock 表の E 行）の自国の a と、その国のその年の労働の使用 L_n（labor 表 Q4・平＋農）の比 a/L_n。
# 使い方: python -I -X utf8 ownpaper.py <生> [<生2> ...]
import sys, os, glob, csv, statistics as st
csv.field_size_limit(10**9)
def rows(p):
    with open(p, encoding='utf-8', newline='') as f:
        r = csv.reader(f, delimiter='\t'); h = next(r)
        for x in r: yield dict(zip(h, x))
for d in sys.argv[1:]:
    a_abs = []; a_rat = []; by = {}
    for p in sorted(glob.glob(os.path.join(d, 'clock_s*.tsv'))):
        s = os.path.basename(p)[7:-4]
        L = {}
        for x in rows(os.path.join(d, f'labor_s{s}.tsv')):
            if int(x['quarter']) % 4 == 3: L[(int(x['year']), x['nation'])] = float(x['plainSoldPerMonth']) + float(x['farmSoldPerMonth'])
        for x in rows(p):
            if x['kind'] != 'E' or int(x['decade']) <= 1780: continue
            a = float(x['ownPerMonth']); y = int(x['year']); n = x['ownNation']
            ln = L.get((y, n)) or L.get((y - 1, n))
            if not (a > 0) or not ln: continue
            a_abs.append(a); a_rat.append(a / ln); by.setdefault(int(x['decade']), []).append(a / ln)
    print(f'== {d}  開いた件（d>0・a>0・L_n あり）{len(a_abs)}')
    if a_abs:
        q = lambda v, f: sorted(v)[int(f * (len(v) - 1))]
        print(f'  a の絶対量: 10%={q(a_abs,.1):.3f} 中央={st.median(a_abs):.3f} 90%={q(a_abs,.9):.3f}')
        print(f'  a/L_n     : 10%={q(a_rat,.1):.6f} 中央={st.median(a_rat):.6f} 90%={q(a_rat,.9):.6f}')
        print('  年代ごとの a/L_n の中央値: ' + ' '.join(f'{k}:{st.median(v):.5f}({len(v)})' for k, v in sorted(by.items())))
