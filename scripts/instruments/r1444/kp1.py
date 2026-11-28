# (1444) c155kp 読むだけ：労使の交渉 kappaSum を 州月の数・州月あたりの κ̄・分母（Bloc2 の人口）に分け、
#   参加の和（facfloor2 partK＝旗の規則 Σ N π／dcont partNewK＝Σ N max(D,M)＝旗 0 の参加）を同じ盤面で並べる。
#   使い方: python kp1.py <名=ins のフォルダ> ... [SB=種の起点] [N=種の数]   出力は標準出力（TSV の段）
import sys, os, csv
from collections import defaultdict
csv.field_size_limit(1 << 30)
sys.stdout.reconfigure(encoding='utf-8')
args = [a for a in sys.argv[1:] if '=' in a and not a.split('=')[0] in ('SB', 'N')]
opt = dict(a.split('=', 1) for a in sys.argv[1:] if a.split('=')[0] in ('SB', 'N'))
SB = int(opt.get('SB', '1')); NS = int(opt.get('N', '10'))
PER = [(1783, 1829), (1830, 1869), (1870, 1913), (1914, 1950)]
def per(y):
    for a, b in PER:
        if a <= y <= b: return f'{a}-{b}'
    return 'other'
def rows(p):
    with open(p, encoding='utf-8', newline='') as f:
        r = csv.reader(f, delimiter='\t'); h = next(r); ix = {k: i for i, k in enumerate(h)}
        for x in r:
            if len(x) == len(h): yield ix, x
