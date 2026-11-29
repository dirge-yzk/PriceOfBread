# (1459) 集計：python agg.py <種の始め> <種の終わり>　→ out/q1_summary.txt・out/q1_rules.tsv・out/q2_1783.txt・out/q4_pairs.txt
import sys, collections, statistics
sys.path.insert(0, sys.path[0])
from common import *
s0, s1 = int(sys.argv[1]), int(sys.argv[2]); seeds = list(range(s0, s1 + 1))
nts = [newtype(r) for r in parse_rules()]
VAR = ['無', 'B', 'C', 'A']
def wv(a, v):   # a = 行の欄
    W0, aB, aC, aA = float(a[8]), float(a[9]), float(a[10]), float(a[11])
    return W0 + {'無': 0, 'B': aB, 'C': aC, 'A': aA}[v]
# first[(k,v,brake)][rule][seed] = (year, nation)
first = collections.defaultdict(lambda: collections.defaultdict(dict))
y0 = collections.defaultdict(lambda: collections.defaultdict(set))     # 四半期 0 に成る (nation) の集合→種
y83 = collections.defaultdict(lambda: collections.defaultdict(set))    # 1783 年末までに成る
fullD = collections.defaultdict(dict); fullA = collections.defaultdict(dict)
full0D = collections.defaultdict(set); full0A = collections.defaultdict(set)
best = collections.defaultdict(lambda: collections.defaultdict(float))  # 規則→変種→生涯の最大の W/n（都と宗教を満たす国）
bestwho = {}
for s in seeds:
    with open(W + 'out/ser_s%d.tsv' % s, encoding='utf-8') as f:
        for line in f:
            a = line.rstrip('\n').split('\t')
            q, yr, nm, i = int(a[0]), int(a[1]), a[2], int(a[3])
            capD, relok, brake = a[4] == '1', a[5] == '1', float(a[12])
            nt = nts[i]
            if a[14] == '1':
                if s not in fullD[i]: fullD[i][s] = (yr, nm)
                if q == 0: full0D[i].add(nm)
            if a[15] == '1':
                if s not in fullA[i]: fullA[i][s] = (yr, nm)
                if q == 0: full0A[i].add(nm)
            if not capD or not relok: continue
            for v in VAR:
                w = wv(a, v) / nt['n']
                if w > best[i][v]: best[i][v] = w; bestwho[(i, v)] = (s, yr, nm)
                for k in KS:
                    if w + 1e-12 < k: continue
                    for b in (0, 1):
                        if b and not brake > 0.5: continue
                        key = (k, v, b)
                        if s not in first[key][i]: first[key][i][s] = (yr, nm)
                        if q == 0: y0[key][i].add((nm, s))
                        if q <= 3: y83[key][i].add((nm, s))
def cell(d):
    if not d: return '-'
    ys = sorted(x[0] for x in d.values())
    nms = collections.Counter(x[1] for x in d.values()).most_common(2)
    return '%d種/%d〜%d/%s' % (len(d), ys[0], ys[-1], '・'.join('%s%d' % x for x in nms))
with open(W + 'out/q1_summary.txt', 'w', encoding='utf-8') as o:
    o.write('問い1 まとめ：規則 %d 本（本表 %d・文化の表 %d）・種 %d〜%d\n' % (len(nts), sum(1 for x in nts if x['src'] == 'Rules'), sum(1 for x in nts if x['src'] != 'Rules'), s0, s1))
    o.write('条件＝都を直接持つ＋宗教の系統＋支配度の和≧k×範囲の州の数。歯止め＝過半の歯止めを足した列。\n')
    o.write('属国：無＝直接だけ／B＝属国の州の支配度×宗主の外国の区分／C＝宗主の外国の区分だけ／A＝属国の州の支配度×1（上限）\n')
    o.write('k\t属国\t歯止め\t四半期0に成る規則\t1783年末までに成る規則\t10種のどこかで届く規則\t全種で届く規則\t一度も届かない規則\n')
    for k in KS:
        for v in VAR:
            for b in (0, 1):
                key = (k, v, b); fr = first[key]
                o.write('%.1f\t%s\t%s\t%d\t%d\t%d\t%d\t%d\n' % (k, v, '有' if b else '無', len(y0[key]), len(y83[key]), len(fr), sum(1 for i in fr if len(fr[i]) == len(seeds)), len(nts) - len(fr)))
    o.write('\n四半期 0 に成る組（k・属国・歯止め→規則:国）＝属国の列で差が出る所だけ別に書く\n')
    for k in KS:
        for b in (0, 1):
            base = None
            for v in VAR:
                key = (k, v, b)
                cur = sorted('%s:%s(%d種)' % (label(i, nts[i]), nm, len([1 for (n2, s) in y0[key][i] if n2 == nm])) for i in y0[key] for nm in {n for n, _ in y0[key][i]})
                if v == '無' or cur != base:
                    o.write('k=%.1f 歯止め%s 属国%s：%d 組 %s\n' % (k, '有' if b else '無', v, len(cur), ' '.join(cur)))
                if v == '無': base = cur
    o.write('\n一度も届かない規則（歯止め無・属国の列ごと）\n')
    for k in KS:
        for v in VAR:
            fr = first[(k, v, 0)]
            o.write('k=%.1f 属国%s：%s\n' % (k, v, ' '.join(label(i, nts[i]) for i in range(len(nts)) if i not in fr)))
