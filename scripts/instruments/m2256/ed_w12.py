"""(2256) c349ed (2252) の世界の門 W1（動員÷人口の比の中央 1791・1800・1820 年）と W2（立憲王政の国の数の差 1810・1820・1830 年）だけを、種 1〜20 をまとめて 1 回読む。
式・幅・母集合は D:/PoB_work/spare_1205/root1224_arms13_eduin_work/arms13_eduin_read.py の 1 節・2 節・6 節の写し（年 1850 と 1913 の行・経済・識字を読まない形）。1830 年の行までしか使わない＝腕がそこを越えていれば走りの終わりを待たずに同じ値になる。
使い方：python -I -X utf8 ed_w12.py <基準の置き場> <腕の M の生> <腕の S11 の生> [種の列]   種 1〜10 は M・11〜20 は S11 から読む。種ごとに読めた最後の四半期を先に出し、191（1831 年）に届かない種が在れば値を出さずに終わる。"""
import collections, math, statistics as st, sys
B, M, S = sys.argv[1:4]; SS = [int(x) for x in sys.argv[4].split(',')] if len(sys.argv) > 4 else list(range(1, 21))
PUB = 'イギリス アメリカ プロイセン ネーデルラント ザクセン'.split(); QEND = 191
def rows(p, cols):
    with open(p, encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\n').split('\t'); ix = [h.index(c) for c in cols]
        for l in f:
            if not l.endswith('\n'): break   # 書きかけの行
            x = l.rstrip('\n').split('\t')
            if len(x) == len(h): yield [x[i] for i in ix]
def load(dirs):
    R = dict(mob={}, pop={}, pol=collections.defaultdict(list), start=set(), last={})
    for s in SS:
        d = dirs(s); lq = [0, 0]
        for q, y, n, c, m in rows(f'{d}/crownpc_s{s}.tsv', ('quarter', 'year', 'nation', 'polityCode', 'mobilizationIndex')):
            q, y = int(q), int(y); lq[0] = max(lq[0], q)
            if q == 0 and c in '012': R['start'].add(n)
            if q % 4 == 3 and y in (1791, 1800, 1820): R['mob'][s, y, n] = float(m)
            if q % 4 == 2 and y in (1810, 1820, 1830): R['pol'][s, y].append((n, int(c)))
        for q, y, n, p in rows(f'{d}/nation_s{s}.tsv', ('quarter', 'year', 'nation', 'totalPopulationK')):
            q, y = int(q), int(y); lq[1] = max(lq[1], q)
            if q % 4 == 3 and y in (1791, 1800, 1820): R['pop'][s, y, n] = float(p)
        R['last'][s] = min(lq)
    return R
a = load(lambda s: M if s <= 10 else S)
print('腕の最後の四半期', a['last'])
if min(a['last'].values()) < QEND: print('まだ：', [s for s in SS if a['last'][s] < QEND]); sys.exit(3)
b = load(lambda s: B)
med = lambda v: st.median(v) if v else math.nan
def mark(v, lo, hi, nm): print(('○ ' if lo <= v <= hi else '★ ') + f'{nm} {v:+.3f}（{lo}〜{hi}）')
for y, lo, hi in ((1791, .38, .56), (1800, .66, .82), (1820, .88, .98)):
    r = []
    for n in sorted(b['start'] - set(PUB)):
        v = [med([R['mob'][s, y, n] / R['pop'][s, y, n] for s in SS if (s, y, n) in R['mob'] and R['pop'].get((s, y, n), 0) > 0]) for R in (b, a)]
        if v[0] > 0 and v[1] == v[1]: r.append(v[1] / v[0])
    mark(med(r), lo, hi, f'W1 {y} 年の比（国 {len(r)}）')
for y, lo, hi in ((1810, -5.0, -2.0), (1820, -5.0, -1.5), (1830, -3.5, -.5)):
    cb, ca = [[sum(1 for n, c in R['pol'][s, y] if c == 3) for s in SS] for R in (b, a)]; d = [x - z for x, z in zip(ca, cb)]
    print(f'   {y} 基線 {cb} 腕 {ca}'); mark(st.mean(d), lo, hi, f'W2 {y} 年の差（平均 {st.mean(cb):.2f}→{st.mean(ca):.2f}・標準誤差 {st.stdev(d)/math.sqrt(len(d)):.2f}）')
