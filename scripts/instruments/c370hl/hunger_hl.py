# (2354) c370hl 飢えの死を州ごとに分ける読み手（世界の数＝記録だけ・門ではない・腕の前に固定）。
#   python -I -X utf8 hunger_hl.py <基線の M> <基線の S11> <この線の M> <この線の S11>
# 全ての層＝popclose_s の deathsFamineK（千人）・工場労働者＝clsflow_s（国ごと・この表に州の列は無い）。
# 行：全ての州・内陸ベンガル・中核ベンガル・2 州の外。率＝千人・年あたりの死（人口は四半期の終わりの人口の和÷4）。
# 1 国や 1〜2 の州で全体の比が決まる事があるので、比は必ず〈2 州の外〉と並べて読む。S11 は種 14 を抜いた値も出す（種 14 は恒等の線 c369dp だけでも動く）。
import collections as C, os, sys
from concurrent.futures import ProcessPoolExecutor
B2 = ('内陸ベンガル', '中核ベンガル')
PER = ((1784, 1815), (1816, 1849), (1850, 1899), (1900, 1929), (1930, 1949))
per = lambda y: next((p for p in PER if p[0] <= y <= p[1]), None)


def fl(x):
    try:
        v = float(x)
    except ValueError:
        return 0.0
    return v if v == v else 0.0


def rows(path, cols):
    with open(path, encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\r\n').split('\t')
        ix = [h.index(c) for c in cols]
        for l in f:
            c = l.rstrip('\r\n').split('\t')
            yield [c[i] for i in ix]


def one(a):
    k, d, s = a
    o = C.Counter()
    for y, r, dead, pop in rows(f'{d}/popclose_s{s}.tsv', ('year', 'region', 'deathsFamineK', 'populationK')):
        p = per(int(y))
        if p is None:
            continue
        v, q = fl(dead), fl(pop) / 4
        for g in ('全ての州', r if r in B2 else '2 州の外'):
            o['死', g, p] += v
            o['人', g, p] += q
        o['州', r, p] += v
    for y, n, c, dead in rows(f'{d}/clsflow_s{s}.tsv', ('year', 'nation', 'className', 'deathsFamineK')):
        if c == '工場労働者' and (p := per(int(y))):
            o['工', n, p] += fl(dead)
            o['工', '全ての国', p] += fl(dead)
    return k, s, o


def main(raw):
    S = {'M': range(1, 11), 'S11': range(11, 21)}
    J = [((w, g), raw[2 * i + j], s) for i, w in enumerate(('基', '線')) for j, g in enumerate(S) for s in S[g]]
    J = [x for x in J if os.path.exists(f'{x[1]}/popclose_s{x[2]}.tsv')]
    with ProcessPoolExecutor(6) as ex:
        X = {(k, s): o for k, s, o in ex.map(one, J)}
    rat = lambda a, b: f'{b / a:.3f}' if a > 0 else '—'
    for g, ss in (('M', list(S['M'])), ('S11', list(S['S11'])), ('S11 種14抜き', [s for s in S['S11'] if s != 14])):
        t = g.split()[0]
        ss = [s for s in ss if (('基', t), s) in X and (('線', t), s) in X]
        if not ss:
            sys.exit('対になる種が無い：' + g)
        A = lambda w, key: [X[(w, t), s][key] for s in ss]
        print(f'== {g}（種 {len(ss)}）　行・時代・死の平均 千人 基→線・比・率（千人年あたり）基→線・増えた種')
        for p in PER:
            for r in ('全ての州', '2 州の外') + B2:
                a, b = A('基', ('死', r, p)), A('線', ('死', r, p))
                pa, pb = sum(A('基', ('人', r, p))), sum(A('線', ('人', r, p)))
                print(r, f'{p[0]}-{p[1]}', f'{sum(a) / len(ss):.1f}', f'{sum(b) / len(ss):.1f}', rat(sum(a), sum(b)), f'{1000 * sum(a) / pa if pa else 0:.4f}', f'{1000 * sum(b) / pb if pb else 0:.4f}', f'{sum(y > x for x, y in zip(a, b))}/{len(ss)}', sep='\t')
        for p in PER:
            for kind, name in (('州', '動きの大きい州 6'), ('工', '工場労働者・動きの大きい国 4')):
                keys = {k[1] for w in '基線' for s in ss for k in X[(w, t), s] if k[0] == kind and k[2] == p}
                l = sorted(((sum(A('線', (kind, r, p))) - sum(A('基', (kind, r, p)))) / len(ss), r) for r in keys if r != '全ての国')
                top = sorted(l, key=lambda x: -abs(x[0]))[:6 if kind == '州' else 4]
                tot = (f"全ての国 {sum(A('基', ('工', '全ての国', p))) / len(ss):.1f}→{sum(A('線', ('工', '全ての国', p))) / len(ss):.1f}・" if kind == '工' else '')
                print(f'{p[0]}-{p[1]} {name}（千人・差）：' + tot + ' '.join(f'{r}{d:+.1f}' for d, r in top))


if __name__ == '__main__':
    main(sys.argv[1:5])
