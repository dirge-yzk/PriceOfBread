# (2210) c340lb 紙の台本の 2：新÷旧の能力の比を、本国の州と海外の州に分けて出す（反証の指摘。paper_lb.py の平均は国の中が州の単純平均で、人の少ない海外の州が本国の州と同じ重さで入る）。
# 使い方：python -I -X utf8 paper_lb_home.py <生のフォルダ> <出力>
# 海外の州＝cpop_s に行の在る州（人数もそこから）。本国の人数＝国の計（pop_s の C の行）−海外の和。本国の中は州の単純平均のまま（州ごとの層の人数の表は無い）。
import sys, os, multiprocessing as mp
from collections import defaultdict
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from paper_lb import HAND, YEARS
NAME = {'工場労働者': 1, '農民': 2}
def one(a):
    d, s = a; ys = {str(y) for y in YEARS}; size = {}; ov = {}
    with open(os.path.join(d, f'pop_s{s}.tsv'), encoding='utf-8') as fh:
        h = fh.readline().rstrip('\n').split('\t'); iq, isc, ina, icn, ipk = (h.index(k) for k in ('year', 'scope', 'nation', 'className', 'popK'))
        for ln in fh:
            c = ln.rstrip('\n').split('\t', 12)
            if c[isc] == 'C' and c[iq] in ys and c[icn] in NAME: size[(c[iq], c[ina], c[icn])] = float(c[ipk] or 0)
    with open(os.path.join(d, f'cpop_s{s}.tsv'), encoding='utf-8') as fh:
        h = fh.readline().split('\t'); assert h[:4] == ['quarter', 'year', 'nation', 'region'] and h[6] == 'className' and h[8] == 'popK'
        for ln in fh:
            c = ln.split('\t', 9)
            if c[1] in ys and c[6] in NAME: ov[(c[1], c[2], c[6], c[3])] = float(c[8])   # 年の最後の行が残る
    home = defaultdict(list); acc = defaultdict(lambda: [0.0, 0.0]); away = defaultdict(float)
    with open(os.path.join(d, f'lwk_s{s}.tsv'), encoding='utf-8') as fh:
        fh.readline()
        for ln in fh:
            c = ln.rstrip('\n').split('\t')
            if c[1] not in ys or c[5] not in NAME: continue
            r = float(c[23]) / HAND; k = (c[1], c[2], c[5], c[3])
            if k in ov:
                x = acc[(c[5], c[1], 'O')]; x[0] += ov[k] * r; x[1] += ov[k]; away[k[:3]] += ov[k]
            else: home[k[:3]].append(r)
    for k, v in home.items():
        w = max(0.0, size.get(k, 0.0) - away[k]); x = acc[(k[2], k[0], 'H')]; x[0] += w * sum(v) / len(v); x[1] += w
    return s, dict(acc)
if __name__ == '__main__':
    d, out = sys.argv[1:3]
    with mp.Pool(5) as p: res = p.map(one, [(d, s) for s in range(1, 11)])
    o = ['新÷旧の能力の比（同じ働き手のまま・基線の生・種 1〜10・国の間と海外の州は人数の重み、本国の中は州の単純平均）', '役割\t年\t全体 最小\t全体 平均\t全体 最大\t本国 平均\t海外 平均\t海外の人数の割合']
    for n in NAME:
        for y in YEARS:
            t = []; hs = []; os_ = []; sh = []
            for _, a in res:
                H, O = a.get((n, str(y), 'H'), [0, 0]), a.get((n, str(y), 'O'), [0, 0]); t.append((H[0] + O[0]) / (H[1] + O[1])); sh.append(O[1] / (H[1] + O[1]))
                hs.append(H[0] / H[1])
                if O[1] > 0: os_.append(O[0] / O[1])
            m = lambda v: sum(v) / len(v) if v else float('nan')
            o.append(f'{n}\t{y}\t{min(t):.4f}\t{m(t):.4f}\t{max(t):.4f}\t{m(hs):.4f}\t{m(os_):.4f}\t{m(sh):.4f}')
    open(out, 'wb').write(('\n'.join(o) + '\n').encode('utf-8')); print('\n'.join(o))
