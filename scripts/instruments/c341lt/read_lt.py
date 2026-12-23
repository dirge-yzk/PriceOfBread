"""(2214) c341lt：急進の政体（共和・プロレタリア独裁・無政府）への入れ替えと、旧支配層の粛清が在ったかを生から数える読み手（読むだけ・門ではない）。
使い方：python -I -X utf8 read_lt.py <生のフォルダ> <種の始め> <種の終わり>
- 入れ替え＝scalars_s の政体の符号が、国ごとに前の四半期と違って急進の政体になった行（廃位・王冠の経路も含む。scalars_s の符号は 1 四半期遅れて出ることがある）。
- 実行部＝crownpc_s の書き手の符号（1・3＝Politics.ExecuteRegimeChange を通った。4＝廃位＝通らない）。前の四半期からその四半期までの行で読む。S11 の生に crownpc_s は無い＝「表なし」。
- 粛清の印＝暴力の死（popclose_s killedViolentK）の、前の四半期とその四半期の大きい方 ÷ 旧支配層（class_s の貴族＋聖職者・直前の記録）。規則が当たれば 0.25 の近く。
  戦争の死は旧支配層の外からも出るので、比だけで〈当たった〉とは言わない：書き手の符号が在ればそちらが正。"""
import os, sys
RAW, A, B = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
NAME = {4: '共和', 6: 'プロレタリア独裁', 8: '無政府'}
def rows(t, s, cols):
    p = os.path.join(RAW, f'{t}_s{s}.tsv')
    if not os.path.exists(p): return None
    def g():
        with open(p, encoding='utf-8') as f:
            h = f.readline().rstrip('\r\n').split('\t'); ix = [h.index(c) for c in cols]
            for l in f:
                v = l.rstrip('\r\n').split('\t'); yield [v[i] for i in ix]
    return g()
tot = 0; seeds = set(); hit = []
print('種\t四半期\t年\t国\t前の政体\t後の政体\t書き手\t人口(千)\t旧支配層(千)\t暴力の死(千) 前の四半期\tその四半期\t死÷旧支配層')
for s in range(A, B + 1):
    prev = {}; ev = []
    for q, y, n, k, c in rows('scalars', s, ['quarter', 'year', 'nation', 'popK', 'polityCode']):
        c = int(c); q = int(q)
        if n in prev and prev[n] != c and c in NAME: ev.append((q, y, n, prev[n], c, float(k)))
        prev[n] = c
    ns = {e[2] for e in ev}; need = {(e[0] + d, e[2]) for e in ev for d in (-1, 0)}
    kill = {}; src = {}; old = {}
    if ns:
        for q, n, k in rows('popclose', s, ['quarter', 'nation', 'killedViolentK']):
            t = (int(q), n)
            if t in need and k != 'nan': kill[t] = kill.get(t, 0) + float(k)
        for t, n, c, k in rows('class', s, ['time', 'nation', 'className', 'sizeK']):
            if n in ns and c in ('貴族', '聖職者'): old.setdefault(n, {}).setdefault(int(t[1:]) if t[0] == 'q' else -1, []).append(float(k))
    cr = rows('crownpc', s, ['quarter', 'nation', 'polityCode', 'crownRegisterSourceCode'])
    if cr:
        for q, n, p, c in cr:
            if (int(q), n) in need and int(p) in NAME: src.setdefault((n, int(q)), c)
    for q, y, n, p, c, k in ev:
        o = sum(old[n][max(t for t in old[n] if t < q - 1)]); a, b = kill.get((q - 1, n), 0.0), kill.get((q, n), 0.0)
        w = '表なし' if not cr else src.get((n, q - 1), src.get((n, q), '?'))
        tot += 1; seeds.add(s); r = max(a, b) / o
        if w in ('1', '3') or (w == '表なし' and r > 0.2): hit.append(f'種 {s} {n} {y} 年')
        print(s, q, y, n, p, NAME[c], w, f'{k:.0f}', f'{o:.1f}', f'{a:.3f}', f'{b:.3f}', f'{r:.3f}', sep='\t')
print(f'合計：急進の政体への入れ替え {tot} 回・起きた種 {len(seeds)}/{B - A + 1}')
print(f'粛清が在った見込み（書き手 1・3、表が無ければ比 0.2 超）：{len(hit)} 回 {hit}')
