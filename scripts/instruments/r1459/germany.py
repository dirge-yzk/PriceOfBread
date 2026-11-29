# (1459) 問い3：python germany.py <種の始め> <種の終わり> <規則の名> <名乗る国>　→ out/q3_<規則の名>.txt
# 範囲の州ごとの持ち主・持ち主の州の数・持ち主の宗主を年末で読み、止めている道を 3 つに分けて数える。
import sys, collections
sys.path.insert(0, sys.path[0])
from common import *
s0, s1, RN, WHO = int(sys.argv[1]), int(sys.argv[2]), sys.argv[3], sys.argv[4]
nts = [newtype(r) for r in parse_rules()]
ri = [i for i, nt in enumerate(nts) if nt['name'] == RN and nt['src'] == 'Rules'][0]
nt = nts[ri]; rs = set(nt['rng'])
o = open(W + 'out/q3_%s.txt' % RN, 'w', encoding='utf-8')
o.write('問い3：%s 範囲 %d 州 %s 都 %s 名乗る国 %s\n' % (label(ri, nt), nt['n'], '・'.join(nt['rng']), nt['cap'], WHO))
o.write('\n(1) %s の生涯の最大（年末・都を直接持つ年だけ）\n種\t直接の州の数の最大\t直接の和の最大(年)\t＋B の最大\t＋C の最大\t＋A の最大(年)\t属国込みの州の数の最大\t全ての国での直接の和の最大(国・年)\n' % WHO)
tot = collections.Counter(); allmax = []
for s in range(s0, s1 + 1):
    m = dict(c=0, w=(0, 0), b=0, cc=0, a=(0, 0), ca=0); anyb = (0, '', 0)
    with open(W + 'out/ser_s%d.tsv' % s, encoding='utf-8') as f:
        for line in f:
            a = line.rstrip('\n').split('\t')
            if int(a[3]) != ri: continue
            yr = int(a[1]); cD, cP = int(a[6]), int(a[7]); W0, aB, aC, aA = map(float, a[8:12])
            if a[4] == '1' and W0 > anyb[0]: anyb = (W0, a[2], yr)
            if a[2] != WHO or a[4] != '1': continue
            m['c'] = max(m['c'], cD); m['ca'] = max(m['ca'], cD + cP)
            if W0 > m['w'][0]: m['w'] = (W0, yr)
            m['b'] = max(m['b'], W0 + aB); m['cc'] = max(m['cc'], W0 + aC)
            if W0 + aA > m['a'][0]: m['a'] = (W0 + aA, yr)
    o.write('%d\t%d\t%.2f(%d)\t%.2f\t%.2f\t%.2f(%d)\t%d\t%.2f(%s・%d)\n' % (s, m['c'], m['w'][0], m['w'][1], m['b'], m['cc'], m['a'][0], m['a'][1], m['ca'], anyb[0], anyb[1], anyb[2]))
    allmax.append((m['w'][0], m['b'], m['cc'], m['a'][0], m['c'], m['ca']))
o.write('10 種の最大：直接 %.2f／＋B %.2f／＋C %.2f／＋A %.2f／直接の州の数 %d／属国込みの州の数 %d。k×%d 州＝%s\n' % (
    max(x[0] for x in allmax), max(x[1] for x in allmax), max(x[2] for x in allmax), max(x[3] for x in allmax), max(x[4] for x in allmax), max(x[5] for x in allmax), nt['n'], ' '.join('%.1f→%.1f' % (k, k * nt['n']) for k in KS)))
