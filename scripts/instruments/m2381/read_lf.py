# (2381) 線 lf（(2378)・船の容量は海の荷だけを縛る）の世界の数（全て記録だけ・門でない）。読むだけ。
#   python -I -X utf8 read_lf.py <基線 M> <基線 S11> <線 M> <線 S11>
# (甲) capskip_s（線だけ）：突き合わせの列が相対 1e-9 を超えた 国×四半期の数・海から陸へ替えた荷・海で通らなかった荷。
# (乙) 船と線路の目標（trnation_s・年の終わり・世界の和）：基線の船の目標＝oldRuleShipTargetIndex×targetNewOverOldShare（＝計器の今の目標）・線＝shipTargetIndex。船の充足＝shipCapacityEnd÷目標。
# (丙) 機関車の必要性（disc_s の T 行・1790 年と 1830 年の 4 四半期の平均・発見の後は行が無い・種の中央）と、世界で最初の機関車の年（E 行）。
# (丁) 凍る港の 5 州の律速率と取扱高（port_s・四半期ごと）・凍る港を持つ 3 国の船の目標は年 1 回の表しか無い＝冬と夏は region_s を読まず port_s の潜在量（tradePotentialWeight）で並べる。
import collections as C, statistics as st, sys
from concurrent.futures import ProcessPoolExecutor
Y = (1790, 1820, 1840, 1880, 1913, 1949); PER = ((1783, 1815), (1816, 1849), (1850, 1899), (1900, 1949)); N9 = 'イギリス フランス オーストリア プロイセン ロシア オスマン 日本 アメリカ 清'.split()
PORTS = 'サンクトペテルブルク ストックホルム リガ ケーニヒスベルク ダンツィヒ'.split()
ERR = ('seaCapOverMaxShare', 'seaLeftErrMaxShare', 'landPotErrMaxShare', 'landHaulErrMaxShare', 'seaPotShortMaxShare'); W = ('seaWeight', 'landWeight', 'seaToLandWeight', 'seaCutSellerWeight', 'seaCutBuyerWeight', 'seaDealsNoRoom', 'landDealsSeaZero', 'seaCapPerMonth')


def fl(x):
    try: v = float(x)
    except ValueError: return 0.0
    return v if v == v and abs(v) < 1e300 else 0.0


