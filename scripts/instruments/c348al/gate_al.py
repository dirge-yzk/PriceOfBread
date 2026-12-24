# (2247) c348al（(2155) c328al の台本の載せ直し・判定の形は同じで数だけ m2246 で組み直した）農業労働の単位（00一覧 2 の 93）の門の台本と紙の予言。エンジンを呼ばない（計器の生 TSV だけを読む）。
# 使い方:
#   門:   python -I -X utf8 gate_al.py <基線 ins> <腕 ins> <種の起点> <種の数>
#   予言: python -I -X utf8 gate_al.py --predict <基線 ins> <種の起点> <種の数> [候補 ...]   （prodcap_s を読む・候補＝al mu1〜mu5・mu8）
# 読む表：subst_s（門 1・2・3a）・cpop_s（門 3b・無ければ〈M だけで読む〉と書いて飛ばす）・labor_s（記録）。
# 量（州 r・その年の四半期の和・10 種の和＝量の重み）：
#   T＝ssAlpha×ssLstarInst（計器が組んだ自給の労働）・K＝farmCapPerMonth＋T（取る前の能力）・
#   市場の分＝Σ farmSoldPerMonth ÷ Σ K・2a＝Σ farmCapPerMonth ÷ Σ ssFarmerSize・2b＝Σ K ÷ Σ ssFarmerSize。
#   失業率＝州ごとに (farmProducedPerMonth−farmSoldPerMonth)÷(farmProducedPerMonth＋T) を ssFarmerSize で重み（EconomyStep の農業労働の式と同じ形）。
#   3b＝cpop_s の農民の unemploymentRate を popK で重み（cpop_s の農民の行がある全ての国＝基線の種 1 では 12）。
# 腕の前の反証役の指摘で改めた（腕の前・事前登録 §12）：門 3a・3b は記録へ（作者 2026-11-16 ①）。
#   門 1 が赤でも、門 2a が緑で、市場の分が両年で基線より上なら〈お金が追いつかない下の端〉として記録に回す（判定〈緑・下の端〉）。
import sys, os, math
from collections import defaultdict

# 門の数（事前登録 measurements/m2247_20261224_prereg_al.txt で固めた。腕の後に変えない）
G1_MIN = {1783: 0.1920, 1913: 0.1630}    # 市場の分の下限（基線＋予言の上がりの半分）
G2A_MAX_1783 = 6.5663                     # 取った後の能力÷人の上限（基線＋予言の下がりの半分）
G2B_TOL = 0.1                             # 2b：基線との差の幅（両年）
G3_TOL = 0.30                             # 3：期ごとの失業率の基線との比の幅（±30%）
PERIODS = [(1783, 1819), (1820, 1859), (1860, 1899), (1900, 1950)]
YEARS = (1783, 1913)
CPOP10_NOTE = 'cpop_s の農民の行がある全ての国'
RICE_NATIONS = {'清', '日本', 'マラータ同盟'}   # 記録：米を主食にする州の T÷K（反証役の指摘 4）

def per(y):
    for i, (a, b) in enumerate(PERIODS):
        if a <= y <= b: return i
    return -1

def read_tsv(path):
    with open(path, encoding='utf-8') as f:
        h = f.readline().rstrip('\n').split('\t')
        ix = {k: i for i, k in enumerate(h)}
        for line in f:
            yield ix, line.rstrip('\n').split('\t')

def fl(x):
    try:
        v = float(x)
        return v if math.isfinite(v) else 0.0
    except ValueError:
        return 0.0

def subst_rows(d, seed):
    p = os.path.join(d, f'subst_s{seed}.tsv')
    for ix, c in read_tsv(p):
        y = int(c[ix['year']])
        size = fl(c[ix['ssFarmerSize']])
        if size <= 0: continue
        cap = fl(c[ix['farmCapPerMonth']]); sold = fl(c[ix['farmSoldPerMonth']]); prod = fl(c[ix['farmProducedPerMonth']])
        a = fl(c[ix['ssAlpha']]); ls = fl(c[ix['ssLstarInst']]); hh = fl(c[ix['ssHhat']])
        yield y, c[ix['nation']], c[ix['region']], size, cap, sold, prod, a * ls, a, hh

