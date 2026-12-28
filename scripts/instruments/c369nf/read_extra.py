# (2350) c369nf：設計 §4 の〈予言 9 本〉〈半分を割った州の検定〉〈必ず書く記録の行〉を並べる。使い方：python -I -X utf8 read_extra.py food <fold_nf.py の出力>（read_nf.py の後に回す・式と物差しは read_nf.py の関数）
#   止める線の判じは read_nf.py の物。ここで〈止めて読む〉になるのは、半分を割った州の検定（20 種の和・片側・種ごとの差の符号の入れ替え 2 万回・5% 未満）だけ＝採否には使わない。終了コード：0＝鳴らない・3＝止めて読む・2＝読めない。
import collections as C, os, random, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); import read_nf as R
PRE = ((.80, 1.00), (.95, 1.06), (.75, 1.05), (.80, 1.10), (.75, 1.10), (.60, .80), (1.05, 1.35), (.99, 1.03), (.98, 1.03))   # 設計 §4 の 9 本の予言（事前登録 [6]）
T, _H = R.load(R.a_out(), ('base', 'food')); gm, pair, cell = R.gm, R.pair, R.cell
if R.WHY: sys.exit(2)
print('\n== 9 本の予言（事前登録 [6]）'); miss = 0
for L, p in zip(R.LINES, PRE):
    for gn, S in R.GP:
        r = pair(T, 'food', L[1], S); m = gm(r); bad = not p[0] <= m <= p[1]; miss += bad; print(f'  {L[0]} 種{gn}：{m:.3f} 倍　予言 {p[0]}〜{p[1]}{"＝外れ" if bad else ""}（線 {L[3]}）')
print(f'  外れ {miss}/18')
print('\n== 飢えの率 年%（世界・種の中央 base→腕・同じ種の比の幾何平均＝人数の分×率の分・人数は 1 種あたり 千人の中央）')
for c in ('工場労働者', '商人', '資本家', '職人'):
    for p in R.PER:
        for gn, S in R.GP:
            d, n = R.fam(p, '世界', [c]), R.fam(p, '世界', [c], 'personYearsK'); q = R.div(d, n); g = [s for s in S if pair(T, 'food', d, [s])]; r = pair(T, 'food', q, g)
            print(f'  {c} {p} 種{gn}：{R.mid(T, "base", q, S, 100):.4f}→{R.mid(T, "food", q, S, 100):.4f}・率 {gm(r):.3f} 倍（増えた種 {sum(x > 1 for x in r)}/{len(r)}）・人数 {gm(pair(T, "food", n, g)):.3f} 倍・死 {R.mid(T, "base", d, S):,.1f}→{R.mid(T, "food", d, S):,.1f}')
print('\n== 人口が頂点の半分を割って終わった州'); D = [cell(T, 'food', 'close', s, (), 'half') - cell(T, 'base', 'close', s, (), 'half') for s in R.S20]; rnd = random.Random(39); t = sum(D); N = 20000
p = (1 + sum(sum(x if rnd.random() < .5 else -x for x in D) >= t for _ in range(N))) / (N + 1)
for gn, S in R.GP: print(f'  種{gn}：{sum(cell(T, "base", "close", s, (), "half") for s in S):.0f}→{sum(cell(T, "food", "close", s, (), "half") for s in S):.0f}')
print(f'  20 種の和の増え {t:+.0f}・並べ替えの検定（片側）p={p:.4f}　線 0.05 未満' + ('　★止めて読む（訳を side_nf.py で書く・採否には使わない）' if p < .05 else ''))
for s in R.S20:
    a, b = (T[x]['hol'].get(s, {}) for x in ('base', 'food')); f = lambda k, h: f'{k[0]}（{h[k]["nation"]}・頂点 {h[k]["peakK"]:,.0f}→{h[k]["lastK"]:,.0f} 千人{"" if h[k]["exempt"] else "・★名簿の外"}）'
    print(f'  種 {s}　両方：' + ('・'.join(k[0] for k in a if k in b) or '無し') + '　基線だけ：' + ('・'.join(f(k, a) for k in a if k not in b) or '無し') + '　腕だけ：' + ('・'.join(f(k, b) for k in b if k not in a) or '無し'))
for x in ('base', 'food'): z = C.Counter(h['nation'] for s in R.S20 for h in T[x]['hol'].get(s, {}).values()); print(f'  {x} の持ち主：' + '・'.join(f'{n} {c}' for n, c in z.most_common(8)))
print('\n== 国ごとの産出と人口（両方の木に残った種だけの比・消えた種の数）')
has = lambda a, s, y, n: (v := cell(T, a, 'nat', s, (str(y), n), 'popK')) == v and v > 0
for n in ('プロイセン', *[x for x in R.N9 if x != 'プロイセン']):
    for y in (1820, 1850, 1900, 1913, 1940):
        o = []
        for gn, S in R.GP:
            g = [s for s in S if has('base', s, y, n) and has('food', s, y, n)]; q = [gm(pair(T, 'food', lambda T_, a, s, c=c: cell(T_, a, 'nat', s, (str(y), n), c), g)) for c in ('realGdp', 'popK')]
            o.append(f'種{gn} 産出 {q[0]:.2f}・人口 {q[1]:.2f}（{len(g)} 種・消えた種 {sum(not has("base", s, y, n) for s in S)}→{sum(not has("food", s, y, n) for s in S)}）')
        print(f'  {n} {y} 年：' + '　'.join(o))
sys.exit(3 if p < .05 else 0)
