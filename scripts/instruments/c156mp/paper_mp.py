# (1449) c156mp 紙の台本：移民の制限の好みの締める条件を、旧（人口に比例＝率×法の率×総人口）と新（越境の上限の和 Σ_州 xbCap）の両方で、
# 基線の生（keep_1446/base_ins）の同じ盤面に当てて数える。エンジンを呼ばない。読むのは monlaw（今の法）・nation（総人口）・migcap（州の越境の上限＝法の率を含む）・xmig（越境の実際の流入）。
# 失業の項 (1+u) は両辺の比べに同じく掛かる＝u=0（下界）と u=0.2 の 2 通りで数える。
# 使い方：python paper_mp.py <生のフォルダ> [種の数]
import sys, collections
D = sys.argv[1]; NS = int(sys.argv[2]) if len(sys.argv) > 2 else 10
RATE = 0.012; SEL = 0.5; CLO = 0.2

def rows(p):
    with open(p, encoding='utf-8') as f:
        h = f.readline().rstrip('\n').split('\t')
        ix = {k: i for i, k in enumerate(h)}
        for ln in f:
            yield ix, ln.rstrip('\n').split('\t')

tot = collections.Counter()   # (nation, key) -> count
first = {}                    # (seed, nation, rule, stage) -> year
usin = []                     # US inflow 1850-1913 per seed (K)
xsum = []
for s in range(1, NS + 1):
    law = {}; year = {}
    for ix, r in rows(f'{D}/monlaw_s{s}.tsv'):
        q = int(r[ix['quarter']]); law[(q, r[ix['nation']])] = int(r[ix['ImmigrationRestriction']]); year[q] = int(r[ix['year']])
    pop = {}
    for ix, r in rows(f'{D}/nation_s{s}.tsv'):
        pop[(int(r[ix['quarter']]), r[ix['nation']])] = float(r[ix['totalPopulationK']])
    cap = collections.defaultdict(float); inf_ = collections.defaultdict(float)
    for ix, r in rows(f'{D}/migcap_s{s}.tsv'):
        cap[(int(r[ix['quarter']]), r[ix['nation']])] += float(r[ix['xbCapKPerQuarter']])
    for ix, r in rows(f'{D}/xmig_s{s}.tsv'):
        inf_[(int(r[ix['quarter']]), r[ix['toNation']])] += float(r[ix['movedKPerQuarter']])
    xsum.append(sum(inf_.values()))
    usin.append(sum(v for (q, n), v in inf_.items() if n == 'アメリカ' and 1850 <= year.get(q, 0) <= 1913))
    for (q, n), st in law.items():
        if st == 2 or (q, n) not in pop: continue
        P = pop[(q, n)]; C = cap.get((q, n), 0.0); I = inf_.get((q, n), 0.0)
        frac = 1.0 if st == 0 else SEL
        for u in (0.0, 0.2):
            o = I * (1 + u) > RATE * frac * P
            nw = I * (1 + u) > C
            tot[(n, u, 'old')] += o; tot[(n, u, 'new')] += nw; tot[(n, u, 'both')] += (o and nw); tot[(n, u, 'nq')] += 1
            tot[('*', u, 'old')] += o; tot[('*', u, 'new')] += nw; tot[('*', u, 'both')] += (o and nw); tot[('*', u, 'nq')] += 1
            if u == 0.0:
                for rule, fire in (('old', o), ('new', nw)):
                    k = (s, n, rule, st)
                    if fire and k not in first: first[k] = year[q]
        if P > 0: tot[(n, 'mxOld')] = max(tot[(n, 'mxOld')], I / (RATE * frac * P)); tot[(n, 'mxNew')] = max(tot[(n, 'mxNew')], I / C if C > 0 else (float('inf') if I > 0 else 0.0))
        if P > 0: tot[(n, 'capOverOldSum')] += C / (RATE * frac * P); tot[(n, 'capOverOldN')] += 1
print('# 越境の流入の和（千人・種ごと）', ' '.join(f'{v:.0f}' for v in xsum))
print('# 米の越境の流入 1850-1913（千人・種ごと）', ' '.join(f'{v:.0f}' for v in usin), '（史実 約30000・桁の線 3000〜300000）')
print('# 締める条件が立つ国×四半期（今の法が Open か Selective の行）：u, 国, 行の数, 旧, 新, 両方, 上限の比（新÷旧の線の平均）')
nations = sorted({k[0] for k in tot if k[0] != '*'})
for u in (0.0, 0.2):
    print(f'u={u} 全体 {tot[("*",u,"nq")]} 旧 {tot[("*",u,"old")]} 新 {tot[("*",u,"new")]} 両方 {tot[("*",u,"both")]}')
for n in nations:
    if tot[(n, 'mxOld')] < 0.05 and tot[(n, 'mxNew')] < 0.05 and tot[(n, 0.0, 'new')] == 0: continue
    cr = tot[(n, 'capOverOldSum')] / max(1, tot[(n, 'capOverOldN')])
    print(f'u=0 {n} {tot[(n,0.0,"nq")]} 旧 {tot[(n,0.0,"old")]} 新 {tot[(n,0.0,"new")]} 両方 {tot[(n,0.0,"both")]} 比 {cr:.3g} 流入÷線の最大 旧 {tot[(n,"mxOld")]:.3g} 新 {tot[(n,"mxNew")]:.3g}')
print('# 締める条件が最初に立った年（u=0・種ごと・今の法 0=Open 1=Selective）：国 規則 段 → 年の列（立たない種は -）')
for n in ['アメリカ', 'イギリス', 'フランス', 'プロイセン', 'ロシア', 'オスマン', '清', '日本']:
    for rule in ('old', 'new'):
        for st in (0, 1):
            ys = [str(first.get((s, n, rule, st), '-')) for s in range(1, NS + 1)]
            if any(y != '-' for y in ys): print(n, rule, st, ' '.join(ys))
