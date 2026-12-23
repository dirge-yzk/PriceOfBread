# (2213) c341sb の読み手：聖職者と教師の作り手を並べた後の世界の数。
# 使い方：python -I -X utf8 read_sb.py <腕の生> <基準の生> <種の頭（1 か 11）>
#  W1＝1790 年の〈聖職者の教える割合〉＝recipeout_s の教育の行〈教会の学校〉の outputSum÷capacitySum の 10 種の平均。狙いの量＝日 0.20〜0.45・清 0.10〜0.35／世界の数＝仏 0.10〜0.30（追記 3：教師の人数で決まる・破れても記録して採る）。
#  W2（世界の数）＝1830〜50 年（四半期 188〜271）の教師の人数の平均。基準の 0.8 倍を下回る国（8 か国の内）を数える。
#  W3（世界の数）＝1790・1800・1820・1850 年の末の聖職者の人数。基準の同じ年の 1.3 倍を超える国を数える。
#  記録（門でない）＝1790・1800・1820・1850 年の末の教師の人数（追記 3 の予言）・識字・就学・教師の稼ぎ・聖職者の稼ぎと貯え・資本家の貯蓄・世界の実質 GDP・共和政へ替わった種と国（聖職者の人数は (2214) の線でも動く）。
# 種は対にしない。差÷幅（両側 5%・自由度 18・t＝2.101）を並べる。
import sys, math, collections
A, B, S0 = sys.argv[1], sys.argv[2], int(sys.argv[3])
SD = range(S0, S0 + 10)
N = ['イギリス', 'フランス', 'オーストリア', 'プロイセン', 'ロシア', 'オスマン', '日本', '清']
W1 = {'フランス': (.10, .30), '日本': (.20, .45), '清': (.10, .35)}
AIM = ('日本', '清')   # 狙いの量の門（追記 3）。仏は世界の数
Y4 = [1790, 1800, 1820, 1850]
def fl(x):
    try: return float(x)
    except ValueError: return float('nan')
