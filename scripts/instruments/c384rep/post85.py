# 85 回目の本番の畳む台本（段 0 の post81.py に、国ごとの害の線を置いた 4 国の州ごとの飢えの死 reg を足しただけ）：生の表を、種×年×国の小さい表へ畳む。python3 post85.py <生の置き場> <先の場所> [種,種…]
#   年は番号から出す（1783＋四半期÷4・1783＋(月−1)÷12）。助走（番号が負・0 以下の月）は入れない。生の表の年の札は使わない（nationgood_s だけは札が本当の年）。
#   fis 種×年×国：月の数・月初の国庫が負の月の数・その月の〈負の国庫÷歳入〉の和（negShare）・歳入が正でない負の月（negNoRev）・切り下げ・借り・足りない月・歳入・請求・賠償などの受けと払い（区分〈戦費〉の正と負）・利払い・不履行の数（その年の最後の値）・月初の国庫の最小
#   nat 種×年×国：四半期の数・人口・兵・食の届き（人口の重み）・実の産出・専売の段の最大・3 段目の四半期・4 段目以上の四半期・甲が立った四半期・足りない月・戦争の月・年末の国債・段の上げの回数・下げの回数
#   doc 種×年×国：医者の数（千人）・診療の作った量・扶養力（どれも年の平均か和）
#   fam 種×年×国×階級：飢えの死（千人・0 は書かない）
#   rep 種×月×敗者：元の賠償の和（会議の削りの後）・現金で移った額・最初の勝者の〈払えた割合〉・勝者の数
#   reg 種×年×国×州（オーストリア・オスマン・フランス・ネーデルラントだけ）：格・人口（千人・その年の最後の四半期の末）・飢えの死（千人）＝飢えの死の在った州×年だけ
#   wld 種×四半期：国の数・人口・兵・食の届き×人口・実の産出 ／ chk 種：最後の四半期・四半期の数・月の数・数でない値の数と列
import collections as C, glob, json, math, os, re, sys
from multiprocessing import Pool
HEAD = {'fis': 's year nation months negMonths negShare negNoRev devalued borrowed shortMonths revenue claims warIn warOut interest defaults minTreasuryAtClaim',
        'nat': 's year nation quarters popK soldK foodFill gdp tierMax tier3 tier4 hits shortMonths warMonths debtEnd tierUp tierDown',
        'doc': 's year nation doctorsK careMade capacityK', 'fam': 's year nation cls famineK', 'reg': 's year nation region tier popK famineK', 'rep': 's month loser claimOrOld moved payFirst winners',
        'wld': 's q nations popK soldK foodPop gdp', 'chk': 's lastQ quarters fisMonths fisNations badN badCols'}
