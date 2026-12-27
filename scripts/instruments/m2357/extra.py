# (2357) 反証役が腕の前に求めた足しの読み（全て〈世界の数〉＝記録だけ・門ではない）。読むだけ・エンジンの関数は呼ばない。
#   python -I -X utf8 extra.py <基線 M> <基線 S11> <線 M> <線 S11>
# (甲) 世界の人口（popclose_s・年の終わり）と飢えの死（全ての州・ベンガル 2 州の外・2 州）の 線÷基線 の比。幅＝基線 20 種を 10 対 10 へ 4,000 回割り直した比の両側 5%。幅の外の時だけ〈動いた〉と読む。
#      S11 は種 14 を抜いた比も出す（a11 の種 14 は恒等の線 c369dp の前の木の物）。
# (乙) trstat_s の P 行（12 の財・年 1 回）：前の年と字が同じ行＝〈止まった疑いの行〉の数を、財別・0.1 倍より下／10 倍より上の内訳で。
# (丙) 国営の着工の財ごとの数（鋼・キニーネ・チョコレート・機関車・帆船・線路・ゴムの加工品）と種ごとの和。効きの有無は言わない。
import collections as C, os, random, statistics as st, sys
from concurrent.futures import ProcessPoolExecutor
B2 = ('内陸ベンガル', '中核ベンガル'); PER = ((1784, 1815), (1816, 1849), (1850, 1899), (1900, 1929), (1930, 1949)); YS = (1815, 1849, 1899, 1949)
GOODS = ('鋼', 'キニーネ', 'チョコレート', '機関車', '帆船', '線路', '汽船')


def fl(x):
    try: v = float(x)
    except ValueError: return None
    return v if v == v and abs(v) < 1e300 else None


def one(a):
    k, d, s = a; o = C.Counter(); t = C.Counter(); g = C.Counter()
    with open(f'{d}/popclose_s{s}.tsv', encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\r\n').split('\t'); iq, iy, ir, ip, idd = (h.index(c) for c in ('quarter', 'year', 'region', 'populationK', 'deathsFamineK'))
        for l in f:
            c = l.rstrip('\r\n').split('\t'); y = int(c[iy])
            if y in YS and int(c[iq]) % 4 == 3: o['人口', y] += fl(c[ip]) or 0
            p = next((p for p in PER if p[0] <= y <= p[1]), None)
            if p: v = fl(c[idd]) or 0; o['死 全ての州', p] += v; o['死 2 州' if c[ir] in B2 else '死 2 州の外', p] += v
    pre = {}
    with open(f'{d}/trstat_s{s}.tsv', encoding='utf-8-sig') as f:
        for l in f:
            c = l.rstrip('\r\n').split('\t')
            if c[0] != 'P' or c[17] in ('労働力', '高度労働力'): continue
            p, r = fl(c[18]), fl(c[19])
            if p is None or not r: continue
            x = p / r; same = pre.get(c[17]) == c[18]; pre[c[17]] = c[18]
            z = '参照ちょうど' if abs(x - 1) < 1e-8 else '0.1 倍以下' if x <= 0.1 * (1 + 1e-8) else '10 倍以上' if x >= 10 * (1 - 1e-8) else '内'
            t[c[17], z, '同じ字' if same else '動いた'] += 1
    with open(f'{d}/aib_s{s}.tsv', encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\r\n').split('\t'); i, j = h.index('startedCount'), h.index('startedGoods')
        for l in f:
            c = l.rstrip('\r\n').split('\t'); g['和'] += int(fl(c[i]) or 0)
            for q in c[j].split(';'):
                if ':' in q:
                    a, b = q.rsplit(':', 1); g[a] += int(b)
    return k, s, o, t, g


def main(raw):
    S = (range(1, 11), range(11, 21)); J = [((w, j), raw[2 * i + j], s) for i, w in enumerate(('基', '線')) for j in (0, 1) for s in S[j] if os.path.exists(f'{raw[2*i+j]}/popclose_s{s}.tsv')]
    with ProcessPoolExecutor(5) as ex: X = {(k, s): v for k, s, *v in ex.map(one, J)}
    base = [X[k][0] for k in X if k[0][0] == '基']; rng = random.Random(1)
    print('(甲) 量・時代\t両側 5% の幅\tM 比\tS11 比\tS11 種14抜き\t読み')
    keys = [('人口', y) for y in YS] + [(n, p) for p in PER for n in ('死 全ての州', '死 2 州の外', '死 2 州')]
    for key in keys:
        v = [o[key] for o in base]; m = []
        for _ in range(4000):
            x = v[:]; rng.shuffle(x); a, b = sum(x[:len(x) // 2]), sum(x[len(x) // 2:]); m.append(b / a if a else 9)
        m.sort(); lo, hi = m[int(len(m) * .025)], m[int(len(m) * .975) - 1]; r = []
        for j, drop in ((0, 0), (1, 0), (1, 14)):
            ss = [s for s in S[j] if s != drop and (('基', j), s) in X and (('線', j), s) in X]; a = sum(X[('基', j), s][0][key] for s in ss); b = sum(X[('線', j), s][0][key] for s in ss); r.append(b / a if a else float('nan'))
        out = [not lo <= x <= hi for x in r[:2]]; rd = '2 組とも幅の外・同じ向き＝動いた' if all(out) and (r[0] > 1) == (r[1] > 1) else '片方だけ幅の外' if any(out) else '幅の内'
        print(key[0], key[1] if isinstance(key[1], int) else '%d-%d' % key[1], f'{lo:.4f}〜{hi:.4f}', *(f'{x:.4f}' for x in r), rd, sep='\t')
    for w in '基線':
        for j in (0, 1):
            T = sum((X[k][1] for k in X if k[0] == (w, j)), C.Counter()); G = sum((X[k][2] for k in X if k[0] == (w, j)), C.Counter()); n = sum(k[0] == (w, j) for k in X)
            print(f'(乙) {w} {"M S11".split()[j]}（種 {n}）'); gs = sorted({k[0] for k in T})
            for q in gs: print('   ', q, '・'.join(f'{z} {f} {T[q, z, f]}' for z in ('0.1 倍以下', '参照ちょうど', '内', '10 倍以上') for f in ('同じ字', '動いた') if T[q, z, f]), sep='\t')
            print(f'(丙) {w} {"M S11".split()[j]} 種ごとの和', [X[k][2]['和'] for k in sorted(X) if k[0] == (w, j)], f'平均 {G["和"]/max(1,n):.1f}・', '・'.join(f'{q} {G[q]}' for q in GOODS))


if __name__ == '__main__': main(sys.argv[1:5])
