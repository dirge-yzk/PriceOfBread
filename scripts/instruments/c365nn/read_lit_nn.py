"""(2332) c365nn：兵士の識字（世界の数＝記録だけ・腕の前に固定）。使い方：python -I -X utf8 read_lit_nn.py <生のフォルダ> <種の始> <種の終>
生の表に兵士の識字の列は無いので、和の式から解く：本国の平均（兵士を含む・lawgate_s literacyHome）×全員 ＝ 兵士を除く平均（全ての州・reform_s literacyShare）×民 ＋ 兵士の識字×兵士。人数は clsflow_s の sizeK。
母集合（先に決めた）：lawgate_s が書く四半期・その四半期の植民地の州が 0（nation_s colonialRegions）＝2 つの平均の州の範囲が同じ・兵士 1 千人以上。
量は 3 つ、時期（〜1849・1850〜1899・1900〜）ごとに国×時点で平均し、種ごとに出す：差＝兵士の識字−民の識字、押し上げ＝国の平均−民の平均（兵士が国の平均を動かす幅）、兵士の割合。解いた識字が 0〜1（±1e-6）の外の件数は、式の範囲の確かめ。"""
import csv, sys
D, a, b = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
def rows(t, s, cols, keep=lambda q: True):
    with open(f'{D}/{t}_s{s}.tsv', encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\r\n').split('\t'); ix = [h.index(c) for c in cols]; iq = h.index('quarter'); assert iq == 0
        for l in f:
            if keep(l[:l.index('\t')]): x = l.rstrip('\r\n').split('\t'); yield [x[i] for i in ix]
P = ['〜1849', '1850〜1899', '1900〜']; ALL = {p: [] for p in P}; bad = n = 0
for s in range(a, b + 1):
    lg = {(q, m): (int(y), float(v)) for q, y, m, v in rows('lawgate', s, ['quarter', 'year', 'nation', 'literacyHome'])}
    Q = {q for q, _ in lg}; K = Q.__contains__
    rf = {(q, m): float(v) for q, m, v in rows('reform', s, ['quarter', 'nation', 'literacyShare'], K)}
    col = {(q, m): float(v) for q, m, v in rows('nation', s, ['quarter', 'nation', 'colonialRegions'], K)}
    sz = {}
    for q, m, c, v in rows('clsflow', s, ['quarter', 'nation', 'className', 'sizeK'], K): sz.setdefault((q, m), [0.0, 0.0])[c == '兵士'] += float(v)
    acc = {p: [0, 0.0, 0.0, 0.0] for p in P}
    for k, (y, L) in lg.items():
        if k not in rf or k not in sz or col.get(k) != 0 or sz[k][1] < 1: continue
        c, d = sz[k]; e = rf[k]; v = (L * (c + d) - e * c) / d; n += 1; bad += not -1e-6 <= v <= 1 + 1e-6
        t = acc[P[(y >= 1850) + (y >= 1900)]]; t[0] += 1; t[1] += v - e; t[2] += L - e; t[3] += d / (c + d)
    print(f'種 {s} ' + '｜'.join(f'{p} 差 {t[1] / t[0]:+.4f}・押し上げ {t[2] / t[0]:+.5f}・兵士 {t[3] / t[0]:.4f}（{t[0]}）' for p, t in acc.items() if t[0]))
    for p, t in acc.items():
        if t[0]: ALL[p].append((t[1] / t[0], t[2] / t[0]))
print(f'まとめ {D} 種 {a}〜{b}：国×時点 {n}・解いた識字が 0〜1 の外 {bad}')
for p, v in ALL.items():
    if v: print(f'  {p}：差 平均 {sum(x for x, _ in v) / len(v):+.4f}（種の最小 {min(x for x, _ in v):+.4f}・最大 {max(x for x, _ in v):+.4f}）・押し上げ 平均 {sum(x for _, x in v) / len(v):+.5f}（種の最大 {max(x for _, x in v):+.5f}）')
