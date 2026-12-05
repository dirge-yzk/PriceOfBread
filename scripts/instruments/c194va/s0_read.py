# (1646) c194va §0 の頭の読み：peaceva_s（講和と屈服の 1 件 1 行）から (a)(b)(c) を数え、事前登録 [4] の規則で主の根を名指す。
#   python -I -X utf8 s0_read.py <生のフォルダ（peaceva_s<N>.tsv）> [種の起点=1] [種の数=5]
#   列は InstrumentsPeaceVa.cs の PeaceVaHeaderText。宗主の交代で取られた国の格は、同じ種で最も近い年の行のその国の格（近似）。
import os, sys, statistics
d = sys.argv[1]; s0 = int(sys.argv[2]) if len(sys.argv) > 2 else 1; ns = int(sys.argv[3]) if len(sys.argv) > 3 else 5
def rd(p):
    with open(p, encoding='utf-8') as f:
        h = f.readline().rstrip('\n').split('\t')
        return [dict(zip(h, l.rstrip('\n').split('\t'))) for l in f if l.strip()]
def fl(x):
    try: return float(x)
    except: return float('nan')
def q(v):
    v = sorted(x for x in v if x == x)
    if not v: return 'なし'
    return '中央値 %.3g・四分位 %.3g〜%.3g・最小 %.3g・最大 %.3g' % (statistics.median(v), v[len(v)//4], v[(3*len(v))//4], v[0], v[-1])
G, N, B = [], [], {'regime': [], 'cession': [], 'rep': []}
npeace = nsub = 0; seeds = 0
for s in range(s0, s0 + ns):
    p = os.path.join(d, 'peaceva_s%d.tsv' % s)
    if not os.path.exists(p): print('種 %d：表が無い' % s); continue
    seeds += 1
    rows = rd(p)
    rank = {}
    for r in rows:
        for nm, rk in ((r['winner'], r['winRank']), (r['loser'], r['loseRank'])): rank.setdefault(nm, []).append((int(r['year']), rk))
    def rank_at(nm, y):
        v = rank.get(nm)
        return min(v, key=lambda t: abs(t[0] - y))[1] if v else '?'
    for r in rows:
        r['seed'] = s
        if r['path'] == 'subjugate':
            nsub += 1
            if r['vassalMade'] == '1': N.append(('subjugate', r))
            continue
        npeace += 1
        if r['vassalMade'] == '1':
            kind = 'protect' if r['regionsAtAcc'] == '1' else 'vassal'
            N.append((kind, r))
            if r['loseGreat'] == '1': G.append((kind, r))
        if r['swapTaken']:
            N.append(('swap', r))
            if rank_at(r['swapTaken'], int(r['year'])) == 'Great': G.append(('swap', r))
        if r['loseGreat'] == '1' and r['vassalMade'] != '1' and fl(r['ratio']) < 1:
            if r['regimeImposed'] == '1': B['regime'].append(r)
            if int(r['regionsLost']) >= 1: B['cession'].append(r)
            if fl(r['repAmount']) > 0: B['rep'].append(r)
print('[0] 生 %s・種 %d 本（%d〜%d）・講和の行 %d・屈服の行 %d' % (d, seeds, s0, s0 + ns - 1, npeace, nsub))
from collections import Counter
cN = Counter(k for k, _ in N)
print('[N] 新しい属国の線 %d：' % len(N) + '・'.join('%s %d' % kv for kv in sorted(cN.items())) + '・屈服の道の割合 %.3f' % (cN['subjugate'] / len(N) if N else float('nan')))
cG = Counter(k for k, _ in G)
print('[G] 列強を属国にした講和の線 %d：' % len(G) + '・'.join('%s %d' % kv for kv in sorted(cG.items())))
print('[G] 行：種・年・道・勝者→敗者・比 ratio・兵の比 ratioS・敗者の軍・敗者の兵K・勝者の兵K・敗者の即応度・崩壊の群（id/国の数）')
a = []
for k, r in G:
    rat = fl(r['swapRatio']) if k == 'swap' else fl(r['ratio'])
    ras = fl(r['ratioS'])
    tgt = r['swapTaken'] if k == 'swap' else r['loser']
    print('  %d\t%s\t%s\t%s→%s\t%.3g\t%.3g\t%.3g\t%.4g\t%.4g\t%.3g\t%s/%s' % (r['seed'], r['year'], k, r['winner'], tgt, rat, ras if k != 'swap' else float('nan'), fl(r['loseMil']), fl(r['loseSoldK']), fl(r['winSoldK']), fl(r['loseReady']), r['cgId'], r['cgSize']))
    if k != 'swap' and r['vAcc'] == '1' and ras < 1: a.append(r)
print('[a] 門を通ったが兵の比＜1：%d／%d（うち崩壊の群 %d）' % (len(a), len(G), sum(1 for r in a if r['cgId'] != '0')))
print('[b] 列強の敗者・比＜1・属国にせず：矯正講和 %d・本国の割譲 %d・賠償 %d' % (len(B['regime']), len(B['cession']), len(B['rep'])))
print('[G 分布] ratio：' + q([fl(r['ratio']) for k, r in G if k != 'swap']))
print('[G 分布] ratioS：' + q([fl(r['ratioS']) for k, r in G if k != 'swap']))
print('[G 分布] 敗者の即応度：' + q([fl(r['loseReady']) for k, r in G if k != 'swap']))
print('[G 分布] 敗者の軍÷(兵K÷250×0.277)：参考＝即応度×質×結束の積の近似は loseMil と loseSoldK の列から読む')
bsum = len(B['regime']) + len(B['cession'])
if len(G) >= 3:
    if len(a) * 2 >= len(G): v = '(a)'
    elif bsum > len(a): v = '(b)'
    else: v = '（G の残り＝兵でも勝っている側が主＝(a)(b) の形を採らず (c) を見る）'
else:
    v = '(c)' if N and cN['subjugate'] / len(N) >= 2 / 3 else '（どれにも当たらない＝形を入れず止める）'
print('[判定（事前登録 [4] の規則）] 主の根＝' + v)