def agg_subst(d, s0, n, nations10=None):
    A = defaultdict(float)
    for seed in range(s0, s0 + n):
        for y, nat, reg, size, cap, sold, prod, T, a, hh in subst_rows(d, seed):
            sets = ['all'] + (['n10'] if nations10 and nat in nations10 else []) + (['rice'] if nat in RICE_NATIONS else [])
            for s in sets:
                if y in YEARS:
                    A[(s, y, 'cap')] += cap; A[(s, y, 'sold')] += sold; A[(s, y, 'T')] += T; A[(s, y, 'size')] += size
                pi = per(y)
                if pi >= 0 and prod + T > 0:
                    A[(s, 'P', pi, 'u')] += size * (prod - sold) / (prod + T); A[(s, 'P', pi, 'w')] += size
    return A

def cpop_unemp(d, s0, n):
    A = defaultdict(float); nations = set()
    for seed in range(s0, s0 + n):
        p = os.path.join(d, f'cpop_s{seed}.tsv')
        if not os.path.exists(p): return None, None
        for ix, c in read_tsv(p):
            if c[ix['className']] != '農民': continue
            k = fl(c[ix['popK']]); u = c[ix['unemploymentRate']]
            if k <= 0 or u in ('nan', '-', ''): continue
            pi = per(int(c[ix['year']]))
            if pi < 0: continue
            nations.add(c[ix['nation']])
            A[(pi, 'u')] += k * fl(u); A[(pi, 'w')] += k
    return A, nations

def labor_rec(d, s0, n):
    A = defaultdict(float)
    for seed in range(s0, s0 + n):
        p = os.path.join(d, f'labor_s{seed}.tsv')
        if not os.path.exists(p): return None
        for ix, c in read_tsv(p):
            y = int(c[ix['year']])
            if y not in YEARS: continue
            w = fl(c[ix['farmCapPerMonth']]); v = fl(c[ix['farmPriceOverMcIndex']])
            A[(y, 'v')] += w * v; A[(y, 'w')] += w
    return A

def driedfish_rec(d, s0, n):
    A = defaultdict(float)
    for seed in range(s0, s0 + n):
        p = os.path.join(d, f'prodcap_s{seed}.tsv')
        if not os.path.exists(p): return None
        for ix, c in read_tsv(p):
            if c[ix['good']] != '干物': continue
            y = int(c[ix['year']])
            if y not in YEARS: continue
            A[(y, c[ix['recipe']])] += fl(c[ix['output']])
    return A

def summary(A, s='all'):
    out = {}
    for y in YEARS:
        cap, sold, T, size = (A[(s, y, k)] for k in ('cap', 'sold', 'T', 'size'))
        K = cap + T
        out[y] = dict(market=sold / K if K else float('nan'), tk=T / K if K else float('nan'), used=(sold + T) / K if K else float('nan'),
                      g2a=cap / size if size else float('nan'), g2b=K / size if size else float('nan'))
    out['P'] = [A[(s, 'P', i, 'u')] / A[(s, 'P', i, 'w')] if A[(s, 'P', i, 'w')] else float('nan') for i in range(len(PERIODS))]
    return out