def rows(d, t, s, want):
    with open(f'{d}/{t}_s{s}.tsv', encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\r\n').split('\t'); ix = [h.index(w) for w in want]; m = max(ix)
        for l in f:
            v = l.rstrip('\r\n').split('\t')
            if len(v) > m: yield [v[i] for i in ix]
def load(d):
    R = collections.defaultdict(dict); rep = []
    for s in SD:
        for y, n, g, r, o, c in rows(d, 'recipeout', s, ['year', 'nation', 'good', 'recipe', 'outputSum', 'capacitySum']):
            if g == '教育' and n in N and r == '教会の学校' and int(y) in Y4:
                R['share', n, int(y)][s] = fl(o) / fl(c) if fl(c) > 0 else 0.0
        T = collections.defaultdict(list)
        for q, n, c, z, ph in rows(d, 'clsflow', s, ['quarter', 'nation', 'className', 'sizeK', 'phase']):
            if n in N and ph == '0' and c == '教師' and 188 <= int(q) <= 271: T[n].append(fl(z))
        for n, v in T.items(): R['teach', n, 1840][s] = sum(v) / len(v)
        for t, n, y, c, z, sv, e in rows(d, 'class', s, ['time', 'nation', 'year', 'className', 'sizeK', 'savingsStock', 'earnedPerMonth']):
            if t[0] != 'q' or int(t[1:]) % 4 != 3 or n not in N or int(y) not in Y4 + [1900]: continue
            y = int(y); z = fl(z)
            if c == '聖職者': R['clergy', n, y][s] = z; R['clergySav', n, y][s] = fl(sv) / z if z > 0 else float('nan')
            if c == '教師':
                R['teachN', n, y][s] = z
                if z > 0: R['teachPay', n, y][s] = fl(e) / z
            if c == '資本家': R['capSav', n, y][s] = fl(sv)
        for sc, q, n, f, li in rows(d, 'pop', s, ['scope', 'quarter', 'nation', 'nEduFillShare', 'nEduLitShare']):
            y = 1783 + int(q) // 4
            if sc == 'N' and n in N and int(q) % 4 == 3 and y in Y4 + [1900]: R['school', n, y][s] = fl(f); R['lit', n, y][s] = fl(li)
        g = collections.defaultdict(float); last = {}
        for q, y, n, r, p in rows(d, 'nation', s, ['quarter', 'year', 'nation', 'realGdpPerYear', 'polityCode']):
            if int(q) % 4 == 3 and int(y) in Y4 + [1900]: g[int(y)] += fl(r) if r else 0
            if n in N:
                if n in last and last[n] != p and int(y) <= 1850: rep.append(f'種{s} {n} {y} 政体 {last[n]}→{p}')
                last[n] = p
        for y, v in g.items(): R['world', '世界', y][s] = v
    return R, rep
a, ra = load(A); b, rb = load(B)
def st(d):
    v = [x for x in d.values() if x == x]
    if not v: return float('nan'), float('nan'), 0
    m = sum(v) / len(v); return m, (sum((x - m) ** 2 for x in v) / max(1, len(v) - 1)), len(v)
def line(k):
    ma, va, na = st(a.get(k, {})); mb, vb, nb = st(b.get(k, {}))
    w = 2.101 * math.sqrt(va / na + vb / nb) if na and nb else float('nan')
    return ma, mb, w
print(f'腕 {A} 基準 {B} 種 {S0}〜{S0+9}')
bad = 0
for n, (lo, hi) in W1.items():
    v = a.get(('share', n, 1790), {}); m = sum(v.values()) / 10; ok = lo <= m <= hi; bad += n in AIM and not ok
    print(f'W1 {"狙いの量" if n in AIM else "世界の数"} {n} 1790 教える割合 {m:.3f}（幅 {lo}〜{hi}・行のある種 {len(v)}・種ごと ' + ' '.join(f'{v.get(s, 0):.2f}' for s in SD) + f'）{"通る" if ok else "破れ"}')
print('W1 判定（狙いの量＝日と清）', '通る' if not bad else f'破れ {bad}')
c = 0
for n in N:
    ma, mb, w = line(('teach', n, 1840)); r = ma / mb if mb else float('nan'); f = r < 0.8; c += f
    print(f'W2 世界の数 {n} 教師 1830〜50 {ma:.0f} 基準 {mb:.0f} 比 {r:.2f}（幅 {w/mb if mb else float("nan"):.2f}）{"2 割少ない" if f else ""}')
print('W2 2 割少ない国の数', c); c = set()
for n in N:
    o = []
    for y in Y4:
        ma, mb, w = line(('clergy', n, y)); r = ma / mb if mb else float('nan')
        if r > 1.3: c.add(n)
        o.append(f'{y} {ma:.0f}/{mb:.0f}={r:.2f}（幅 {w/mb if mb else float("nan"):.2f}）')
    print(f'W3 世界の数 {n} 聖職者 ' + ' '.join(o))
print('W3 1.3 倍を超える国の数', len(c), ' '.join(c))
for k, t in (('teachN', '教師の人数（千人）'), ('share', '聖職者の教える割合'), ('lit', '識字'), ('school', '就学'), ('teachPay', '教師 1 人の月の稼ぎ'), ('clergySav', '聖職者 1 人の貯え'), ('capSav', '資本家の貯蓄'), ('world', '世界の実質 GDP')):
    for n in (['世界'] if k == 'world' else N):
        o = []
        for y in Y4 + [1900]:
            if (k, n, y) not in a and (k, n, y) not in b: continue
            ma, mb, w = line((k, n, y)); o.append(f'{y} {ma:.4g}/{mb:.4g}{"*" if abs(ma - mb) > w else ""}')
        print('記録', t, n, ' '.join(o))
for t, r in (('腕', ra), ('基準', rb)): print(f'記録 {t} 1850 年までに政体が替わった件 {len(r)}：', '・'.join(r[:40]))
