"""(2246) 合流（波347）：c347lx の止2 を事前登録の字のとおりに出し直す（予言 measurements/m2246_20261224/prediction.txt で M の前に決めた・エンジンと線の読み手は触らない）。
使い方：python -I -X utf8 lx_pool.py <基準の生> <腕の生> <種の頭> <種の尻>
1 止2（狙いの量）：貴族・資本家・商人×5 期の〈左−右−切れた額〉÷手取り の中央を、9 か国×種×年を全部 1 つに集めて取る（右は船の代金と乗組の見込み shipDue も含む＝線 fx/shiplux・列の無い古い生は 0）（事前登録 [7] の字）。線の読み手 read_lx.py は種ごとの中央の 10 種の平均＝隣に並べるだけ。幅は種を引き直した中央の両側 5%。
2 注文÷割り当て（luxOrdered÷allot）の中央と、注文が欲しい額を超えた国×年の数（止めて読む線・止2 は注文の額を見ないため）。
3 輸入の量（nationgood_s の crossImportQty×基準の 10 種の平均の値段・年ごと）＝席の読4 の後ろ半分〈2 つ以上の年で 0.85 倍未満なら止めて読む〉。
4 割り当てが 0 の層×月の割合（popXZeroMonths÷popMonths・階級ごと・3 期）と、清のアヘンの需要の量。5 港の支払い（port_s・日本と清・1845 年から後の和）。"""
import sys, os, math, random, collections
from concurrent.futures import ProcessPoolExecutor
AIM = ('貴族', '資本家', '商人')
P5 = {'1784-92': (1784, 1792), '1796-1820': (1796, 1820), '1824-40': (1824, 1840), '1844-80': (1844, 1880), '1884-1914': (1884, 1914)}
P3 = {'1784-1823': (1784, 1823), '1824-1850': (1824, 1850), '1851-1913': (1851, 1913)}
YG = (1790, 1800, 1830, 1850, 1880, 1913)
def q(x):
    try: v = float(x)
    except ValueError: return 0.0
    return v if math.isfinite(v) else 0.0
