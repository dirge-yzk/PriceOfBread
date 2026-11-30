# (1467) c158is 読むだけ：種ごとに 国×四半期 の 1 表へ結ぶ。引数 <raw> <out> <種の始め> <種の終わり>
import sys, csv, os, collections
raw, out, s0, s1 = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
csv.field_size_limit(1 << 30)
ELITE = {'資本家', '技師', '教師', '官僚', '医者', '商人'}   # CapitalMarket.IsInvestor（兵士でない近代エリート）＝flow_s の CapitalMarket の行の階級と一致
CAP = '資本家'
FLOWKEYS = [('CapitalMarket.cs', '89', 'take'), ('CapitalMarket.cs', '96', 'give'), ('CapitalMarket.cs', '105', 'take'), ('CapitalMarket.cs', '109', 'take'),
            ('CapitalMarket.cs', '124', 'give'), ('CapitalMarket.cs', '157', 'take'), ('CapitalMarket.cs', '168', 'give'), ('CapitalMarket.cs', '195', 'give'),
            ('Credit.cs', '81', 'give'), ('Credit.cs', '82', 'take'), ('Simulation.cs', '2491', 'give')]
def rd(t, s):
    p = os.path.join(raw, f'{t}_s{s}.tsv')
    return csv.DictReader(open(p, encoding='utf-8', newline=''), delimiter='\t')
def f(x):
    try: return float(x)
    except Exception: return float('nan')
for s in range(s0, s1 + 1):
    R = collections.defaultdict(dict)
    for x in rd('divhost', s):
        q = int(x['quarter'])
        if q < 1: continue
        R[(q, x['nation'])].update(year=x['year'], fx=x['fxRate'], fci=x['fci'], invSav=x['invSav'], invSavAfter=x['invSavAfter'], divReq=x['divReqIndex'], divPaid=x['paidIndex'], invN=x['investorCount'], rent3=x['rentMonth3'])
    for x in rd('cpwdft', s):
        q = int(x['quarter'])
        if q < 1: continue
        f0, f1, f2 = f(x['fciBeforeFlight']), f(x['fciAtCoupon']), f(x['fciAfterWriteDown'])
        R[(q, x['nation'])].update(cred=x['credit'], fci0=repr(f0), flightReq=repr(f0 - f1), writeDown=repr(f1 - f2))
    for x in rd('nation', s):
        q = int(x['quarter'])
        if q < 1: continue
        R[(q, x['nation'])].update(year=x['year'], gdpY=x['nominalGdpPerYear'], fciEnd=x['foreignCapitalIn'], abroad=x['capitalAbroad'], popK=x['populationK'],
                                   repCap=x['creditRepayableCapMeanStock'], resCap=x['creditReserveCapMeanStock'], judged=x['creditJudgedDaysCount'], repBound=x['creditRepayableBoundDaysCount'])
    for x in rd('mintcap', s):
        q = int(x['q'])
        if q < 1: continue
        R[(q, x['nation'])].update(loans=x['loans'], loansHh=x['loansHousehold'])
    for x in rd('capcol', s):
        q = int(x['quarter'])
        if q < 1: continue
        R[(q, x['nation'])].update(regions=x['regions'], homeRegions=x['homeRegions'])
    acc = collections.defaultdict(lambda: [0.0] * 8)
    for x in rd('class', s):
        t = x['time']
        if not t.startswith('q'): continue
        q = int(t[1:])
        if q < 1: continue
        a = acc[(q, x['nation'])]
        sv, en, pd_, sz = f(x['savingsStock']), f(x['earnedPerMonth']), f(x['paidPerMonth']), f(x['sizeK'])
        if x['className'] in ELITE:
            a[0] += max(0.0, sv); a[1] += en; a[2] += pd_
        if x['className'] == CAP:
            a[3] += sz; a[4] += sv; a[5] += en; a[6] += pd_
        a[7] += max(0.0, sv)
    for k, a in acc.items():
        R[k].update(eliteSavEnd=repr(a[0]), eliteEarnedM=repr(a[1]), elitePaidM=repr(a[2]), capK=repr(a[3]), capSavEnd=repr(a[4]), capEarnedM=repr(a[5]), capPaidM=repr(a[6]), allSavEnd=repr(a[7]))
    fl = collections.defaultdict(lambda: collections.defaultdict(float))
    for x in rd('flow', s):
        k = (x['sourceFile'], x['sourceLine'], x['kind'])
        if k not in FLOWKEYS: continue
        q = int(x['quarter'])
        if q < 1: continue
        name = 'fl_' + k[0].split('.')[0][:3] + k[1]
        fl[(q, x['nation'])][name] += f(x['amountPerMonth'])            # 四半期の月平均（和÷月数）＝×3 で四半期の和
        if x['className'] == CAP if 'className' in x else x['classId'] == '3':
            fl[(q, x['nation'])][name + '_cap'] += f(x['amountPerMonth'])
    for k, d in fl.items():
        R[k].update({a: repr(b) for a, b in d.items()}); R[k]['flow9'] = '1'
    cols = ['year', 'fx', 'cred', 'fci0', 'flightReq', 'fci', 'invSav', 'invSavAfter', 'divReq', 'divPaid', 'writeDown', 'invN', 'rent3', 'gdpY', 'fciEnd', 'abroad', 'popK',
            'repCap', 'resCap', 'judged', 'repBound', 'loans', 'loansHh', 'regions', 'homeRegions', 'eliteSavEnd', 'eliteEarnedM', 'elitePaidM', 'capK', 'capSavEnd', 'capEarnedM', 'capPaidM', 'allSavEnd', 'flow9']
    fcols = []
    for k in FLOWKEYS:
        n = 'fl_' + k[0].split('.')[0][:3] + k[1]; fcols += [n, n + '_cap']
    with open(os.path.join(out, f'join_s{s}.tsv'), 'w', encoding='utf-8', newline='') as o:
        o.write('seed\tquarter\tnation\t' + '\t'.join(cols + fcols) + '\n')
        for (q, nat) in sorted(R):
            d = R[(q, nat)]
            if 'invSav' not in d: continue
            o.write(f'{s}\t{q}\t{nat}\t' + '\t'.join(d.get(c, '') for c in cols + fcols) + '\n')
    print('seed', s, 'rows', sum(1 for k in R if 'invSav' in R[k]), flush=True)