def rows(p, cols):
    with open(p, encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\r\n').split('\t'); I = [h.index(c) if c in h else -1 for c in cols]
        for l in f:
            t = l.rstrip('\r\n').split('\t'); yield [t[i] if 0 <= i < len(t) else '' for i in I]


def one(a):
    d, s, arm = a; o = C.Counter(); nan = C.Counter(); mx = C.Counter()
    if arm:
        for y, *v in rows(f'{d}/capskip_s{s}.tsv', ('year',) + ERR + W):
            p = next((i for i, (u, w) in enumerate(PER) if u <= int(y) <= w), None)
            if p is None: continue
            o['行', p] += 1
            for k, x in zip(ERR, v[:5]):
                try: e = float(x)
                except ValueError: e = float('nan')
                nan[k] += e != e; o['超', k, p] += e > 1e-9
                if e == e: mx[k] = max(mx[k], e)
            for k, x in zip(W, v[5:]): o[k, p] += fl(x)
    for y, n, a1, a2, a3, r, h, c in rows(f'{d}/trnation_s{s}.tsv', ('year', 'nation', 'shipTargetIndex', 'oldRuleShipTargetIndex', 'targetNewOverOldShare', 'railTargetIndex', 'landHaulKmIndex', 'shipCapacityEnd')):
        if int(y) not in Y: continue
        v = fl(a1) if arm else fl(a2) * fl(a3)
        for k in ('世界',) + ((n,) if n in N9 or n == 'スウェーデン' else ()):
            o['船標', k, int(y)] += v; o['線標', k, int(y)] += fl(r); o['船', k, int(y)] += fl(c); o['運', k, int(y)] += fl(h)
    first = 9999.0
    for k, q, y, n, r, nd in rows(f'{d}/disc_s{s}.tsv', ('kind', 'quarter', 'year', 'nation', 'row', 'needTerm')):
        if r != '機関車': continue
        if k == 'E': first = min(first, 1783 + int(q) / 4)
        elif k == 'T' and y in ('1790', '1830') and n in N9: o['需', n, y] += fl(nd); o['需n', n, y] += 1
    o['初'] = first
    for q, y, r, th, pot, thr in rows(f'{d}/port_s{s}.tsv', ('quarter', 'year', 'region', 'tradeThrottleIndex', 'tradePotentialWeight', 'portThroughput')):
        if r in PORTS:
            p = 0 if int(y) < 1840 else 1; k = (r, p, int(q) % 4); o['律', k] += fl(th); o['潜', k] += fl(pot); o['扱', k] += fl(thr); o['港n', k] += 1
    return o, nan, mx


if __name__ == '__main__':
    S = (range(1, 11), range(11, 21)); J = [(sys.argv[1 + 2 * i + j], s, i) for i in (0, 1) for j in (0, 1) for s in S[j]]
    with ProcessPoolExecutor(5) as ex: R = list(ex.map(one, J))
    g = lambda i, j: R[(2 * i + j) * 10:(2 * i + j) * 10 + 10]; dv = lambda a, b: a / b if b else float('nan'); A = g(1, 0) + g(1, 1)
    print('(甲) 突き合わせの列\t相対 1e-9 を超えた国×四半期（年の帯ごと）\t最大\t非数')
    for k in ERR: print(k, ' '.join(f'{sum(o["超", k, p] for o, _, _ in A):.0f}/{sum(o["行", p] for o, _, _ in A):.0f}' for p in range(4)), f'{max(m[k] for _, _, m in A):.3g}', sum(n[k] for _, n, _ in A), sep='\t')
    print('年の帯\t陸の荷÷(海＋陸)\t海から陸へ替えた荷÷陸の荷\t売り手の側で海で通らなかった荷÷海の荷\t買い手の側\tseaDealsNoRoom の和\t海の残りの無い時の陸の成約　（種 1〜10／11〜20。通らなかった荷は四半期の最初の清算だけ・海の荷は全ての清算）')
    for p, (u, v) in enumerate(PER):
        z = [[{k: sum(o[k, p] for o, _, _ in g(1, j)) for k in W}][0] for j in (0, 1)]
        print(f'{u}〜{v}', *('／'.join(f(x) for x in z) for f in (lambda x: f"{dv(x['landWeight'], x['landWeight'] + x['seaWeight']):.3f}", lambda x: f"{dv(x['seaToLandWeight'], x['landWeight']):.3f}", lambda x: f"{dv(x['seaCutSellerWeight'], x['seaWeight']):.3f}", lambda x: f"{dv(x['seaCutBuyerWeight'], x['seaWeight']):.3f}", lambda x: f"{x['seaDealsNoRoom']:.0f}", lambda x: f"{x['landDealsSeaZero']:.0f}")), sep='\t')
    m = lambda i, j, k: st.mean(o[k] for o, _, _ in g(i, j))
    print('(乙) 国\t年\t船の目標 線÷基線（1〜10／11〜20）\t線路の目標 線÷基線\t船の容量 線÷基線\t船の充足 基線→線（束）\t陸の脚 km（線）')
    for n in ['世界', '清'] + N9[:-1] + ['スウェーデン']:
        for y in Y:
            r = lambda k: '／'.join(f'{dv(m(1, j, (k, n, y)), m(0, j, (k, n, y))):.3f}' for j in (0, 1)); b = lambda i, k: m(i, 0, (k, n, y)) + m(i, 1, (k, n, y))
            print(n, y, r('船標'), r('線標'), r('船'), f"{dv(b(0, '船'), b(0, '船標')):.2f}→{dv(b(1, '船'), b(1, '船標')):.2f}", f"{dv(b(1, '運'), b(1, '線標')):.0f}", sep='\t')
    print('(丙) 国\t機関車の必要性の項 1790 年 基線→線\t1830 年 基線→線（種の中央・1〜10／11〜20）')
    md = lambda i, j, n, y: st.median([dv(o['需', n, y], o['需n', n, y]) for o, _, _ in g(i, j) if o['需n', n, y]] or [float('nan')])
    for n in N9: print(n, *('／'.join(f'{md(0, j, n, y):.1f}→{md(1, j, n, y):.1f}' for j in (0, 1)) for y in ('1790', '1830')), sep='\t')
    for i, t in ((0, '基線'), (1, '線')): print(f'世界で最初の機関車（{t}）', ' '.join(f'{o["初"]:.2f}' for j in (0, 1) for o, _, _ in g(i, j)), sep='\t')
    print('(丁) 港の州\t時代\t四半期（0＝1〜3 月）\t律速率 基線→線\t海の潜在量 線÷基線（基線は陸の荷を含む）\t取扱高 線÷基線（1〜10／11〜20）')
    for r in PORTS:
        for p in (0, 1):
            for q in range(4):
                k = (r, p, q); t = lambda i, x: sum(o[x, k] for j in (0, 1) for o, _, _ in g(i, j)); u = lambda i, j: dv(sum(o['扱', k] for o, _, _ in g(i, j)), sum(o['港n', k] for o, _, _ in g(i, j)))
                print(r, ('〜1839', '1840〜')[p], q, f"{dv(t(0, '律'), t(0, '港n')):.3f}→{dv(t(1, '律'), t(1, '港n')):.3f}", f"{dv(dv(t(1, '潜'), t(1, '港n')), dv(t(0, '潜'), t(0, '港n'))):.3f}", '／'.join(f'{dv(u(1, j), u(0, j)):.3f}' for j in (0, 1)), sep='\t')