def rows(d, t, s, cols):
    with open(f'{d}/{t}_s{s}.tsv', encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\r\n').split('\t'); I = [-1 if c == 'shipDue' and c not in h else h.index(c) for c in cols]   # shipDue の無い古い生は 0
        for l in f:
            v = l.rstrip('\r\n').split('\t'); yield ['0' if i < 0 else v[i] for i in I]
def med(v):
    v = sorted(v); n = len(v); return float('nan') if not n else (v[n // 2] if n % 2 else (v[n // 2 - 1] + v[n // 2]) / 2)
mean = lambda v: sum(v) / len(v) if v else float('nan')
C = ('earned', 'tax', 'portPaid', 'luxOrdered', 'luxPaid', 'cutNegative', 'conGap', 'luxCutByCash', 'allot', 'luxWanted', 'shipDue')
def one(a):
    d, s = a; r = {'st': {}, 'oa': {}, 'over': collections.Counter(), 'n': collections.Counter(), 'x0': collections.defaultdict(lambda: [0.0, 0.0]), 'imp': {}, 'px': {}, 'op': {}, 'port': collections.Counter()}
    if os.path.exists(f'{d}/lux_s{s}.tsv'):
        paid = collections.defaultdict(float)
        for y, n, c, pp in rows(d, 'class', s, ('year', 'nation', 'className', 'paidPerMonth')): paid[y, n, c] += 3 * q(pp)
        L = collections.defaultdict(lambda: [0.0] * len(C))
        for y, n, c, zx, pm, *v in rows(d, 'lux', s, ('year', 'nation', 'className', 'popXZeroMonths', 'popMonths', *C)):
            x = L[y, n, c]
            for i, k in enumerate(v): x[i] += q(k)
            for p, (u, w) in P3.items():
                if u <= int(y) <= w: t = r['x0'][c, p]; t[0] += q(zx); t[1] += q(pm)
        for (y, n, c), v in L.items():
            g = dict(zip(C, v)); e = g['earned']
            if c not in AIM or not e > 0 or (y, n, c) not in paid: continue
            lr = (e - g['tax'] - paid[y, n, c] - g['portPaid'] - (g['luxOrdered'] - g['luxPaid'] - g['cutNegative'] + g['conGap'] + g['shipDue'])) / e - g['luxCutByCash'] / e
            for p, (u, w) in P5.items():
                if u <= int(y) <= w:
                    r['st'].setdefault((c, p), []).append(lr); r['n'][c, p] += 1
                    if g['allot'] > 0: r['oa'].setdefault((c, p), []).append(g['luxOrdered'] / g['allot'])
                    if g['luxOrdered'] > g['luxWanted'] * (1 + 1e-9) + 1e-9: r['over'][c, p] += 1
        r['x0'] = dict(r['x0'])
    else: r['x0'] = {}
    im = collections.defaultdict(float); pv = collections.defaultdict(lambda: [0.0, 0.0])
    for y, n, g, dq, px, cq in rows(d, 'nationgood', s, ('year', 'nation', 'good', 'demandQty', 'priceMeanGold', 'crossImportQty')):
        y = int(y)
        if y not in YG: continue
        im[y, g] += q(cq); x = pv[y, g]; x[0] += q(dq) * q(px); x[1] += q(dq)
        if g == 'アヘン' and n == '清': r['op'][y] = q(dq)
    r['imp'] = dict(im); r['px'] = {k: a / b for k, (a, b) in pv.items() if b > 0}
    if os.path.exists(f'{d}/port_s{s}.tsv'):
        for y, n, a, b in rows(d, 'port', s, ('year', 'nation', 'statePaidMoneyAtQuarterEnd', 'capitalPaidMoneyAtQuarterEnd')):
            if n in ('日本', '清') and int(y) >= 1845: r['port'][n, '国庫'] += q(a); r['port'][n, '民間'] += q(b)
    return r
if __name__ == '__main__':
    B, A, lo, hi = sys.argv[1].rstrip('/'), sys.argv[2].rstrip('/'), int(sys.argv[3]), int(sys.argv[4]); SE = list(range(lo, hi + 1))
    with ProcessPoolExecutor(5) as ex: RB, RA = list(ex.map(one, [(B, s) for s in SE])), list(ex.map(one, [(A, s) for s in SE]))
    print('== 1 止2（登録した形＝9 か国×種×年を 1 つに集めた中央・線 ±0.02・外れたら採らない）')
    if not any(r['st'] for r in RA): print('止2：★表 lux_s が無い＝落ちる（採らない）')
    rng = random.Random(2246); bad = 0
    for c in AIM:
        for p in P5:
            per = [r['st'].get((c, p), []) for r in RA]; v = med([x for l in per for x in l]); ok = abs(v) <= .02; bad += not ok
            bs = sorted(med([x for i in range(len(per)) for x in per[rng.randrange(len(per))]]) for _ in range(400)) if len(per) > 1 else [v]
            print(f"止2 {c} {p}：{v:+.4f}（種の引き直し {bs[int(.025 * len(bs))]:+.4f}〜{bs[min(len(bs) - 1, int(.975 * len(bs)))]:+.4f}・種ごとの中央の平均 {mean([med(l) for l in per if l]):+.4f}・国×年 {sum(map(len, per))}）→ {'通る' if ok else '★採らない'}")
    print(f'止2 の外れ {bad}/15')
    print('== 2 注文÷割り当て の中央・注文が欲しい額を超えた国×年（止めて読む）')
    for c in AIM: print(c, '・'.join(f"{p} {med([x for r in RA for x in r['oa'].get((c, p), [])]):.4f}（超え {sum(r['over'][c, p] for r in RA)}/{sum(r['n'][c, p] for r in RA)}）" for p in P5))
    PX = {}
    for k in {k for r in RB for k in r['px']}: PX[k] = mean([r['px'][k] for r in RB if k in r['px']])
    f = lambda r, y: sum(v * PX.get(k, 0.0) for k, v in r['imp'].items() if k[0] == y); low = 0
    print('== 3 輸入の量（基準の値段で足した・10 種の平均の比）')
    for y in YG:
        b, a = mean([f(r, y) for r in RB]), mean([f(r, y) for r in RA]); x = a / b if b > 0 else float('nan'); low += not x >= .85
        print(f"{y}：{x:.3f} 倍（基準 {b:.4g}→{a:.4g}）")
    print(f"読4 の後ろ半分：0.85 倍未満の年 {low} → {'通る' if low < 2 else '★読む'}")
    print('== 4 割り当てが 0 の層×月の割合')
    for c in sorted({k[0] for r in RA for k in r['x0']}): print(c, '・'.join(f"{p} {100 * sum(r['x0'].get((c, p), [0, 0])[0] for r in RA) / max(1e-9, sum(r['x0'].get((c, p), [0, 0])[1] for r in RA)):.1f}%" for p in P3))
    print('清のアヘンの需要の量（基準→腕の比）', '・'.join(f"{y} {mean([r['op'].get(y, 0) for r in RA]) / max(1e-9, mean([r['op'].get(y, 0) for r in RB])):.2f}" for y in YG))
    print('== 5 日本と清の港の支払い（1845 年から後の和・種ごと）')
    for n in ('日本', '清'):
        for k in ('国庫', '民間'): print(n, k, '基準', ' '.join(f"{r['port'][n, k]:.3g}" for r in RB), '｜腕', ' '.join(f"{r['port'][n, k]:.3g}" for r in RA))
