# (1449) c156mp 紙の台本 2（腕の前の反証の高を受けた形の直しのため）：締める条件の左辺を〈上限で縮める前の計画の流入〉にした形を、
# 基線の生（keep_1446/base_ins）の同じ盤面に当てて数える。エンジンを呼ばない。
# 読む物：monlaw（今の法）・migcap（州ごとの xbPlanNewKPerQuarter＝上限を掛ける前の越境の計画の流入・xbCapKPerQuarter＝今の法の越境の上限）・xmig（実際に移った量）。
# 計器は四半期の末の盤面で自分で組む＝エンジンの移民の段の盤面とは 1 四半期ずれる〈近似〉。
# 比べる 3 通り：A 実際に移った量（前半の形）＞Σ上限／B 計画の流入＞Σ上限（直した形）／C 縮められた州が 1 つ以上（反証の案 2・記録だけ）。
# 使い方：python paper_mp2.py <生のフォルダ> [種の数]
import sys, collections
D = sys.argv[1]; NS = int(sys.argv[2]) if len(sys.argv) > 2 else 10

def rows(p):
    with open(p, encoding='utf-8') as f:
        h = f.readline().rstrip('\n').split('\t')
        ix = {k: i for i, k in enumerate(h)}
        for ln in f:
            yield ix, ln.rstrip('\n').split('\t')

tot = collections.Counter()
first = {}
mx = collections.defaultdict(float)
for s in range(1, NS + 1):
    law = {}; year = {}
    for ix, r in rows(f'{D}/monlaw_s{s}.tsv'):
        q = int(r[ix['quarter']]); law[(q, r[ix['nation']])] = int(r[ix['ImmigrationRestriction']]); year[q] = int(r[ix['year']])
    cap = collections.defaultdict(float); plan = collections.defaultdict(float); bind = collections.Counter()
    for ix, r in rows(f'{D}/migcap_s{s}.tsv'):
        k = (int(r[ix['quarter']]), r[ix['nation']])
        c = float(r[ix['xbCapKPerQuarter']]); pl = float(r[ix['xbPlanNewKPerQuarter']])
        cap[k] += c; plan[k] += pl
        if pl > c: bind[k] += 1
    moved = collections.defaultdict(float)
    for ix, r in rows(f'{D}/xmig_s{s}.tsv'):
        moved[(int(r[ix['quarter']]), r[ix['toNation']])] += float(r[ix['movedKPerQuarter']])
    tot[('seedPlanSum', s)] = sum(plan.values()); tot[('seedMovedSum', s)] = sum(moved.values())
    for (q, n), st in law.items():
        if st == 2: continue
        C = cap.get((q, n), 0.0); P = plan.get((q, n), 0.0); I = moved.get((q, n), 0.0)
        fa = I > C; fb = P > C; fc = bind.get((q, n), 0) > 0
        for key, f in (('A', fa), ('B', fb), ('C', fc)):
            tot[('*', key)] += f; tot[(n, key)] += f
            if f and (s, n, key, st) not in first: first[(s, n, key, st)] = year[q]
        tot[('*', 'nq')] += 1; tot[(n, 'nq')] += 1
        if C > 0: mx[n] = max(mx[n], P / C)
        elif P > 0: mx[n] = float('inf')
print('# 種ごとの計画の流入の和と実際に移った量の和（千人）')
print('plan', ' '.join(f"{tot[('seedPlanSum', s)]:.0f}" for s in range(1, NS + 1)))
print('moved', ' '.join(f"{tot[('seedMovedSum', s)]:.0f}" for s in range(1, NS + 1)))
print(f"# Open か Selective の国×四半期 {tot[('*','nq')]}：A 実際＞Σ上限 {tot[('*','A')]}・B 計画＞Σ上限 {tot[('*','B')]}・C 縮められた州あり {tot[('*','C')]}")
nations = sorted({k[0] for k in tot if isinstance(k[0], str) and k[0] not in ('*', 'seedPlanSum', 'seedMovedSum')})
print('# 国ごと（B か C が 1 以上の国・計画÷Σ上限の最大）')
for n in nations:
    if tot[(n, 'B')] == 0 and tot[(n, 'C')] == 0: continue
    print(f"{n} 行 {tot[(n,'nq')]} A {tot[(n,'A')]} B {tot[(n,'B')]} C {tot[(n,'C')]} 計画÷上限の最大 {mx[n]:.3g}")
print('# B が最初に立った年（種ごと・今の法 0=Open 1=Selective・立たない種は -）：B が立った国の全て')
for n in nations:
    for st in (0, 1):
        ys = [str(first.get((s, n, 'B', st), '-')) for s in range(1, NS + 1)]
        if any(y != '-' for y in ys): print(n, st, ' '.join(ys))
