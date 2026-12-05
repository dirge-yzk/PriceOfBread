# (1569) s2 の記録の読み手（採否に使わない・記録）：基線の生と腕の生から、国ごとに〈同じ種の 腕÷基線〉の種の中央値を出す。
# 段1（pstaple_s）：R（パン÷米・腹 1.0）とパン・米・小麦粉・麦の値。州の値は州の人口で重みづける（設計 v5 の〈需要の重み〉ではない）。
#   パンか米の値が 0 以下か NaN の州は落とす＝落とした州の数を国×年ごとに基線と腕で出す（顔ぶれのずれを見る）。
# 段2（反証役の指摘 3 の 6 行のうち表のある 5 行）：
#   食の鎖の雇用＝recipeout の小麦粉とパンの outputSum × 労働の口（基線 0.5・0.5／腕 0.05・0.25）
#   米の農の労働の需要＝recipeout の米の outputSum × 農の労働の口（基線 0.4／腕 0.88）
#   失業の溜まり＝labor_s の plainUnemploymentShare（年の 4 四半期の平均）
#   主食の充足＝satneeds_s の foodFillLastMonth（年の 4 四半期の平均）
# 段3（開幕の跳ね）：satneeds の foodFillLastMonth の 1783〜1788 の最小と、pop_s（scope N）の deathsFamineK の 1783〜1788 の和
#   軍の換算は表が無い＝記録しない（軍の財 Coefficients.p07 MilitaryGoods に 4 財は無い＝コードの読みで動かない）。
# 使い方: python -I -X utf8 s2_read.py <基線の生> <腕の生> [年 ...] [--same-ports]   既定の年＝1790 1850 1900
#   基線と基線を --same-ports で渡すと段1・段2 は全て 1.000（旗 0 に当たる確かめ）。
import csv, glob, os, statistics as st, sys
NATIONS = ['フランス', 'イギリス', 'プロイセン', 'ロシア', '日本', '清']
COLS = ['breadPrice', 'ricePrice', 'flourPrice', 'wheatPrice']
PORT_BASE = {'小麦粉': 0.5, 'パン': 0.5, '米': 0.4}
PORT_ARM = {'小麦粉': 0.05, 'パン': 0.25, '米': 0.88}
def seed_of(f, pre): return os.path.basename(f)[len(pre):-4]
def rows(d, pre):
    for f in sorted(glob.glob(os.path.join(d, pre + '*.tsv'))):
        with open(f, encoding='utf-8') as fh:
            yield seed_of(f, pre), list(csv.DictReader(fh, delimiter='\t'))
def fnum(x):
    try:
        v = float(x)
    except (TypeError, ValueError):
        return None
    return None if v != v else v
def load_r(d, years):
    out, drop = {}, {}
    for seed, rd in rows(d, 'pstaple_s'):
        acc = {}
        for r in rd:
            y = int(r['year'])
            if y not in years or r['nation'] not in NATIONS: continue
            v = {k: fnum(r[k]) for k in COLS + ['popK']}
            if any(x is None for x in v.values()) or v['popK'] <= 0 or v['breadPrice'] <= 0 or v['ricePrice'] <= 0:
                drop[(y, r['nation'], seed)] = drop.get((y, r['nation'], seed), 0) + 1
                continue
            a = acc.setdefault((y, r['nation']), [0.0] * 5)
            a[0] += v['popK']
            for i, k in enumerate(COLS): a[i + 1] += v['popK'] * v[k]
        for key, a in acc.items():
            out[(key[0], key[1], seed)] = [a[i] / a[0] for i in range(1, 5)]
    return out, drop
def load_more(d, years, ports):
    out = {}
    for seed, rd in rows(d, 'recipeout_s'):
        for r in rd:
            y, n, g = int(r['year']), r['nation'], r['good']
            if y not in years or n not in NATIONS or g not in ports: continue
            v = fnum(r['outputSum'])
            if v is None: continue
            o = out.setdefault((y, n, seed), {})
            k = 'riceFarm' if g == '米' else 'chain'
            o[k] = o.get(k, 0.0) + v * ports[g]
    for pre, col, key in (('labor_s', 'plainUnemploymentShare', 'unemp'), ('satneeds_s', 'foodFillLastMonth', 'fill')):
        for seed, rd in rows(d, pre):
            acc = {}
            for r in rd:
                y, n = int(r['year']), r['nation']
                if y not in years or n not in NATIONS: continue
                v = fnum(r[col])
                if v is None: continue
                a = acc.setdefault((y, n), [0.0, 0]); a[0] += v; a[1] += 1
            for (y, n), a in acc.items(): out.setdefault((y, n, seed), {})[key] = a[0] / a[1]
    return out
