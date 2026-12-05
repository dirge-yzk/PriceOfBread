# (1473) c159pr 記録の台本（読むだけ・門ではない）＝腕の前の反証役の低 3：線路の財と機関車の在庫と値段の年代の推移を、
#   その生自身の trnation_s の railGateFlag（自国の発見）で f0・f1 に分けて数える（nationgood_s・10 種）。
#   在庫が開幕（その国のその財の最初の行）の 1000 倍以上の国×年の数も数える（開幕の在庫が正の行だけ）。
#   python -X utf8 -I rec_pr.py <財,財> <名>=<フォルダ> ...（財は名前で渡す＝GoodIdGuardTests）
import sys, csv, collections, statistics
csv.field_size_limit(10**9)
YRS = (1800, 1820, 1830, 1850, 1880, 1913, 1950)
GOODS = sys.argv[1].split(',')
for arg in sys.argv[2:]:
    name, d = arg.split('=', 1)
    stk = collections.defaultdict(float); px = collections.defaultdict(list); n1000 = collections.Counter(); nrow = collections.Counter()
    for s in range(1, 11):
        gate = {}
        for r in csv.DictReader(open('%s/trnation_s%d.tsv' % (d, s), encoding='utf-8'), delimiter='\t'):
            try: gate[(int(r['year']), r['nation'])] = int(float(r['railGateFlag']))
            except ValueError: pass
        first = {}
        for r in csv.DictReader(open('%s/nationgood_s%d.tsv' % (d, s), encoding='utf-8'), delimiter='\t'):
            g = r['good']
            if g not in GOODS: continue
            try: y = int(r['year']); q = float(r['stockQty']); p = float(r['priceMeanGold'])
            except ValueError: continue
            k0 = (g, r['nation'])
            if k0 not in first: first[k0] = q
            if first[k0] > 0:
                nrow[g] += 1
                if q >= 1000 * first[k0]: n1000[g] += 1
            if y not in YRS: continue
            f = gate.get((y, r['nation']), -1)
            stk[(g, y, f)] += q
            if p > 0: px[(g, y, f)].append(p)
    print('== %s（%s）財 年 f 在庫の和 値段の中央（国×種の行）' % (name, d))
    for k in sorted(set(stk) | set(px)):
        v = px.get(k, [])
        print(k[0], k[1], 'f%d' % k[2], '%.4g' % stk.get(k, 0.0), ('%.4g' % statistics.median(v)) if v else '-', len(v))
    for g in GOODS: print('%s 在庫が開幕の 1000 倍以上の国×年 %d / %d 行' % (g, n1000[g], nrow[g]))
