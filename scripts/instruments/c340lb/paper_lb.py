# (2210) c340lb 紙の台本：労働の基準を世界の定数にした時の能力の動きを、着手前の生から出す（試合を回さない）。
# 使い方：python -I -X utf8 paper_lb.py <生のフォルダ> <出力>
# 読む表は lwk_s（年の終わりの行）と pop_s（国×階級の人数＝重み）だけ。新しい基準は人口の割合の表から手で足す（エンジンを呼ばない）。
import sys, os, multiprocessing as mp
from collections import defaultdict

# 11 層の標準の人口（AgeLayout.Bands11 の割合・男女半々）
LOW = [0, 1, 6, 11, 16, 21, 31, 41, 51, 61, 71]
WID = [1, 5, 5, 5, 5, 10, 10, 10, 10, 10, None]
PYR = [0.0300, 0.1317, 0.1150, 0.1005, 0.0903, 0.1568, 0.1273, 0.1025, 0.0770, 0.0474, 0.0215]
PART, OLD = 0.4, 0.75   # 女の参加・老いの割引

def ov(b, lo, hi):
    if WID[b] is None: return 1.0 if hi is None else 0.0
    h = LOW[b] + WID[b] if hi is None else min(hi, LOW[b] + WID[b])
    d = h - max(lo, LOW[b])
    return d / WID[b] if d > 0 else 0.0

def share(fem, lo, hi):   # (男, 女)。fem＝21 歳以上の女の割合（None なら半々）
    m = f = 0.0
    for b, p in enumerate(PYR):
        w = ov(b, lo, hi); x = 0.5 if fem is None or b < 5 else fem
        m += w * p * (1 - x); f += w * p * x
    return m, f

def base(fem, wf, wc=0.0, clr=0.0):
    m, f = share(fem, 15, 65); om, of = share(fem, 65, None); cm, cf = share(fem, 10, 15)
    return m + f * PART * wf + OLD * (om + of * PART * wf) + (cm + cf) * wc * clr

HAND, ENG, ENGHALF = base(None, 0.6), base(0.02, 1.0), base(None, 1.0)
YEARS = (1784, 1800, 1850, 1900, 1950)

def one(a):
    d, s = a
    size = {}
    with open(os.path.join(d, f'pop_s{s}.tsv'), encoding='utf-8') as fh:
        h = fh.readline().rstrip('\n').split('\t')
        iq, isc, ina, icn, ipk = (h.index(k) for k in ('year', 'scope', 'nation', 'className', 'popK'))
        for ln in fh:
            c = ln.rstrip('\n').split('\t', 12)
            if c[isc] == 'C': size[(c[iq], c[ina], c[icn])] = float(c[ipk] or 0)
    hist = defaultdict(lambda: defaultdict(int)); yr = defaultdict(lambda: defaultdict(list)); wt = {}; tiny = 0
    with open(os.path.join(d, f'lwk_s{s}.tsv'), encoding='utf-8') as fh:
        h = fh.readline().rstrip('\n').split('\t')
        for ln in fh:
            c = ln.rstrip('\n').split('\t'); role = int(c[6]); i = c[23]
            hist[role][i] += 1
            if float(i) < 0.01: tiny += 1
            y = int(c[1])
            if y in YEARS and role in (1, 2, 4):
                yr[(role, y)][c[2]].append(float(i) / (ENG if role == 4 else HAND)); wt[(role, y, c[2])] = size.get((c[1], c[2], c[5]), 0.0)
    cell = {}
    for (role, y), by in yr.items():
        n = sum(wt[(role, y, k)] for k in by)
        cell[(role, y)] = (sum(wt[(role, y, k)] * sum(v) / len(v) for k, v in by.items()) / n if n > 0 else float('nan'), [x for v in by.values() for x in v])
    return s, {r: dict(x) for r, x in hist.items()}, cell, tiny

if __name__ == '__main__':
    d, out = sys.argv[1], sys.argv[2]
    seeds = [s for s in range(1, 11) if os.path.exists(os.path.join(d, f'lwk_s{s}.tsv'))]
    with mp.Pool(5) as p: res = p.map(one, [(d, s) for s in seeds])
    o = []
    o.append(f'紙の基準（11 層）\t手作業 {HAND:.10f}\t技師（大人の女 2%） {ENG:.10f}\t技師を男女半々にした形 {ENGHALF:.10f}\t比 {ENG/ENGHALF:.4f}')
    o.append(f'手の盤\t子の労働 1 の比 {base(None,0.6,0.35,1.0)/HAND:.6f}\t女の重み 1 の基準の比 {ENGHALF/HAND:.4f}\t技師÷手作業 {ENG/HAND:.4f}')
    o.append('役割\t行\t違う値の数\t最小\tp10\t中央\tp90\t最大\t最小÷基準\t中央÷基準\t最大÷基準')
    tot = defaultdict(lambda: defaultdict(int))
    for _, h, _, _ in res:
        for r, x in h.items():
            for k, n in x.items(): tot[r][k] += n
    for r in sorted(tot):
        v = sorted((float(k), n) for k, n in tot[r].items()); N = sum(n for _, n in v)
        def q(p):
            c = 0
            for x, n in v:
                c += n
                if c >= p * N: return x
        B = ENG if r == 4 else HAND
        o.append(f'{r}\t{N}\t{len(v)}\t{v[0][0]:.6f}\t{q(.1):.6f}\t{q(.5):.6f}\t{q(.9):.6f}\t{v[-1][0]:.6f}\t{v[0][0]/B:.4f}\t{q(.5)/B:.4f}\t{v[-1][0]/B:.4f}')
    o.append('0.01 未満を覚えた行\t' + str(sum(t for *_, t in res)))
    o.append('能力の比（新÷旧・同じ働き手のまま）：人数で重みを付けた国の平均\t年\t種ごと\t平均\t行の最小\t行の中央\t行の最大')
    nm = {1: '工場労働者', 2: '農民', 4: '技師'}
    for r in (1, 2, 4):
        for y in YEARS:
            cs = [c[(r, y)] for _, _, c, _ in res if (r, y) in c]
            if not cs: continue
            al = sorted(x for _, l in cs for x in l)
            o.append(f'{nm[r]}\t{y}\t' + '・'.join(f'{m:.4f}' for m, _ in cs) + f'\t{sum(m for m, _ in cs)/len(cs):.4f}\t{al[0]:.4f}\t{al[len(al)//2]:.4f}\t{al[-1]:.4f}')
    open(out, 'wb').write(('\n'.join(o) + '\n').encode('utf-8'))
    print('\n'.join(o))
