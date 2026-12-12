# (1823) c245tb 紙の台本：売買方針〈高く買う〉〈安く売る〉の SimCore の効きを消した線の、事前登録の 5 つの量を基線の生と腕の生で同じ数え方で並べる（記録だけ・門にしない）。
#   使い方: python -I -X utf8 read_tb.py base=<基線の生> arm=<腕の生> sb=<種の起点 1 か 11> [bcost=<基線の .cost>] [acost=<腕の .cost>]
#   ① 越境の輸入の額＝nation_s の importsPerClearing の和（国×四半期の全行）
#   ② T1 の成約の数＝t1buy_s の u1Deals と dealsX の和
#   ③ .cost の〈清算：着値の充填〉と〈清算：着値の下界を評価した売り手〉の件数（1 試合の平均）
#   ④ 請求の見込みの売買方針の項＝fiscal_s の claimTradePolicyPerMonth の和（負の関税の輸出補助を含む）と、国庫の Subsidy の区分の和＝treasledger_s の item=Subsidy の value の和（他の補助を含む）
#   ⑤ sf_s の dearGoodCount と cheapGoodCount の国×四半期の平均（腕で列が無ければ〈列なし〉）
#   エンジンの関数を呼ばない・表を自分で読む。
import csv, os, sys

args = dict(a.split('=', 1) for a in sys.argv[1:])
BASE, ARM, SB = args['base'], args['arm'], int(args.get('sb', '1'))
SEEDS = range(SB, SB + 10)
csv.field_size_limit(1 << 30)


def fl(x):
    try:
        v = float(x)
        return v if v == v else 0.0
    except Exception:
        return 0.0


def col_sum(d, table, s, cols, where=None):
    p = os.path.join(d, f'{table}{s}.tsv')
    if not os.path.exists(p):
        return None
    with open(p, encoding='utf-8', newline='') as f:
        r = csv.reader(f, delimiter='\t')
        h = next(r)
        idx = {c: (h.index(c) if c in h else -1) for c in cols}
        wi = h.index(where[0]) if where else -1
        out = {c: 0.0 for c in cols}; n = 0
        for row in r:
            if len(row) < len(h):
                continue
            if where and row[wi] != where[1]:
                continue
            n += 1
            for c in cols:
                if idx[c] >= 0:
                    out[c] += fl(row[idx[c]])
                else:
                    out[c] = None
        out['_n'] = n
        return out


def cost(p):
    if not p or not os.path.exists(p):
        return {}
    o = {}
    with open(p, encoding='utf-8') as f:
        for line in f:
            t = line.strip().split('\t')
            if len(t) >= 2 and (t[0].startswith('清算：着値の充填') or t[0].startswith('清算：着値の下界を評価した売り手')):
                o['fill' if '充填' in t[0] else 'lb'] = float(t[1])
    return o


def per_side(d):
    rows = []
    for s in SEEDS:
        a = col_sum(d, 'nation_s', s, ['importsPerClearing'])
        b = col_sum(d, 't1buy_s', s, ['u1Deals', 'dealsX'])
        c = col_sum(d, 'fiscal_s', s, ['claimTradePolicyPerMonth'])
        e = col_sum(d, 'treasledger_s', s, ['value'], where=('item', 'Subsidy'))
        f = col_sum(d, 'sf_s', s, ['dearGoodCount', 'cheapGoodCount'])
        def g(x, k):
            return None if x is None or x.get(k) is None else x[k]
        dear = None if f is None or f.get('dearGoodCount') is None or f['_n'] == 0 else f['dearGoodCount'] / f['_n']
        cheap = None if f is None or f.get('cheapGoodCount') is None or f['_n'] == 0 else f['cheapGoodCount'] / f['_n']
        rows.append((s, g(a, 'importsPerClearing'), g(b, 'u1Deals'), g(b, 'dealsX'), g(c, 'claimTradePolicyPerMonth'), g(e, 'value'), dear, cheap))
    return rows


def fmt(v):
    return '欠け' if v is None else (f'{v:.6g}')


names = ['①輸入額', '②u1Deals', '②dealsX', '④請求TradePolicy', '④国庫Subsidy', '⑤dear/国四半期', '⑤cheap/国四半期']
B, A = per_side(BASE), per_side(ARM)
print(f'base={BASE} arm={ARM} 種 {SB}..{SB + 9}')
print('種\t' + '\t'.join(f'{n}_基\t{n}_腕\t{n}_比' for n in names))
tot = [[0.0, 0.0, 0, 0] for _ in names]
for rb, ra in zip(B, A):
    cells = [str(rb[0])]
    for i in range(len(names)):
        vb, va = rb[i + 1], ra[i + 1]
        ratio = (va / vb) if (vb not in (None, 0.0) and va is not None) else None
        cells += [fmt(vb), fmt(va), fmt(ratio)]
        if vb is not None: tot[i][0] += vb; tot[i][2] += 1
        if va is not None: tot[i][1] += va; tot[i][3] += 1
    print('\t'.join(cells))
print('合計（種の和・⑤は種の平均の和）')
for i, n in enumerate(names):
    vb, va, nb, na = tot[i]
    r = va / vb if nb and na and vb else None
    print(f'{n}\t基 {fmt(vb if nb else None)}（{nb} 種）\t腕 {fmt(va if na else None)}（{na} 種）\t腕÷基 {fmt(r)}')
cb, ca = cost(args.get('bcost')), cost(args.get('acost'))
for k, n in (('fill', '③着値の充填'), ('lb', '③下界の評価')):
    vb, va = cb.get(k), ca.get(k)
    print(f'{n}\t基 {fmt(vb)}\t腕 {fmt(va)}\t腕÷基 {fmt(va / vb if vb and va else None)}')