SBU = ['regionMonths', 'tolMonths', 'ctrlMonths', 'kappaSum', 'massN', 'urbanMassSum', 'eligN', 'posN', 'vaSum', 'excessSum', 'wageGain', 'betaVa', 'betaNoStrikeVa', 'sSum', 'uRateSum', 'strikeSum']
FF = ['popK', 'partK', 'cellsAboveN', 'cellsAboveR', 'facSeenCount', 'factionsCount', 'facEngCount']
DC = ['partNewK', 'partDenK', 'massPopK', 'discontentMeanShare', 'militancyMeanShare', 'factionsCount']
out = {}
for a in args:
    name, d = a.split('=', 1)
    S = defaultdict(lambda: defaultdict(float)); seeds = 0
    nat = defaultdict(lambda: defaultdict(float))
    for s in range(SB, SB + NS):
        p = os.path.join(d, f'sbu_s{s}.tsv')
        if not os.path.exists(p): continue
        seeds += 1
        for ix, x in rows(p):
            y = int(x[ix['year']]); k = per(y)
            for c in SBU:
                v = float(x[ix[c]]); S['all'][c] += v; S[k][c] += v
            n = x[ix['nation']]
            if n in ('イギリス', 'プロイセン', 'アメリカ', 'フランス'):
                dec = (y // 10) * 10
                for c in ('regionMonths', 'kappaSum', 'massN', 'wageGain', 'vaSum', 'betaVa', 'eligN', 'sSum', 'uRateSum'):
                    nat[(n, dec)][c] += float(x[ix[c]])
                nat[(n, dec)]['law'] += float(x[ix['law']]); nat[(n, dec)]['suf'] += float(x[ix['suffrage']]); nat[(n, dec)]['q'] += 1
        # facfloor2 と dcont を同じ（種・四半期・国）で突き合わせる
        ff = {}
        pf = os.path.join(d, f'facfloor2_s{s}.tsv')
        if os.path.exists(pf):
            for ix, x in rows(pf):
                k = per(int(x[ix['year']]))
                for c in FF:
                    v = float(x[ix[c]]); S['ff_' + 'all'][c] += v; S['ff_' + k][c] += v
                S['ff_all']['rows'] += 1; S['ff_' + k]['rows'] += 1
                ff[(x[ix['quarter']], x[ix['nation']])] = float(x[ix['partK']])
        pd = os.path.join(d, f'dcont_s{s}.tsv')
        if os.path.exists(pd):
            for ix, x in rows(pd):
                key = (x[ix['quarter']], x[ix['nation']])
                if key not in ff: continue
                k = per(int(x[ix['year']]))
                mp = float(x[ix['massPopK']])
                vals = {'partNewK': float(x[ix['partNewK']]), 'partDenK': float(x[ix['partDenK']]), 'partK_ff': ff[key],
                        'massD': mp * float(x[ix['discontentMeanShare']] or 0), 'massM': mp * float(x[ix['militancyMeanShare']] or 0), 'massPopK': mp,
                        'dcFactions': float(x[ix['factionsCount']])}
                for c, v in vals.items():
                    if v == v: S['dc_all'][c] += v; S['dc_' + k][c] += v
                S['dc_all']['rows'] += 1; S['dc_' + k]['rows'] += 1
    out[name] = (seeds, S, nat)
names = list(out)
print('## 1 kappaSum の分解（種の和）：kappaSum＝州月×κ̄。κ̄＝kappaSum÷州月。den̄＝massN÷州月（千人）')
print('arm\tseeds\tperiod\tkappaSum\tregionMonths\ttolMonths\tctrlMonths\tkbar\tdenbar\twageGain\teligN\tbetaVa/vaSum\tsMean\tuMean')
for n in names:
    seeds, S, _ = out[n]
    for k in ['all'] + [f'{a}-{b}' for a, b in PER]:
        t = S[k]; rm = t['regionMonths']; el = t['eligN']
        print(f"{n}\t{seeds}\t{k}\t{t['kappaSum']:.1f}\t{rm:.0f}\t{t['tolMonths']:.0f}\t{t['ctrlMonths']:.0f}\t{t['kappaSum']/rm if rm else 0:.5f}\t{t['massN']/rm if rm else 0:.2f}\t{t['wageGain']:.4g}\t{el:.0f}\t{t['betaVa']/t['vaSum'] if t['vaSum'] else 0:.5f}\t{t['sSum']/el if el else 0:.4f}\t{t['uRateSum']/el if el else 0:.4f}")
print()
print('## 2 参加の和（facfloor2 の行の和・千人×四半期）と勢力の数（行あたり）')
print('arm\tperiod\trows\tpartK/popK\tcellsAboveN\tcellsAboveR\tfacSeen\tfactions\tfacEng')
for n in names:
    _, S, _ = out[n]
    for k in ['all'] + [f'{a}-{b}' for a, b in PER]:
        t = S['ff_' + k]; r = t['rows'] or 1
        print(f"{n}\t{k}\t{t['rows']:.0f}\t{t['partK']/t['popK'] if t['popK'] else 0:.5f}\t{t['cellsAboveN']/r:.3f}\t{t['cellsAboveR']/r:.3f}\t{t['facSeenCount']/r:.3f}\t{t['factionsCount']/r:.3f}\t{t['facEngCount']/r:.3f}")
print()
print('## 3 同じ盤面の参加：partK_ff（旗の規則）÷ partNewK（Σ N max(D,M)＝旗 0 の規則）・大衆の D̄ と M̄（dcont の四半期と突き合わせた行）')
print('arm\tperiod\trows\tpartK_ff/partNewK\tpartNewK/partDenK\tpartK_ff/partDenK\tmassDbar\tmassMbar\tdcFactions/row')
for n in names:
    _, S, _ = out[n]
    for k in ['all'] + [f'{a}-{b}' for a, b in PER]:
        t = S['dc_' + k]; r = t['rows'] or 1
        pn = t['partNewK'] or float('nan'); pd = t['partDenK'] or float('nan'); mp = t['massPopK'] or float('nan')
        print(f"{n}\t{k}\t{t['rows']:.0f}\t{t['partK_ff']/pn:.4f}\t{t['partNewK']/pd:.4f}\t{t['partK_ff']/pd:.4f}\t{t['massD']/mp:.4f}\t{t['massM']/mp:.4f}\t{t['dcFactions']/r:.2f}")
print()
print('## 4 英・普・米・仏の十年ごと（種の和）：wageGain・β の付加価値加重・κ̄・州月・法の段の平均・参政権の段の平均')
print('arm\tnation\tdecade\twageGain\tbetaVa/vaSum\tkbar\tregionMonths\tlawMean\tsufMean\tvaSum')
for n in names:
    _, _, nat = out[n]
    for (nn, dec) in sorted(nat):
        if dec < 1840: continue
        t = nat[(nn, dec)]; rm = t['regionMonths']
        print(f"{n}\t{nn}\t{dec}\t{t['wageGain']:.4g}\t{t['betaVa']/t['vaSum'] if t['vaSum'] else 0:.5f}\t{t['kappaSum']/rm if rm else 0:.5f}\t{rm:.0f}\t{t['law']/t['q']:.2f}\t{t['suf']/t['q']:.2f}\t{t['vaSum']:.4g}")
