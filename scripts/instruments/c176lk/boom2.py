# (1563) c176lk：州の稼ぎの急騰の件数（scripts/instruments/c174lk/boom.py の写しを広げた・読むだけ・門にしない＝記録）。
# held_c174lk §7 の直し：名目の稼ぎ earnedPerMonth は自国通貨で値段の水準も入るので、州の値段の水準 regionPriceLevel（cearn 表）で割った値でも数える。
# 定義（州×種で 1 件・最初に当たった四半期だけ）：12 四半期で稼ぎが 20 倍以上・稼ぎ＞産出（工場＋採掘の参照値）×3・人口 5 千人以上。
#   名目＝boom.py と同じ（earnedPerMonth）。実質＝earnedPerMonth÷regionPriceLevel（同じ州・同じ四半期の cearn の行・欠けか 0 以下はその行を飛ばす）。
# 使い方：python -I -X utf8 boom2.py --base <基線の生> --arm <腕の生> [--seeds 1-10] [--out <ファイル>]
#   生は計器つきの出力（region_s<種>.tsv・cearn_s<種>.tsv）。cearn が無い側（a11・n1）は実質を n/a と書く。
import argparse, os

P = argparse.ArgumentParser()
P.add_argument('--base', required=True); P.add_argument('--arm', required=True)
P.add_argument('--seeds', default='1-10'); P.add_argument('--out', default=None)
A = P.parse_args()
a, b = A.seeds.split('-'); SEEDS = list(range(int(a), int(b) + 1))


def path(d, t, s):
    for p in (os.path.join(d, f'{t}_s{s}.tsv'), os.path.join(d, 'ins', f'{t}_s{s}.tsv')):
        if os.path.exists(p): return p
    return None


def plevel(d, s):
    p = path(d, 'cearn', s)
    if p is None: return None
    f = open(p, encoding='utf-8'); h = f.readline().rstrip('\n').split('\t'); ix = {k: i for i, k in enumerate(h)}
    iR, iL = ix['region'], ix['regionPriceLevel']
    out = {}
    for ln in f:
        c = ln.rstrip('\n').split('\t')
        try: out[(int(c[0]), c[iR])] = float(c[iL])
        except (ValueError, IndexError): continue
    return out


def count(d, s):
    p = path(d, 'region', s)
    if p is None: return None, None, [], []
    pl = plevel(d, s)
    f = open(p, encoding='utf-8'); h = f.readline().rstrip('\n').split('\t'); ix = {k: i for i, k in enumerate(h)}
    iR, iP, iE, iF, iX = ix['region'], ix['populationK'], ix['earnedPerMonth'], ix['factoryOutputRefValuePerMonth'], ix['extractionOutputRefValuePerMonth']
    hn, hr, hitN, hitR, nmN, nmR = {}, {}, set(), set(), [], []
    for ln in f:
        c = ln.rstrip('\n').split('\t'); q = int(c[0]); r = c[iR]
        try: e = float(c[iE]); pp = float(c[iP]); o = float(c[iF]) + float(c[iX])
        except ValueError: continue
        e0 = hn.setdefault(r, {}).pop(q - 12, None); hn[r][q] = e
        if e0 is not None and r not in hitN and pp >= 5 and e0 > 0 and e >= 20 * e0 and e > 3 * max(o, 1e-9):
            hitN.add(r); nmN.append(f's{s}:{r}@{q}')
        if pl is None: continue
        lv = pl.get((q, r))
        if lv is None or not (lv > 0): continue
        er = e / lv
        r0 = hr.setdefault(r, {}).pop(q - 12, None); hr[r][q] = er
        if r0 is not None and r not in hitR and pp >= 5 and r0 > 0 and er >= 20 * r0 and er > 3 * max(o, 1e-9):
            hitR.add(r); nmR.append(f's{s}:{r}@{q}')
    return len(hitN), (len(hitR) if pl is not None else None), nmN, nmR


out = [f'# boom2 base={A.base} arm={A.arm} seeds={A.seeds}\t名目_base\t名目_arm\t実質_base\t実質_arm']
tot = {k: 0 for k in ('nb', 'na', 'rb', 'ra')}; naR = {'b': False, 'a': False}
for s in SEEDS:
    nb, rb, _, _ = count(A.base, s); na, ra, nmN, nmR = count(A.arm, s)
    f = lambda x: 'n/a' if x is None else str(x)
    out.append(f's{s}\t{f(nb)}\t{f(na)}\t{f(rb)}\t{f(ra)}')
    for k, v in (('nb', nb), ('na', na), ('rb', rb), ('ra', ra)):
        if v is not None: tot[k] += v
    if rb is None: naR['b'] = True
    if ra is None: naR['a'] = True
out.append(f"計\t{tot['nb']}\t{tot['na']}\t{'n/a' if naR['b'] else tot['rb']}\t{'n/a' if naR['a'] else tot['ra']}")
txt = '\n'.join(out) + '\n'
if A.out: open(A.out, 'wb').write(txt.encode('utf-8'))
print(txt, end='')