def gate(base, arm, s0, n):
    print(f'# gate_al.py 基線 {base} ・腕 {arm} ・種 {s0}〜{s0 + n - 1}')
    cb, nat10 = cpop_unemp(base, s0, n); ca, _ = cpop_unemp(arm, s0, n)
    AB = agg_subst(base, s0, n); AA = agg_subst(arm, s0, n)
    B = summary(AB); Ar = summary(AA)
    ok = True
    def line(name, v, lo, hi, base_v, gate=True):
        nonlocal ok
        g = (lo is None or v >= lo) and (hi is None or v <= hi) and math.isfinite(v)
        if gate: ok &= g
        print(f"{name}\t腕 {v:.4f}\t基線 {base_v:.4f}\t下限 {'-' if lo is None else f'{lo:.4f}'}\t上限 {'-' if hi is None else f'{hi:.4f}'}\t{('緑' if g else '赤') if gate else '記録'}")
        return g
    g1 = [line(f'門1 市場の分 {y}', Ar[y]['market'], G1_MIN[y], None, B[y]['market'], gate=False) for y in YEARS]
    g2a = line('門2a 取った後の能力÷人 1783', Ar[1783]['g2a'], None, G2A_MAX_1783, B[1783]['g2a'])
    for y in YEARS: line(f'門2b (能力＋計器の T)÷人 {y}', Ar[y]['g2b'], B[y]['g2b'] - G2B_TOL, B[y]['g2b'] + G2B_TOL, B[y]['g2b'])
    # 門 1 の判定（事前登録 §12）：閾値以上なら緑。赤でも 門 2a 緑 かつ 両年で基線より上なら〈下の端〉＝記録に回す。
    above = all(Ar[y]['market'] > B[y]['market'] for y in YEARS)
    lowend = False
    if all(g1): print('門1 判定\t緑')
    elif g2a and above: lowend = True; print('門1 判定\t緑・下の端（閾値の下・門 2a 緑・両年で基線より上＝お金が追いつかない下の端として記録）')
    else: ok = False; print('門1 判定\t赤')
    print('--- 記録（門にしない）')
    for i, (a, b) in enumerate(PERIODS):
        line(f'記録3a 失業率 全ての国 {a}-{b}', Ar['P'][i], B['P'][i] * (1 - G3_TOL), B['P'][i] * (1 + G3_TOL), B['P'][i], gate=False)
    if cb is None or ca is None:
        print(f'記録3b 失業率 {CPOP10_NOTE}\tcpop_s が無い＝この腕では読まない（M だけで読む）')
    else:
        for i, (a, b) in enumerate(PERIODS):
            bv = cb[(i, 'u')] / cb[(i, 'w')] if cb[(i, 'w')] else float('nan'); av = ca[(i, 'u')] / ca[(i, 'w')] if ca[(i, 'w')] else float('nan')
            line(f'記録3b 失業率 {CPOP10_NOTE} {a}-{b}', av, bv * (1 - G3_TOL), bv * (1 + G3_TOL), bv, gate=False)
        print(f'記録3b の母集合（基線）\t{len(nat10)} 国\t' + '・'.join(sorted(nat10)))
    Rb = summary(AB, 'rice'); Ra = summary(AA, 'rice')
    for y in YEARS:
        print(f"自給 T÷K 米の国（清・日本・マラータ同盟）{y}\t腕 {Ra[y]['tk']:.4f}\t基線 {Rb[y]['tk']:.4f}")
    fb, fa = driedfish_rec(base, s0, n), driedfish_rec(arm, s0, n)
    if fb and fa:
        for y in YEARS:
            for r in sorted(set(k[1] for k in fb if k[0] == y) | set(k[1] for k in fa if k[0] == y)):
                print(f"干物の産出 {y} {r}（prodcap_s・output の和）\t腕 {fa.get((y, r), 0.0):.4f}\t基線 {fb.get((y, r), 0.0):.4f}")
    for y in YEARS:
        print(f"自給 T÷K {y}\t腕 {Ar[y]['tk']:.4f}\t基線 {B[y]['tk']:.4f}\t使われた割合 腕 {Ar[y]['used']:.4f}\t基線 {B[y]['used']:.4f}")
    lb, la = labor_rec(base, s0, n), labor_rec(arm, s0, n)
    if lb and la:
        for y in YEARS:
            print(f"農業労働の値÷自己費用 {y}（farmPriceOverMcIndex・能力の重み）\t腕 {la[(y, 'v')] / la[(y, 'w')]:.4f}\t基線 {lb[(y, 'v')] / lb[(y, 'w')]:.4f}")
    print(f"判定\t{('全て緑・門 1 は下の端' if lowend else '全て緑') if ok else '赤あり'}")
    return ok

