# (2381) 2 本を合わせた木の世界の側の訳を見る足しの読み（結果を見た後に組んだ・記録だけ）。読むだけ。
#   python -I -X utf8 read_side.py <基線 M> <基線 S11> <線 M> <線 S11>
# nation_s の輸入の額（importsPerClearing・世界の和の四半期の平均）、fiscal_s の軍と海軍の請求×支払い率と国庫の請求の計、名の付いた財の世界の産出（goods_s の列を名で引く）。幅＝基線 20 種の割り直し（両側 5%）。
import collections as C, random, statistics as st, sys
from concurrent.futures import ProcessPoolExecutor
PER = ((1783, 1815), (1816, 1849), (1850, 1899), (1900, 1949)); G = '帆船 汽船 線路 機関車 小銃 大砲 弾薬 鋼 穀物 衣料 石炭 製材 綿花'.split()


def one(a):
    d, s = a; o = C.Counter()
    b = lambda y: next((i for i, (u, v) in enumerate(PER) if u <= y <= v), None)
    def rd(t, cols, f):
        with open(f'{d}/{t}_s{s}.tsv', encoding='utf-8-sig') as h:
            H = h.readline().rstrip('\r\n').split('\t'); I = [H.index(c) for c in cols]
            for l in h:
                x = l.rstrip('\r\n').split('\t'); f([x[i] for i in I])
    def n(x):
        try: v = float(x)
        except ValueError: return 0.0
        return v if v == v and abs(v) < 1e300 else 0.0
    def f1(x):
        p = b(int(x[0]))
        if p is not None: o['輸入', p] += n(x[1]) / max(n(x[2]), 1e-9)
    rd('nation', ('year', 'importsPerClearing', 'priceLevel'), f1)
    def f2(x):
        p = b(int(x[0]))
        if p is not None:
            r = n(x[1]); o['陸軍の払い（請求×支払い率）', p] += n(x[2]) * r; o['海軍の払い（請求×支払い率）', p] += n(x[3]) * r; o['国庫の請求の計', p] += n(x[4]); o['税収の基', p] += n(x[5])
    rd('fiscal', ('year', 'payRateShare', 'claimArmyPerMonth', 'claimNavyPerMonth', 'claimTotalPerMonth', 'revenueBasePerMonth'), f2)
    return o


if __name__ == '__main__':
    S = (range(1, 11), range(11, 21)); J = [(sys.argv[1 + 2 * i + j], s) for i in (0, 1) for j in (0, 1) for s in S[j]]
    with ProcessPoolExecutor(5) as ex: R = list(ex.map(one, J))
    rng = random.Random(1); print('量\t年の帯\t線÷基線 1〜10／11〜20\t束\t幅')
    for k in sorted({x[0] for o in R for x in o}):
        for p, (u, v) in enumerate(PER):
            z = [[o[k, p] for o in R[i * 10:i * 10 + 10]] for i in range(4)]; b = z[0] + z[1]; m = []
            if not sum(b): continue
            for _ in range(4000): x = b[:]; rng.shuffle(x); m.append(sum(x[:10]) / (sum(x[10:]) or 1))
            m.sort(); print(k, f'{u}〜{v}', f'{sum(z[2]) / sum(z[0]):.3f}／{sum(z[3]) / sum(z[1]):.3f}', f'{(sum(z[2]) + sum(z[3])) / sum(b):.3f}', f'{m[100]:.3f}〜{m[3899]:.3f}', sep='\t')
