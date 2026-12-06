# (1672) c200pl：州の物価 Region.PriceLevel の写しの遅れを数える紙の台本（記録・採否に使わない）。
# 使い方：python -I -X utf8 plwin.py <生のフォルダ> <種,種,...> [<腕のフォルダ> <種の起点の差>]
#   生のフォルダの cearn_s<種>.tsv（列 regionPriceLevel＝計器の時点の州の写し）と nation_s<種>.tsv（列 priceLevel＝同じ四半期の国の物価）を読む。
#   腕のフォルダを渡すと、同じ数え方で腕の生も数えて並べる（合流が M と S11 にそのまま掛ける）。
# 数える量（州×四半期・popK>0 の行）：
#   minority＝国×四半期で多数と違う州の行（(1671) の rpspread.py と同じ定義）
#   lagAll＝州の写しが同じ四半期の国の物価と違う行（窓 (a)＋(b)）
#   lagMoved＝そのうち前の四半期に別の国の州だった行（窓 (a)＝持ち主が替わった州）
#   lagSame＝そのうち前の四半期も同じ国の州だった行（窓 (b)＝締めで UpdatePriceLevel を通った後の段）
#   lagNew＝前の四半期に行が無い州（植民・建国の直後）
#   pq＝国×四半期の数・pqMoved＝その四半期に国の物価が前の四半期から動いた数（窓 (b) の口が古い値を読む国×四半期）
# 旧の木（2bf1afb28）では lagSame≈pqMoved の州の和、minority≈(1671) の 994。形 B の後は lagAll＝0・minority＝0 の見込み。
import sys, collections

def readtsv(p):
    L = open(p, 'rb').read().decode('utf-8').splitlines()
    h = L[0].split('\t'); ix = {n: i for i, n in enumerate(h)}
    return ix, [l.split('\t') for l in L[1:] if l]

def count(d, sd):
    ixn, nrows = readtsv(f'{d}/nation_s{sd}.tsv')
    natp = {}
    for a in nrows: natp[(a[ixn['quarter']], a[ixn['nation']])] = float(a[ixn['priceLevel']])
    ix, rows = readtsv(f'{d}/cearn_s{sd}.tsv')
    byq = collections.defaultdict(lambda: collections.defaultdict(list))
    for a in rows: byq[a[ix['quarter']]][a[ix['nation']]].append(a)
    c = collections.Counter(); prev = {}; prevP = {}
    for qk in sorted(byq, key=int):
        cur = {}
        for n, g in byq[qk].items():
            for a in g: cur[a[ix['region']]] = n
            g2 = [a for a in g if float(a[ix['popK']]) > 0]
            P = natp.get((qk, n))
            c['pq'] += 1
            if P is not None and (n in prevP) and prevP[n] != P: c['pqMoved'] += 1
            if P is not None: prevP[n] = P
            for a in g2:
                c['rows'] += 1
                if P is None: c['noNation'] += 1; continue
                v = float(a[ix['regionPriceLevel']])
                if v != P:
                    c['lagAll'] += 1; po = prev.get(a[ix['region']])
                    if po is None: c['lagNew'] += 1
                    elif po != n: c['lagMoved'] += 1
                    else: c['lagSame'] += 1
            if len(g2) < 2: continue
            vals = collections.Counter(a[ix['regionPriceLevel']] for a in g2)
            if len(vals) > 1:
                maj = vals.most_common(1)[0][0]
                for a in g2:
                    if a[ix['regionPriceLevel']] != maj:
                        c['minority'] += 1; po = prev.get(a[ix['region']])
                        if po is not None and po != n: c['minorityMoved'] += 1
        prev = cur
    return c

KEYS = ['rows', 'minority', 'minorityMoved', 'lagAll', 'lagMoved', 'lagSame', 'lagNew', 'pq', 'pqMoved', 'noNation']

def table(label, d, seeds):
    print(f'== {label}: {d}')
    print('seed\t' + '\t'.join(KEYS))
    tot = collections.Counter()
    for sd in seeds:
        c = count(d, sd); tot += c
        print(f'{sd}\t' + '\t'.join(str(c[k]) for k in KEYS), flush=True)
    print('SUM\t' + '\t'.join(str(tot[k]) for k in KEYS))
    return tot

if __name__ == '__main__':
    base = sys.argv[1]; seeds = [int(x) for x in sys.argv[2].split(',')]
    tb = table('base', base, seeds)
    if len(sys.argv) > 3:
        arm = sys.argv[3]; off = int(sys.argv[4]) if len(sys.argv) > 4 else 0
        ta = table('arm', arm, [s + off for s in seeds])
        print(f'GATE-RECORD\tminority base={tb["minority"]} arm={ta["minority"]}\tlagAll base={tb["lagAll"]} arm={ta["lagAll"]}\t(予言：腕は 0)')