# ---- 紙の予言（基線の生を読み、口を替えた時の見込みを組む・需要の縮みは入れない上の端） ----
MINERAL = {'鉄鉱石', '石炭', '銅鉱', '鉛鉱', '金', '硫黄', '石灰石', '珪砂', '粘土', '原油', '錫鉱', '硝石', '銀'}
HOUSE7 = {'衣料', '家具', '酒', 'チーズ', '革製品', '製材', '紙'}
OLD = dict(mineral=0.4, rice=0.88, pm=2.0, df=1.3, rest=0.4, h7=0.4)
# 候補：農の口（鉱物・米・加工肉・干物・残り・家内工業の 7 財）と、エンジンの SubsQ が口を読むか（mu5 は 0.4 の定数で組む写し）
CANDS = {
    'base': (dict(OLD), True),
    'al':  (dict(mineral=0.4, rice=1.75, pm=2.25, df=1.5, rest=0.75, h7=0.75), True),
    'mu1': (dict(mineral=0.4, rice=0.88, pm=2.25, df=1.5, rest=0.75, h7=0.75), True),
    'mu2': (dict(mineral=0.4, rice=1.75, pm=2.25, df=1.5, rest=0.4, h7=0.4), True),
    'mu3': (dict(mineral=0.4, rice=1.75, pm=2.25, df=1.5, rest=0.75, h7=0.4), True),
    'mu4': (dict(mineral=0.75, rice=1.75, pm=2.25, df=1.5, rest=0.75, h7=0.75), True),
    'mu8': (dict(mineral=0.4, rice=1.75, pm=2.0, df=1.5, rest=0.75, h7=0.75), True),
    'mu5': (dict(mineral=0.4, rice=1.75, pm=2.25, df=1.5, rest=0.75, h7=0.75), False),
}
def port(P, good, house):
    if good in MINERAL: return P['mineral']
    if good == '米': return P['rice']
    if good == '加工肉': return P['pm']
    if good == '干物': return P['df']
    if house and good in HOUSE7: return P['h7']
    return P['rest']

def prodcap_labor(d, seed):
    # 州ごと・年ごと・財ごとの〈作った量×今の農の口〉＝市場の農業労働の買いの内訳（RGO の行と家内工業の行）
    D = defaultdict(float)
    p = os.path.join(d, f'prodcap_s{seed}.tsv')
    with open(p, encoding='utf-8') as f:
        h = f.readline().rstrip('\n').split('\t'); ix = {k: i for i, k in enumerate(h)}
        for line in f:
            if not (line.startswith('1784\t') or line.startswith('1913\t')): continue
            c = line.rstrip('\n').split('\t')
            g = c[ix['good']]; house = c[ix['recipe']] == '家内工業'
            if g in ('農業労働力', '労働力'): continue
            if not (c[ix['isRgo']] == '1' or house): continue
            out = fl(c[ix['output']])
            if out <= 0: continue
            y = 1783 if c[0] == '1784' else 1913
            D[(y, c[ix['region']], g, house)] += out
    return D