o.write('10 種の中央：直接 %.2f／＋A %.2f\n' % (sorted(x[0] for x in allmax)[len(allmax) // 2], sorted(x[3] for x in allmax)[len(allmax) // 2]))

o.write('\n(2) 範囲の州の持ち主の形（年末・州×年の数）\n種\t%s の直接\t%s の属国の州\tうち 1 州だけの属国の都\t他の国の州\tうち 1 州だけの国の都\tうち他の宗主の属国\n' % (WHO, WHO))
holders_by_year = {}
one_cap_regions = collections.Counter(); suzs = collections.Counter(); par_by_year = {}
for s in range(s0, s1 + 1):
    ev = []
    with open(KEEP + 'dep_s%d.tsv' % s, encoding='utf-8') as f:
        f.readline()
        for line in f:
            a = line.rstrip('\n').split('\t')
            if a[0] == '2': continue
            ev.append((int(a[1]), 0 if a[0] == '3' else 1, a[5], a[6], a[3], a[4], int(a[2])))
    ev.sort(key=lambda e: (e[0], e[1]))
    par = {}; ei = 0
    cnt = collections.Counter(); cur = None; nreg = collections.Counter(); own = {}
    def flush(q):
        global ei
        while ei < len(ev) and ev[ei][0] <= 3 * q + 2:
            e = ev[ei]; ei += 1
            if e[1] == 1: par[e[3]] = e[2]
            elif par.get(e[3]) == e[2]: del par[e[3]]
        for rg, nm in own.items():
            one = nreg[nm] == 1
            if nm == WHO: cnt['d'] += 1
            elif par.get(nm) == WHO:
                cnt['v'] += 1
                if one: cnt['v1'] += 1; one_cap_regions[rg] += 1
            else:
                cnt['o'] += 1
                if one: cnt['o1'] += 1; one_cap_regions[rg] += 1
                if nm in par: cnt['ov'] += 1; suzs[par[nm]] += 1
        holders_by_year[(s, q)] = dict(own); par_by_year[(s, 1783 + q // 4)] = dict(par)
    with open(KEEP + 'rule_s%d.tsv' % s, encoding='utf-8') as f:
        f.readline()
        for line in f:
            a = line.split('\t', 5)
            q = int(a[0])
            if q % 4 != 3: continue
            if q != cur:
                if cur is not None: flush(cur)
                cur = q; nreg = collections.Counter(); own = {}
            nreg[a[2]] += 1
            if a[3] in rs: own[a[3]] = a[2]
        flush(cur)
    o.write('%d\t%d\t%d\t%d\t%d\t%d\t%d\n' % (s, cnt['d'], cnt['v'], cnt['v1'], cnt['o'], cnt['o1'], cnt['ov']))
    tot.update(cnt)
    # (3) 道ごとの出来事
    holders = set()
    for (s2, q), ow in holders_by_year.items():
        if s2 == s: holders.update(ow.values())
    for e in ev:
        if e[1] == 1 and e[4] == 'ResolvePeace' and e[3] in holders:
            tot['dep_line_' + e[5] + ('_who' if e[2] == WHO else '_other')] += 1
        if e[1] == 1 and e[4] == 'Subjugate' and e[3] in holders:
            tot['dep_subjugate' + ('_who' if e[2] == WHO else '_other')] += 1
    with open(KEEP + 'cessp_s%d.tsv' % s, encoding='utf-8') as f:
        h = f.readline().rstrip('\n').split('\t'); iw, il, ic = h.index('winner'), h.index('loser'), h.index('loserRegionCount')
        for line in f:
            a = line.rstrip('\n').split('\t')
            if a[il] in holders:
                tot['peace_loser_holder'] += 1
                if int(a[ic]) <= 1:
                    tot['peace_loser_1region'] += 1
                    if a[iw] == WHO:
                        tot['peace_loser_1region_who'] += 1
                        pz = par_by_year.get((s, int(a[1]) - 1), {}).get(a[il])
                        tot['peace_loser_1region_who_' + ('prev_year_no_suzerain' if pz is None else 'prev_year_vassal_of_who' if pz == WHO else 'prev_year_vassal_of_other')] += 1
n = sum(tot[k] for k in ('d', 'v', 'o'))
o.write('計\t%d\t%d\t%d\t%d\t%d\t%d（州×年 %d）\n' % (tot['d'], tot['v'], tot['v1'], tot['o'], tot['o1'], tot['ov'], n))
o.write('1 州だけの国の都として数えた州（州×年）：%s\n' % ' '.join('%s=%d' % x for x in one_cap_regions.most_common()))
o.write('他の宗主の属国の宗主（州×年）：%s\n' % ' '.join('%s=%d' % x for x in suzs.most_common(8)))
o.write('\n(3) 道ごとの出来事（種 %d〜%d の和・範囲の州を 1 度でも持った国が相手）\n' % (s0, s1))
for k in sorted(tot):
    if k.startswith('dep_') or k.startswith('peace_'): o.write('%s\t%d\n' % (k, tot[k]))
o.close(); print('ok')
