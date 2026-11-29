# (1465) c158et 腕 B の記録の読み手（門ではない）：義務教育の国の数・最初の年・目標と段の往復・英の本国の識字・教育費と国庫の比
# 使い方: python et_read.py <生のフォルダ> [種の最初 種の最後]
# 読む表: monlaw_s（全ての国×四半期の EducationLaw・EducationLawTarget）・lawgate_s（literacyHome）・fiscal_s（計器の 9 国の月）
# 列の値: EducationLaw の enum＝None 0・Religious 1・Public 2・Compulsory 3（Model.cs）
import sys, os, collections, statistics
root = sys.argv[1]
s0 = int(sys.argv[2]) if len(sys.argv) > 2 else 1
s1 = int(sys.argv[3]) if len(sys.argv) > 3 else 10
seeds = range(s0, s1 + 1)
MAJ = ['アメリカ', 'イギリス', 'プロイセン', 'フランス', '日本', '清', 'ロシア', 'オーストリア', 'オスマン']
YEARS = [1850, 1870, 1913]
def rd(t, s):
    p = os.path.join(root, f'{t}_s{s}.tsv')
    if not os.path.exists(p): return
    with open(p, encoding='utf-8', newline='') as f:
        hdr = f.readline().rstrip('\r\n').split('\t'); ix = {h: i for i, h in enumerate(hdr)}
        for line in f:
            yield ix, line.rstrip('\r\n').split('\t')
def fl(x):
    try: return float(x)
    except: return float('nan')
def mr(v):
    v = [x for x in v if x == x]
    if not v: return 'なし'
    return f'中央 {statistics.median(v):g}・幅 {min(v):g}〜{max(v):g}（{len(v)} 種）'
cnt = {y: [] for y in YEARS}
first = collections.defaultdict(list)          # 国 → 種ごとの最初に段 3 の年
tflip = []; lflip = []; tflip_maj = collections.defaultdict(list); lflip_maj = collections.defaultdict(list)
comp_q = 0; tot_q = 0; tgt3_q = 0
for s in seeds:
    lastq = {}                                  # (年, uid) → 段（年の最後の四半期）
    ser = collections.defaultdict(list)         # uid → [(q, 段, 目標, 名)]
    for ix, r in rd('monlaw', s):
        q = int(r[ix['quarter']]); y = int(r[ix['year']]); u = r[ix['nationUid']]; n = r[ix['nation']]
        L = int(fl(r[ix['EducationLaw']])) if r[ix['EducationLaw']] not in ('', 'nan') else -1
        T = int(fl(r[ix['EducationLawTarget']])) if r[ix['EducationLawTarget']] not in ('', 'nan') else -1
        ser[u].append((q, L, T, n)); lastq[(y, u)] = L
        tot_q += 1; comp_q += L == 3; tgt3_q += T == 3
    if not ser: continue
    for y in YEARS:
        cnt[y].append(sum(1 for (yy, u), L in lastq.items() if yy == y and L == 3))
    for u, v in ser.items():
        v.sort(); n = v[-1][3]
        tf = sum(1 for a, b in zip(v, v[1:]) if a[2] != b[2] and a[2] >= 0 and b[2] >= 0)
        lf = sum(1 for a, b in zip(v, v[1:]) if a[1] != b[1] and a[1] >= 0 and b[1] >= 0)
        tflip.append(tf); lflip.append(lf)
        if n in MAJ: tflip_maj[n].append(tf); lflip_maj[n].append(lf)
    # 最初の年は名で引く（monlaw の年）
    seen = set()
    for ix, r in rd('monlaw', s):
        n = r[ix['nation']]
        if n in MAJ and n not in seen and r[ix['EducationLaw']] == '3':
            seen.add(n); first[n].append(int(r[ix['year']]))
    for n in MAJ:
        if n not in seen: first[n].append(float('nan'))
print(f'# (1465) c158et 記録の読み手 {root} 種 {s0}〜{s1}')
print(f'国×四半期: 段 3（義務教育）{comp_q}/{tot_q}（{comp_q / max(1, tot_q):.3f}）・目標 3 {tgt3_q}/{tot_q}（{tgt3_q / max(1, tot_q):.3f}）')
for y in YEARS: print(f'{y} 年の末に義務教育の国の数: {mr(cnt[y])}')
print('最初に義務教育になった年（主な国・未到達は数えない）:')
for n in MAJ:
    v = first[n]; got = [x for x in v if x == x]
    print(f'  {n}: 到達 {len(got)}/{len(v)} 種・{mr(got)}')
print(f'目標の往復（国の個体×種あたりの切り替え）: {mr(tflip)}・0 でない個体 {sum(1 for x in tflip if x)}/{len(tflip)}')
print(f'段の切り替え（国の個体×種あたり）: {mr(lflip)}・0 でない個体 {sum(1 for x in lflip if x)}/{len(lflip)}')
for n in MAJ:
    if n in tflip_maj: print(f'  {n}: 目標 {mr(tflip_maj[n])}・段 {mr(lflip_maj[n])}')
# 英の本国の識字 1910 年（lawgate の 1910 年の最後の行）
lit = []
for s in seeds:
    last = None
    for ix, r in rd('lawgate', s):
        if r[ix['nation']] == 'イギリス' and r[ix['year']] == '1910': last = fl(r[ix['literacyHome']])
    lit.append(last if last is not None else float('nan'))
print(f'英の本国の literacyHome 1910 年: {mr(lit)}')
# 教育費と国庫の比（fiscal：claimLastMonthEducationPerMonth÷treasuryAtClaimStock・1880 と 1913 の年の月の中央）
FN = ['イギリス', 'フランス', 'プロイセン', 'アメリカ', '日本']; FY = ('1880', '1913')
acc = collections.defaultdict(list)            # (国, 年) → 種ごとの中央
for s in seeds:
    w = collections.defaultdict(list)
    for ix, r in rd('fiscal', s):
        n, y = r[ix['nation']], r[ix['year']]
        if n in FN and y in FY:
            e = fl(r[ix['claimLastMonthEducationPerMonth']]); t = fl(r[ix['treasuryAtClaimStock']])
            if e == e and t == t and t > 0: w[(n, y)].append(e / t)
    for k, v in w.items(): acc[k].append(statistics.median(v))
for n in FN:
    for y in FY: print(f'教育費÷国庫（月）{n} {y}: {mr(acc[(n, y)])}')
# 低の記録：G の植民地格の寄与の代理＝州の人口の格ごとの割合（region_s の tier・1880 と 1913 の年の最後の四半期・ed_s は国の集計だけで州の教育の欄が無い＝G そのものの内訳は出せない）
for n in ['イギリス', 'フランス']:
    for y in ('1880', '1913'):
        sh = collections.defaultdict(list)
        for s in seeds:
            lastq = -1; acc2 = collections.defaultdict(float)
            for ix, r in rd('region', s):
                if r[ix['nation']] != n or r[ix['year']] != y: continue
                q = int(r[ix['quarter']])
                if q > lastq: lastq = q; acc2 = collections.defaultdict(float)
                if q == lastq: acc2[r[ix['tier']]] += fl(r[ix['populationK']])
            tot = sum(acc2.values())
            if tot > 0:
                for k in set(acc2) | {'Core', 'Colonial', 'Integrated'}: sh[k].append(acc2.get(k, 0.0) / tot)
        print(f'州の人口の格の割合 {n} {y}: ' + '・'.join(f'{k} {mr(v)}' for k, v in sorted(sh.items())))