with open(W + 'out/q1_rules.tsv', 'w', encoding='utf-8') as o:
    hd = ['規則', '都', '宗教', '範囲の州の数', '今の必要数', '範囲を全て直接に持つ(種/年/国)', '範囲を全て持つ・属国込み(種/年/国)']
    for v in VAR: hd.append('生涯の最大の和÷州の数 属国' + v)
    for k in KS:
        for v in VAR: hd.append('k=%.1f 属国%s 歯止め無' % (k, v))
    for k in KS: hd.append('k=%.1f 属国無 歯止め有' % k)
    for k in KS: hd.append('k=%.1f 属国B 歯止め有' % k)
    o.write('\t'.join(hd) + '\n')
    for i, nt in enumerate(nts):
        row = [label(i, nt), nt['cap'], nt['rel'] or '問わない', str(nt['n']), str(nt['n0']), cell(fullD[i]), cell(fullA[i])]
        for v in VAR: row.append('%.3f(%s)' % (best[i][v], '種%d・%d・%s' % bestwho[(i, v)] if (i, v) in bestwho else '-'))
        for k in KS:
            for v in VAR: row.append(cell(first[(k, v, 0)].get(i)))
        for k in KS: row.append(cell(first[(k, '無', 1)].get(i)))
        for k in KS: row.append(cell(first[(k, 'B', 1)].get(i)))
        o.write('\t'.join(row) + '\n')
with open(W + 'out/q2_1783.txt', 'w', encoding='utf-8') as o:
    o.write('問い2：四半期 0（1783 年）に範囲の州を全て持つ国が在る規則（宗教・k・歯止めを問わない）\n')
    o.write('直接だけ：%d 本\n' % len(full0D))
    for i in sorted(full0D): o.write('  %s 範囲 %d 州 都 %s 宗教 %s → %s\n' % (label(i, nts[i]), nts[i]['n'], nts[i]['cap'], nts[i]['rel'] or '問わない', '・'.join(sorted(full0D[i]))))
    o.write('属国込み：%d 本（直接だけに無い物：%s）\n' % (len(full0A), ' '.join('%s→%s' % (label(i, nts[i]), '・'.join(sorted(full0A[i]))) for i in sorted(full0A) if i not in full0D) or '無し'))
    o.write('\n10 種のどこかで範囲を全て直接に持つ国が在る規則：%d 本／属国込み：%d 本／どちらも無い：%d 本\n' % (sum(1 for i in fullD if fullD[i]), sum(1 for i in fullA if fullA[i]), sum(1 for i in range(len(nts)) if not fullD.get(i) and not fullA.get(i))))
    o.write('どちらも無い：%s\n' % ' '.join(label(i, nts[i]) for i in range(len(nts)) if not fullD.get(i) and not fullA.get(i)))
    o.write('直接では無く属国込みでだけ在る：%s\n' % ' '.join('%s(%s)' % (label(i, nts[i]), cell(fullA[i])) for i in range(len(nts)) if not fullD.get(i) and fullA.get(i)))
    o.write('直接に在る：%s\n' % ' '.join('%s(%s)' % (label(i, nts[i]), cell(fullD[i])) for i in range(len(nts)) if fullD.get(i)))
with open(W + 'out/q4_pairs.txt', 'w', encoding='utf-8') as o:
    o.write('問い4：同じ名の規則の対\n')
    byn = collections.defaultdict(list); byc = collections.defaultdict(list)
    for i, nt in enumerate(nts): byn[nt['name']].append(i); byc[nt['cap']].append(i)
    for nm, l in byn.items():
        if len(l) > 1: o.write('  %s：%s\n' % (nm, ' ／ '.join('%s 範囲%d 今の必要%d 都%s' % (label(i, nts[i]), nts[i]['n'], nts[i]['n0'], nts[i]['cap']) for i in l)))
    o.write('都の州が同じで名が違う名乗り\n')
    for cp, l in byc.items():
        if len({nts[i]['name'] for i in l}) > 1: o.write('  %s：%s\n' % (cp, ' ／ '.join('%s 範囲%d' % (label(i, nts[i]), nts[i]['n']) for i in l)))
    RN = set(open(W + 'out/region_names_keep.txt', encoding='utf-8').read().split())
    o.write('範囲の名のうち keep の 10 種の rule_s に 1 度も州として出ない物\n')
    for i, nt in enumerate(nts):
        miss = [x for x in nt['rng'] if x not in RN]
        if miss: o.write('  %s：%s\n' % (label(i, nt), '・'.join(miss)))
print('ok')