FOUR = ('オーストリア', 'オスマン', 'フランス', 'ネーデルラント')
def one(a):
    D, s = a; bad = C.Counter()
    def rows(t, need):
        with open(f'{D}/{t}_s{s}.tsv', encoding='utf-8-sig') as f:
            h = f.readline().rstrip('\r\n').split('\t'); I = [h.index(c) for c in need]; n = len(h)
            for l in f:
                v = l.rstrip('\r\n').split('\t')
                if len(v) != n: raise SystemExit(f'{t}_s{s} の行の列の数が違う（{len(v)}・見出しは {n}）')
                yield [v[i] for i in I]
    def num(x, c):
        try: v = float(x)
        except ValueError: v = math.nan
        if math.isfinite(v): return v
        bad[c] += 1; return 0.0
    F = {}; months = set(); fn = set()
    col = ('treasuryAtClaimStock', 'revenueBasePerMonth', 'devaluedPerMonth', 'borrowedPerMonth', 'payRateShare', 'claimTotalPerMonth', 'ledgerWarCostPerMonth', 'claimInterestPerMonth', 'defaultCount')
    for m, n, *v in rows('fiscal', ('monthIndex', 'nation', *col)):
        m = int(m)
        if m < 1: continue
        months.add(m); fn.add(n); t, r, d, b, p, c, w, i, k = (num(x, 'fiscal.' + y) for x, y in zip(v, col))
        e = F.setdefault((1783 + (m - 1) // 12, n), [0, 0, 0.0, 0, 0.0, 0.0, 0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, math.inf]); e[0] += 1
        if t < 0:
            e[1] += 1
            if r > 0: e[2] += -t / r
            else: e[3] += 1
        e[4] += d; e[5] += b; e[6] += p < 1 - 1e-12; e[7] += r; e[8] += c; e[9] += max(0.0, w); e[10] += max(0.0, -w); e[11] += i; e[12] = k; e[13] = min(e[13], t)
    N = {}; W = {}; last = -1; T = {}
    col = ('populationK', 'soldierK', 'foodMetShare', 'realGdpPerYear', 'monopolyTierEndStage', 'monopolyPushHitCount', 'payRateBelowOneMonths', 'atWarMonths', 'govDebtStock')
    for q, n, *v in rows('nation', ('quarter', 'nation', *col)):
        q = int(q)
        if q < 0: continue
        last = max(last, q); p, so, f, g, z, h, sh, wm, gd = (num(x, 'nation.' + y) for x, y in zip(v, col))
        e = N.setdefault((1783 + q // 4, n), [0, 0.0, 0.0, 0.0, 0.0, 0, 0, 0, 0, 0, 0, 0.0, 0, 0]); e[0] += 1; e[1] += p; e[2] += so; e[3] += p * f; e[4] += g; e[5] = max(e[5], int(z)); e[6] += z == 3; e[7] += z >= 4; e[8] += h > 0; e[9] += int(sh); e[10] += int(wm); e[11] = gd
        o = T.get(n)
        if o and o[0] == q - 1: e[12] += z > o[1]; e[13] += z < o[1]
        T[n] = (q, z); w = W.setdefault(q, [0, 0.0, 0.0, 0.0, 0.0]); w[0] += 1; w[1] += p; w[2] += so; w[3] += p * f; w[4] += g
    A = C.defaultdict(float); H = {}
    for q, n, c, k, d, ph in rows('clsflow', ('quarter', 'nation', 'className', 'sizeK', 'deathsFamineK', 'phase')):
        q = int(q)
        if q < 0 or ph != '0': continue
        y = 1783 + q // 4; x = num(d, 'clsflow.famine')
        if x: A[y, n, c] += x
        if c == '医者': H.setdefault((y, n), [0.0, 0.0, 0.0])[0] += num(k, 'clsflow.size') / 4
    for y, n, g, m in rows('nationgood', ('year', 'nation', 'good', 'producedQty')):
        if g == '医療' and int(y) >= 1783: H.setdefault((int(y), n), [0.0, 0.0, 0.0])[1] += num(m, 'nationgood.made')
    for q, n, c in rows('anchor', ('quarter', 'nation', 'capacity')):
        if int(q) >= 0: H.setdefault((1783 + int(q) // 4, n), [0.0, 0.0, 0.0])[2] += num(c, 'anchor.capacity') / 4
    RG = {}
    for q, n, g, ti, p, d in rows('popclose', ('quarter', 'nation', 'region', 'tier', 'populationK', 'deathsFamineK')):
        if int(q) < 0 or n not in FOUR: continue
        x = num(d, 'popclose.famine'); e = RG.setdefault((1783 + int(q) // 4, n, g), [ti, 0.0, 0.0]); e[0] = ti; e[1] = num(p, 'popclose.pop'); e[2] += x
    R = []
    if os.path.exists(f'{D}/cpeace_s{s}.tsv'):
        for m, n, new, sh, mv, fa in rows('cpeace', ('month', 'loser', 'repNewIndex', 'shares', 'repMovedIndex', 'repFactors')):
            S = [x.rsplit(':', 2) for x in sh.split('/')]; G = [x.split(':') for x in fa.split('/')]; c = 0.0; pay = math.nan
            for i, x in enumerate(S):
                if i < len(G) and G[i][0] != 'nan' and x[1] != 'nan':
                    c += float(x[1]) * (1 - float(G[i][0]))
                    if math.isnan(pay) and G[i][1] != 'nan': pay = float(G[i][1])
            R.append((int(m), n, num(new, 'cpeace.new') * c, num(mv, 'cpeace.moved'), -1.0 if math.isnan(pay) else pay, len(S)))   # −1＝国を持たない側だけの講和
    return s, {'fis': [(*k, *v) for k, v in sorted(F.items())], 'nat': [(*k, v[0], v[1] / v[0], v[2] / v[0], v[3] / v[1] if v[1] > 0 else 0.0, v[4] / v[0], *v[5:]) for k, v in sorted(N.items())], 'doc': [(*k, *v) for k, v in sorted(H.items())],
               'fam': [(*k, v) for k, v in sorted(A.items())], 'reg': [(*k, *v) for k, v in sorted(RG.items()) if v[2]], 'rep': R, 'wld': [(q, *w) for q, w in sorted(W.items())], 'chk': [(last, len(W), len(months), len(fn), sum(bad.values()), json.dumps(dict(bad), ensure_ascii=False)[:300] if bad else '-')]}
if __name__ == '__main__':
    D, OUT = sys.argv[1:3]; Z = sorted(int(re.search(r'_s(\d+)\.tsv$', p).group(1)) for p in glob.glob(D + '/nation_s*.tsv')); Z = [s for s in Z if len(sys.argv) < 4 or str(s) in sys.argv[3].split(',')]; assert Z, '生が無い'; os.makedirs(OUT, exist_ok=True)
    O = {t: open(f'{OUT}/{t}.tsv', 'w', encoding='utf-8', newline='\n') for t in HEAD}
    for t, f in O.items(): f.write('\t'.join(HEAD[t].split()) + '\n')
    with Pool(int(os.environ.get('POST_POOL', '4'))) as p:
        for s, R in p.imap(one, [(D, s) for s in Z]):
            for t, f in O.items(): f.write(''.join('\t'.join([str(s), *('%.12g' % x if isinstance(x, float) else str(x) for x in v)]) + '\n' for v in R[t]))
            print('種', s, {t: len(v) for t, v in R.items()}, '札', R['chk'][0], flush=True)