def predict(base, s0, n, cands):
    print(f'# gate_al.py --predict 基線 {base} ・種 {s0}〜{s0 + n - 1}（需要の縮みと売れ残りの埋まりは入れない・T の作物の分は残りの口の比・米の差は入れない）')
    res = {c: defaultdict(float) for c in cands}
    for seed in range(s0, s0 + n):
        D = prodcap_labor(base, seed)
        fac = {c: {} for c in cands}
        for c in cands:
            P, _ = CANDS[c]
            num = defaultdict(float); den = defaultdict(float)
            for (y, reg, g, house), out in D.items():
                o = out * port(OLD, g, house)
                num[(y, reg)] += out * port(P, g, house); den[(y, reg)] += o
            wn = defaultdict(float); wd = defaultdict(float)
            for k in den:
                fac[c][k] = num[k] / den[k] if den[k] > 0 else 1.0; wn[k[0]] += num[k]; wd[k[0]] += den[k]
            fac[c]['world'] = {y: (wn[y] / wd[y] if wd[y] else 1.0) for y in YEARS}
        for y, nat, reg, size, cap, sold, prod, T, a, hh in subst_rows(base, seed):
            if y not in YEARS: continue
            conv = 0.55 * 0.30 * hh * size * a
            crop = max(T - conv, 0.0)
            K = cap + T
            for c in cands:
                P, engine = CANDS[c]
                r = P['rest'] / OLD['rest']
                Tn = conv + crop * r
                Te = Tn if engine else T          # エンジンが取る T（mu5 は旧の口のまま）
                f = fac[c].get((y, reg), fac[c]['world'][y])
                soldn = min(sold * f, max(K - Te, 0.0))
                R = res[c]
                R[(y, 'cap')] += K - Te; R[(y, 'T')] += Tn; R[(y, 'sold')] += soldn; R[(y, 'size')] += size
                R[(y, 'prod')] += prod * f
    print('候補\t年\t市場の分\tT÷K\t使われた\t2a 取った後÷人\t2b (取った後＋計器の T)÷人')
    for c in cands:
        R = res[c]
        for y in YEARS:
            K = R[(y, 'cap')] + R[(y, 'T')]
            print(f"{c}\t{y}\t{R[(y, 'sold')] / K:.4f}\t{R[(y, 'T')] / K:.4f}\t{(R[(y, 'sold')] + R[(y, 'T')]) / K:.4f}\t{R[(y, 'cap')] / R[(y, 'size')]:.4f}\t{K / R[(y, 'size')]:.4f}")
    # 門の数（基線＋予言の上がりの半分）
    if 'base' in res and 'al' in res:
        b, a = res['base'], res['al']
        for y in YEARS:
            mb = b[(y, 'sold')] / (b[(y, 'cap')] + b[(y, 'T')]); ma = a[(y, 'sold')] / (a[(y, 'cap')] + a[(y, 'T')])
            print(f"門1 の閾値 {y}：基線 {mb:.4f}＋(予言 {ma:.4f}−基線)÷2＝{mb + (ma - mb) / 2:.4f}")
        gb = b[(1783, 'cap')] / b[(1783, 'size')]; ga = a[(1783, 'cap')] / a[(1783, 'size')]
        print(f"門2a の閾値 1783：基線 {gb:.4f}＋(予言 {ga:.4f}−基線)÷2＝{gb + (ga - gb) / 2:.4f}")
    # 候補ごとの門の当て（紙）
    print('候補ごとの紙の門（門1 両年・門2a・門2b 両年。基線は base）')
    b = res.get('base')
    for c in cands:
        R = res[c]
        m = {y: R[(y, 'sold')] / (R[(y, 'cap')] + R[(y, 'T')]) for y in YEARS}
        g2a = R[(1783, 'cap')] / R[(1783, 'size')]
        g2b = {y: (R[(y, 'cap')] + R[(y, 'T')]) / R[(y, 'size')] for y in YEARS}
        b2b = {y: (b[(y, 'cap')] + b[(y, 'T')]) / b[(y, 'size')] for y in YEARS} if b else g2b
        v1 = all(m[y] >= G1_MIN[y] for y in YEARS); v2a = g2a <= G2A_MAX_1783; v2b = all(abs(g2b[y] - b2b[y]) <= G2B_TOL for y in YEARS)
        print(f"{c}\t門1 {'緑' if v1 else '赤'}（{m[1783]:.4f}・{m[1913]:.4f}）\t門2a {'緑' if v2a else '赤'}（{g2a:.4f}）\t門2b {'緑' if v2b else '赤'}（{g2b[1783]:.4f}・{g2b[1913]:.4f}）")

if __name__ == '__main__':
    a = sys.argv[1:]
    if a and a[0] == '--predict':
        predict(a[1], int(a[2]), int(a[3]), a[4:] or list(CANDS))
    else:
        sys.exit(0 if gate(a[0], a[1], int(a[2]), int(a[3])) else 1)
