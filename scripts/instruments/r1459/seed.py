# (1459) 種ごとの読み：python seed.py <種の始め> <種の終わり>
# 出力 out/ser_s<種>.tsv：年末（四半期%4==3）と四半期 0 の、国×規則の行。
# 列：q year nation ruleIdx capDirect relOk cntD cntDep W0 addB addC addA brake nRegions fullD fullAll relNow
import sys, collections
sys.path.insert(0, sys.path[0])
from common import *
s0, s1 = int(sys.argv[1]), int(sys.argv[2])
nts = [newtype(r) for r in parse_rules()]
byreg = collections.defaultdict(list)
for i, nt in enumerate(nts):
    for x in nt['rng']: byreg[x].append(i)

def col(h, name): return h.index(name)

def load_deps(s):
    ev = []
    final = None
    with open(KEEP + 'dep_s%d.tsv' % s, encoding='utf-8') as f:
        h = f.readline().rstrip('\n').split('\t')
        for line in f:
            a = line.rstrip('\n').split('\t')
            if a[0] == '2': final = int(a[15]); continue
            ev.append((int(a[1]), 0 if a[0] == '3' else 1, a[5], a[6]))
    ev.sort(key=lambda e: (e[0], e[1]))   # 同じ月は外しを先に
    return ev, final

def run(s):
    ev, final = load_deps(s)
    par = {}; ei = 0
    def advance(month):
        nonlocal ei
        while ei < len(ev) and ev[ei][0] <= month:
            _, kind, suz, dep = ev[ei]; ei += 1
            if kind == 1: par[dep] = suz
            elif par.get(dep) == suz: del par[dep]
    # 宗教（国の今の札）
    relq = {}
    with open(KEEP + 'labeltier_s%d.tsv' % s, encoding='utf-8') as f:
        h = f.readline().rstrip('\n').split('\t'); ir = col(h, 'powerReligion')
        for line in f:
            a = line.split('\t', ir + 1)
            q = int(a[0])
            if q % 4 == 3 or q == 0: relq[(q, a[2])] = a[ir]
    # 外国の区分の一番上の国
    topk = {}
    with open(KEEP + 'rulepower_s%d.tsv' % s, encoding='utf-8') as f:
        h = f.readline().rstrip('\n').split('\t'); it = col(h, 'foreignTopKey')
        iD, i0, i2 = col(h, 'directKm'), col(h, 'nowRule0Share'), col(h, 'nowRule2Share'); data0 = {}
        for line in f:
            a = line.split('\t', it + 1)
            q = int(a[0])
            if q == 0:   # 四半期 0 は rule_s が計器の国だけ＝全ての国が出る rulepower から読む（都＝directKm が nan の州）
                r = line.rstrip('\n').split('\t')
                km = r[iD]
                data0.setdefault(r[2], []).append((r[3], r[4], float(r[5]), float(r[i0]), float(r[i2]), 0.0 if km == 'nan' else float(km)))
            if (q % 4 == 3 or q == 0) and a[it]: topk[(q, a[2], a[3])] = a[it]
    out = open(W + 'out/ser_s%d.tsv' % s, 'w', encoding='utf-8')
    depout = open(W + 'out/depreg_s%d.tsv' % s, 'w', encoding='utf-8')
    def flush(q, yr, data):
        advance(0 if q == 0 else 3 * q + 2)
        deps = collections.defaultdict(list)
        for d_, s_ in par.items():
            if d_ in data and s_ in data: deps[s_].append(d_)
        for nm, regs in data.items():
            # regs: (region, tier, pop, state, foreign, capdist)
            ci = min(range(len(regs)), key=lambda k: regs[k][5])
            capn = regs[ci][0]
            own = {x[0]: x for x in regs}
            cl = LM.get(capn)
            home = [x for x in regs if LM.get(x[0]) == cl] if cl is not None else regs
            gall = sum(x[3] for x in home)
            dreg = {}
            for d_ in deps.get(nm, []):
                for x in data[d_]:
                    sub = x[4] if topk.get((q, d_, x[0])) == nm else 0.0
                    dreg[x[0]] = (x[3], sub, len(data[d_]), d_)
                    if byreg.get(x[0]): depout.write('%d\t%d\t%s\t%s\t%s\t%.4f\t%.4f\t%d\t%s\n' % (q, yr, nm, d_, x[0], x[3], sub, len(data[d_]), topk.get((q, d_, x[0]), '')))
            rel = relq.get((q, nm), '')
            cand = set()
            for x in list(own) + list(dreg): cand.update(byreg.get(x, ()))
            for i in sorted(cand):
                nt = nts[i]
                capD = nt['cap'] in own
                W0 = 0.0; cntD = 0; cntDep = 0; aB = aC = aA = 0.0; gin = 0.0
                for x in nt['rng']:
                    if x in own: W0 += own[x][3]; cntD += 1
                    elif x in dreg:
                        st, sub, _, _ = dreg[x]; cntDep += 1; aB += st * sub; aC += sub; aA += st
                rs = set(nt['rng'])
                gin = sum(x[3] for x in home if x[0] in rs)
                fullAll = cntD + cntDep == nt['n']
                if not capD and not fullAll: continue
                relok = nt['rel'] is None or fam(rel) == nt['rel']
                out.write('%d\t%d\t%s\t%d\t%d\t%d\t%d\t%d\t%.4f\t%.4f\t%.4f\t%.4f\t%.4f\t%d\t%d\t%d\t%s\n' % (
                    q, yr, nm, i, 1 if capD else 0, 1 if relok else 0, cntD, cntDep, W0, aB, aC, aA,
                    gin / gall if gall > 0 else 0, len(regs), 1 if cntD == nt['n'] else 0, 1 if fullAll else 0, rel))
    flush(0, 1783, data0)
    cur = None; data = {}
    with open(KEEP + 'rule_s%d.tsv' % s, encoding='utf-8') as f:
        h = f.readline().rstrip('\n').split('\t')
        iS, iF, iK, iP = col(h, 'ruleStateShare'), col(h, 'ruleForeignShare'), col(h, 'capitalDistanceKm'), col(h, 'popK')
        for line in f:
            a = line.split('\t', iK + 1)
            q = int(a[0])
            if q % 4 != 3: continue
            if q != cur:
                if cur is not None: flush(cur, 1783 + cur // 4, data)
                cur = q; data = {}
            data.setdefault(a[2], []).append((a[3], a[4], float(a[iP]), float(a[iS]), float(a[iF]), float(a[iK])))
        flush(cur, 1783 + cur // 4, data)
    out.close(); depout.close()
    print('種', s, '属国の行', len(ev), '終わりのリンク 計器', final, '台本', len(par), flush=True)

for s in range(s0, s1 + 1): run(s)