def load_open(d):
    out = {}
    def slot(n, s): return out.setdefault((n, s), {'fillMin': 9e9, 'famineK': 0.0})
    for seed, rd in rows(d, 'satneeds_s'):
        for r in rd:
            if int(r['year']) > 1788 or r['nation'] not in NATIONS: continue
            v = fnum(r['foodFillLastMonth'])
            if v is None: continue
            o = slot(r['nation'], seed); o['fillMin'] = min(o['fillMin'], v)
    for seed, rd in rows(d, 'pop_s'):
        for r in rd:
            if r['scope'] != 'N' or int(r['year']) > 1788 or r['nation'] not in NATIONS: continue
            v = fnum(r['deathsFamineK'])
            if v is None: continue
            slot(r['nation'], seed)['famineK'] += v
    return out
def med_ratio(a, b, seeds, k):
    xs = [a[s][k] / b[s][k] for s in seeds if k in a[s] and k in b[s] and b[s][k] > 0]
    return f'{st.median(xs):.3f}' if xs else '-'
def main():
    args = [x for x in sys.argv[1:] if not x.startswith('--')]
    same = '--same-ports' in sys.argv
    years = [int(y) for y in args[2:]] or [1790, 1850, 1900]
    (b, db), (a, da) = load_r(args[0], years), load_r(args[1], years)
    print('段1\t年\t国\t種の数\tR基線\tR腕\tR(腕÷基線)\tパン(腕÷基線)\t米(腕÷基線)\t小麦粉(腕÷基線)\t麦(腕÷基線)\t落とした州(基線の種の和)\t落とした州(腕の種の和)')
    for y in years:
        for n in NATIONS:
            seeds = sorted(s for (yy, nn, s) in b if yy == y and nn == n and (y, n, s) in a)
            dbs = sum(v for (yy, nn, s), v in db.items() if yy == y and nn == n)
            das = sum(v for (yy, nn, s), v in da.items() if yy == y and nn == n)
            if not seeds: print(f'段1\t{y}\t{n}\t0\t\t\t\t\t\t\t\t{dbs}\t{das}'); continue
            rb = [b[(y, n, s)][0] / b[(y, n, s)][1] for s in seeds]
            ra = [a[(y, n, s)][0] / a[(y, n, s)][1] for s in seeds]
            rat = [st.median([a[(y, n, s)][i] / b[(y, n, s)][i] for s in seeds if b[(y, n, s)][i] > 0]) for i in range(4)]
            rr = st.median([x / z for x, z in zip(ra, rb)])
            print(f'段1\t{y}\t{n}\t{len(seeds)}\t{st.median(rb):.3f}\t{st.median(ra):.3f}\t{rr:.3f}\t' + '\t'.join(f'{v:.3f}' for v in rat) + f'\t{dbs}\t{das}')
    mb = load_more(args[0], years, PORT_BASE)
    ma = load_more(args[1], years, PORT_BASE if same else PORT_ARM)
    print('段2\t年\t国\t食の鎖の雇用(腕÷基線)\t米の農の労働(腕÷基線)\t失業の溜まり(腕÷基線)\t主食の充足(腕÷基線)\t種の数')
    for y in years:
        for n in NATIONS:
            sb = {s: v for (yy, nn, s), v in mb.items() if yy == y and nn == n}
            sa = {s: v for (yy, nn, s), v in ma.items() if yy == y and nn == n}
            seeds = sorted(set(sb) & set(sa))
            print(f'段2\t{y}\t{n}\t' + '\t'.join(med_ratio(sa, sb, seeds, k) for k in ('chain', 'riceFarm', 'unemp', 'fill')) + f'\t{len(seeds)}')
    ob, oa = load_open(args[0]), load_open(args[1])
    print('段3\t国\t開幕の充足の最小(基線の種の中央)\t同(腕)\t開幕の飢えの死 千人(基線の種の中央)\t同(腕)\t種の数')
    for n in NATIONS:
        seeds = sorted({s for (nn, s) in ob if nn == n} & {s for (nn, s) in oa if nn == n})
        if not seeds: print(f'段3\t{n}\t\t\t\t\t0'); continue
        f = lambda o, k: st.median([o[(n, s)][k] for s in seeds])
        print(f'段3\t{n}\t{f(ob, "fillMin"):.3f}\t{f(oa, "fillMin"):.3f}\t{f(ob, "famineK"):.1f}\t{f(oa, "famineK"):.1f}\t{len(seeds)}')
main()
