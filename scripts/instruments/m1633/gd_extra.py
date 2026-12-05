# (1633) 合流の記録の台本：c190gd の事前登録 追記 2 の (2)・(3) と、反証役（pv の中 1・中 2・低 5／v の中／v2 の中 1）が頼んだ記録の量を、
#   合流の M と S11 を読む前に式と集め方を固定して出す（採否に使わない＝作者のセッションの段④・記録だけ）。エンジンの関数は呼ばない。表だけを読む。
#   (2) 1950 年（fslot_s の 1950 年の最初の四半期の行＝pred_gd.py と同じ選び）の全ての州の和 H＝stateUnderHalf・C＝stateUnderCeil で、
#       種ごとに (H−C)÷H を取り、腕の種の中央値を出す（H＝0 の種は除く）。基線には列が無い＝腕だけ。反証役 v の中により判定に使わない（記録）。
#   (3) fslot_s の builtScaleSum の世界の和 1950 年：腕の種の中央値÷基線の種の中央値（pred_gd.py の r() と同じ形）。種ごとの比も並べる。
#   (v2 の中 1) aib_s の returnFundingCount・startedCount の 1900〜1949 年の和（腕÷基線・中央値どうし）。
#   (pv の中 1・中 2・低 5) nation_s の stateFacilityStartedCount・stateFacilityCompletedCount・stateFactorySoldCount の 10 年ごとの和と 1783〜1799 年の和（腕÷基線・中央値どうし）。
# 使い方: python -I -X utf8 gd_extra.py arm=<ins> base=<ins> <種の起点> <種の終わり>
import csv, sys, statistics as st
csv.field_size_limit(10**9)
kw = dict(a.split('=', 1) for a in sys.argv[1:] if '=' in a)
pos = [a for a in sys.argv[1:] if '=' not in a]
SEEDS = range(int(pos[0]), int(pos[1]) + 1)
PER = [(1783, 1799)] + [(y, y + 9) for y in range(1800, 1950, 10)] + [(1950, 1950)]

def rows(p):
    with open(p, encoding='utf-8', newline='') as f:
        yield from csv.DictReader(f, delimiter='\t')

def fl(x):
    try: return float(x)
    except Exception: return float('nan')

def seed(ins, s):
    d = {}
    q0 = None
    for r in rows(f'{ins}/fslot_s{s}.tsv'):
        if int(r['year']) != 1950: continue
        q0 = q0 or r['quarter']
        if r['quarter'] != q0: continue
        d['built'] = d.get('built', 0) + fl(r['builtScaleSum'])
        if 'stateUnderHalf' in r:
            d['H'] = d.get('H', 0) + fl(r['stateUnderHalf'])
            d['C'] = d.get('C', 0) + fl(r['stateUnderCeil'])
    for r in rows(f'{ins}/aib_s{s}.tsv'):
        if 1900 <= int(r['year']) <= 1949:
            d['retFund'] = d.get('retFund', 0) + fl(r['returnFundingCount'])
            d['started'] = d.get('started', 0) + fl(r['startedCount'])
    for r in rows(f'{ins}/nation_s{s}.tsv'):
        y = int(r['year'])
        for a, b in PER:
            if a <= y <= b:
                for c, k in (('stateFacilityStartedCount', 'st'), ('stateFacilityCompletedCount', 'co'), ('stateFactorySoldCount', 'so')):
                    d[f'{k}{a}'] = d.get(f'{k}{a}', 0) + fl(r.get(c, 'nan'))
    if d.get('H', 0) > 0: d['ratio2'] = (d['H'] - d['C']) / d['H']
    return d

def med(per, k):
    xs = [p[k] for p in per if k in p and p[k] == p[k]]
    return st.median(xs) if xs else float('nan')

def rat(a, b):
    return a / b if b and b == b and b != 0 else float('nan')

arm = [seed(kw['arm'], s) for s in SEEDS]
base = [seed(kw['base'], s) for s in SEEDS]
print(f'# arm {kw["arm"]}  base {kw["base"]}  種 {SEEDS.start}〜{SEEDS.stop - 1}')
print('(2) (H−C)÷H 1950 年（腕の種の中央値・記録）\t' + f'{med(arm, "ratio2"):.3f}' + '\t種ごと ' + ' '.join(f'{p.get("ratio2", float("nan")):.2f}' for p in arm)
      + f'\tH 中央 {med(arm, "H"):.4g}\tC 中央 {med(arm, "C"):.4g}')
print('(3) builtScaleSum 1950 年 腕÷基線（中央値どうし・記録）\t' + f'{rat(med(arm, "built"), med(base, "built")):.3f}'
      + '\t種ごと ' + ' '.join(f'{rat(a.get("built"), b.get("built")):.2f}' for a, b in zip(arm, base)))
for k, nm in (('retFund', 'aib returnFundingCount 1900〜1949'), ('started', 'aib startedCount 1900〜1949')):
    print(f'{nm}\t基線 {med(base, k):.4g}\t腕 {med(arm, k):.4g}\t腕÷基線 {rat(med(arm, k), med(base, k)):.3f}')
print('期間\t国営の着工 基線/腕/比\t国営の完成 基線/腕/比\t国営の売り 基線/腕/比')
for a, b in PER:
    cells = []
    for k in ('st', 'co', 'so'):
        bm, am = med(base, f'{k}{a}'), med(arm, f'{k}{a}')
        cells.append(f'{bm:.4g}/{am:.4g}/{rat(am, bm):.2f}')
    print(f'{a}〜{b}\t' + '\t'.join(cells))
