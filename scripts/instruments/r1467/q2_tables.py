# (1467) c158is 読むだけ：join_s<種>.tsv から問い 1〜5 の表。引数 <raw（使わない・形をそろえる）> <out> <種の始め> <種の終わり>
import sys, csv, os, collections, statistics as st
raw, out, s0, s1 = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
KROSTER = {('ペルシャ', 4), ('ペルシャ', 5), ('ペルシャ', 7), ('オヨ帝国', 3), ('オヨ帝国', 4), ('オヨ帝国', 8), ('ボルヌ帝国', 1), ('朝鮮', 3), ('マイソール', 4), ('ネパール', 7), ('モロッコ', 8)}   # m1439 の名簿（m1445 の report.txt）・m1462 では取り直していない
def f(x):
    try: return float(x)
    except Exception: return float('nan')
def med(v): return st.median(v) if v else float('nan')
def pct(v, p):
    if not v: return float('nan')
    v = sorted(v); return v[min(len(v) - 1, int(p * len(v)))]
def g(x): return f'{x:.4g}'
rows = []
names = set()
for s in range(s0, s1 + 1):
    for x in csv.DictReader(open(os.path.join(out, f'join_s{s}.tsv'), encoding='utf-8', newline=''), delimiter='\t'):
        d = {k: (f(v) if k not in ('nation',) else v) for k, v in x.items()}
        d['seed'] = s; d['q'] = int(x['quarter']); d['year'] = int(x['year']) if x['year'] else 0
        for k in ('flightReq', 'writeDown', 'fci0'):
            if d[k] != d[k]: d[k] = 0.0 if k != 'fci0' else d['fci']      # cpwdft は逃避も落としも無い国の行を書かない＝0
        d['K'] = (x['nation'], s) in KROSTER
        d['F9'] = x['flow9'] == '1'
        rows.append(d); names.add(x['nation'])
knames = {n for n, _ in KROSTER}
print('rows', len(rows), 'nations', len(names), 'K names missing', knames - names)
def era(y): return 'a1784_1869' if y < 1870 else 'b1870_1950'
def emptied(d): return d['invSav'] > 0 and d['invSavAfter'] <= 1e-9 * d['invSav']
def flightPaid(d):
    # 逃避で実際に取れた額：計器の 9 国は flow_s の CapitalMarket.cs:105（四半期の月平均×3）・他は 配当の時点の貯蓄＞0 なら請求の全額、0 なら不明（上限＝請求）
    if d['F9'] and d['fl_Cap105'] == d['fl_Cap105']: return -3.0 * d['fl_Cap105'], 'exact'
    if d['F9']: return 0.0, 'exact'
    if d['invSav'] > 0: return d['flightReq'], 'full'
    return float('nan'), 'unknown'
# ---- 問い 1：群×時代
T = collections.defaultdict(lambda: collections.defaultdict(float)); L = collections.defaultdict(lambda: collections.defaultdict(list))
PN = collections.defaultdict(lambda: collections.defaultdict(float)); PL = collections.defaultdict(lambda: collections.defaultdict(list))
for d in rows:
    grps = ['all'] + (['typeK'] if d['K'] else []) + (['flow9'] if d['F9'] else ['other52'])
    e = era(d['year']); fx = d['fx']; gq = d['gdpY'] / 4.0
    fp, how = flightPaid(d)
    inc = d['eliteEarnedM'] * 3.0
    keys = [(gname, ee) for gname in grps for ee in (e, 'all')]
    for tab, lst, ks in ((T, L, keys), (PN, PL, [(d['nation'], ee) for ee in (e, 'all')] + ([(d['nation'] + '#s' + str(d['seed']), ee) for ee in (e, 'all')] if d['K'] else []))):
        for k in ks:
            a = tab[k]; a['n'] += 1
            a['regQ'] += d['regions'] if d['regions'] == d['regions'] else 0
            if d['fci'] > 0: a['nFci'] += 1
            if d['invSav'] > 0: a['nPos'] += 1
            if emptied(d): a['nEmpt'] += 1; a['regQEmpt'] += d['regions'] if d['regions'] == d['regions'] else 0
            if d['invSav'] <= 0:
                a['nZeroAtDiv'] += 1
                if d['flightReq'] > 1e-9: a['nZeroAtDivFlight'] += 1
                if d['divReq'] > 1e-9: a['nZeroAtDivClaim'] += 1
            if d['eliteSavEnd'] == d['eliteSavEnd']:
                a['nCls'] += 1
                if d['eliteSavEnd'] <= 0: a['nEliteEnd0'] += 1
                if d['capK'] > 0:
                    a['nCap'] += 1
                    if d['capSavEnd'] <= 0: a['nCapEnd0'] += 1
            a['divReqG'] += d['divReq'] * fx; a['divPaidG'] += d['divPaid'] * fx; a['flReqG'] += d['flightReq'] * fx; a['wdG'] += d['writeDown'] * fx
            if fp == fp: a['flPaidG'] += fp * fx
            else: a['flUnknownReqG'] += d['flightReq'] * fx; a['nFlUnknown'] += 1
            a['gdpQG'] += gq * fx if gq == gq else 0
            if d['fci'] > 0 and gq > 0:
                lst[k]['fciGdp'].append(d['fci'] / d['gdpY'])
                if inc > 0:
                    lst[k]['reqInc'].append((d['divReq'] + d['flightReq']) / inc)
                    if fp == fp: lst[k]['paidInc'].append((d['divPaid'] + fp) / inc)
                elif inc == inc: a['nIncLe0'] += 1
                if emptied(d) and inc > 0: lst[k]['reqIncEmpt'].append((d['divReq'] + d['flightReq']) / inc)
                lst[k]['flRateQ'].append(d['flightReq'] / d['fci0'] if d['fci0'] > 0 else 0.0)
                lst[k]['divPaidRateY'].append(4.0 * d['divPaid'] / d['fci'])
                lst[k]['divReqRateQ'].append(d['divReq'] / d['fci'])
H = ['key', 'era', 'n', 'nFci', 'nPos', 'nEmpt', 'emptShareOfPos', 'emptShareOfAll', 'nZeroAtDiv', 'nZeroAtDivClaim', 'nZeroAtDivFlight', 'regQ', 'regQEmpt', 'nCls', 'nEliteEnd0', 'nCap', 'nCapEnd0',
     'divReqG', 'divPaidG', 'flReqG', 'flPaidG', 'flUnknownReqG', 'wdG', 'divPaidOverGdp', 'flPaidOverGdp', 'fciGdpMed', 'fciGdpP90', 'divReqRateQMed', 'divPaidRateYMed', 'flRateQMed', 'flRateQP90',
     'reqIncMed', 'reqIncP90', 'paidIncMed', 'paidIncP90', 'reqIncEmptMed', 'nIncLe0']
def dump(path, tab, lst, order):
    with open(os.path.join(out, path), 'w', encoding='utf-8', newline='') as o:
        o.write('\t'.join(H) + '\n')
        for k in order:
            a = tab[k]; l = lst[k]
            v = [k[0], k[1], a['n'], a['nFci'], a['nPos'], a['nEmpt'], a['nEmpt'] / a['nPos'] if a['nPos'] else float('nan'), a['nEmpt'] / a['n'] if a['n'] else float('nan'), a['nZeroAtDiv'], a['nZeroAtDivClaim'], a['nZeroAtDivFlight'],
                 a['regQ'], a['regQEmpt'], a['nCls'], a['nEliteEnd0'], a['nCap'], a['nCapEnd0'], a['divReqG'], a['divPaidG'], a['flReqG'], a['flPaidG'], a['flUnknownReqG'], a['wdG'],
                 a['divPaidG'] / a['gdpQG'] if a['gdpQG'] else float('nan'), a['flPaidG'] / a['gdpQG'] if a['gdpQG'] else float('nan'),
                 med(l['fciGdp']), pct(l['fciGdp'], 0.9), med(l['divReqRateQ']), med(l['divPaidRateY']), med(l['flRateQ']), pct(l['flRateQ'], 0.9),
                 med(l['reqInc']), pct(l['reqInc'], 0.9), med(l['paidInc']), pct(l['paidInc'], 0.9), med(l['reqIncEmpt']), a['nIncLe0']]
            o.write('\t'.join(g(x) if isinstance(x, float) else str(x) for x in v) + '\n')
dump('q2_t1_groups.tsv', T, L, sorted(T))
dump('q2_t1_nations.tsv', PN, PL, sorted(PN, key=lambda k: (k[1], -(PN[k]['nEmpt'] / PN[k]['nPos'] if PN[k]['nPos'] else -1))))
# ---- 問い 2：配当の枝・受け取る国（対外資産の金建ての取り分）・外資の残高の増減
br = collections.Counter()
for d in rows:
    if d['fci'] > 0:
        r = d['divReq'] / d['fci']
        br['old(=0.02×fci)' if abs(r - 0.02) < 1e-9 else 'other'] += 1
own = collections.defaultdict(float); host = collections.defaultdict(float); tot = collections.defaultdict(float); toth = collections.defaultdict(float)
for d in rows:
    if d['year'] < 1870: continue
    if d['abroad'] == d['abroad']: own[d['nation']] += d['abroad'] * d['fx']; tot[(d['seed'], d['q'])] += 0; 
    host[d['nation']] += d['fci'] * d['fx']
so = sum(own.values()); sh = sum(host.values())
with open(os.path.join(out, 'q2_t2_rate_dest.txt'), 'w', encoding='utf-8') as o:
    o.write(f'配当の枝（fci＞0 の国×四半期）：{dict(br)}\n')
    o.write('1870〜1950 の対外資産（capitalAbroad×fx・四半期の末）の和の取り分＝配当と逃避の受け取りの重み（CapitalMarket.cs:121）\n')
    for n, v in sorted(own.items(), key=lambda t: -t[1])[:12]: o.write(f'  owner\t{n}\t{v / so:.4f}\n')
    o.write('1870〜1950 の外資の残高（fci×fx・配当の時点）の和の取り分\n')
    for n, v in sorted(host.items(), key=lambda t: -t[1])[:15]: o.write(f'  host\t{n}\t{v / sh:.4f}\n')
    # 残高の増減：四半期ごとに 流入＝fci(次)−fci(今の落としの後)
    bykey = {(d['seed'], d['nation'], d['q']): d for d in rows}
    infl = fl = wd = 0.0; n9 = collections.defaultdict(float)
    for (s, n, q), d in bykey.items():
        nx = bykey.get((s, n, q + 1))
        fl += d['flightReq'] * d['fx']; wd += d['writeDown'] * d['fx']
        if nx is not None:
            after = d['fci0'] - d['flightReq'] - d['writeDown']
            infl += max(0.0, nx['fci0'] - after) * d['fx']
        if d['F9']:
            for k in ('fl_Cap89', 'fl_Cap96', 'fl_Cap105', 'fl_Cap109', 'fl_Cap124', 'fl_Cap157', 'fl_Cap168', 'fl_Cap195', 'fl_Cre81', 'fl_Cre82', 'fl_Sim2491'):
                if d[k] == d[k]: n9[k] += 3.0 * d[k] * d['fx']
                if d[k + '_cap'] == d[k + '_cap']: n9[k + '_cap'] += 3.0 * d[k + '_cap'] * d['fx']
    o.write(f'外資の残高の出入り（全ての国・全ての種・金建ての和）：流入 {infl:.6g}・逃避で減る {fl:.6g}・未払いの配当の落とし {wd:.6g}\n')
    o.write('計器の 9 国の flow_s の和（金建て・四半期の和・take は負）：\n')
    for k in sorted(n9): o.write(f'  {k}\t{n9[k]:.6g}\n')
# ---- 問い 3：Credit（計器の 9 国は flow・全ての国は loans と返せる額）
C = collections.defaultdict(lambda: collections.defaultdict(float))
for d in rows:
    for k in [(d['nation'] if d['F9'] or d['K'] else ('typeK外の他' if not d['K'] else ''), era(d['year'])), ('ALL', era(d['year']))] + ([('typeK', era(d['year']))] if d['K'] else []):
        a = C[k]; a['n'] += 1
        if d['loans'] == d['loans']:
            a['nL'] += 1
            if d['loans'] > 1e-9: a['nLoansPos'] += 1
            if d['repCap'] == d['repCap'] and d['repCap'] <= 1e-9: a['nRep0'] += 1; a['nRep0LoansPos'] += 1 if d['loans'] > 1e-9 else 0
            if d['judged'] > 0 and d['repBound'] >= d['judged']: a['nRepBoundAll'] += 1
            a['loansSum'] += d['loans']; a['gdpSum'] += d['gdpY'] if d['gdpY'] == d['gdpY'] else 0
        if d['F9']:
            for kk in ('fl_Cre81', 'fl_Cre82', 'fl_Sim2491', 'fl_Sim2491_cap'):
                if d[kk] == d[kk]: a[kk] += 3.0 * d[kk]
            a['capEarnQ'] += 3.0 * d['capEarnedM'] if d['capEarnedM'] == d['capEarnedM'] else 0
            a['capEarnPosQ'] += 3.0 * max(0.0, d['capEarnedM']) if d['capEarnedM'] == d['capEarnedM'] else 0
with open(os.path.join(out, 'q2_t3_credit.tsv'), 'w', encoding='utf-8', newline='') as o:
    hh = ['key', 'era', 'n', 'nL', 'nLoansPos', 'nRep0', 'nRep0LoansPos', 'nRepBoundAll', 'loansMeanOverGdpY', 'creditGive81', 'creditTake82', 'backstop2491', 'backstop2491_cap', 'capEarnQ', 'take82OverCapEarnPos', 'backstopOverTake82']
    o.write('\t'.join(hh) + '\n')
    for k in sorted(C):
        a = C[k]
        v = [k[0], k[1], a['n'], a['nL'], a['nLoansPos'], a['nRep0'], a['nRep0LoansPos'], a['nRepBoundAll'], a['loansSum'] / a['gdpSum'] if a['gdpSum'] else float('nan'), a['fl_Cre81'], a['fl_Cre82'], a['fl_Sim2491'], a['fl_Sim2491_cap'], a['capEarnQ'],
             -a['fl_Cre82'] / a['capEarnPosQ'] if a['capEarnPosQ'] else float('nan'), a['fl_Sim2491'] / -a['fl_Cre82'] if a['fl_Cre82'] else float('nan')]
        o.write('\t'.join(g(x) if isinstance(x, float) else str(x) for x in v) + '\n')
# 型 K の国×種：10 年ごとの標本（その年の最初の四半期）
with open(os.path.join(out, 'q2_t3_ktable.tsv'), 'w', encoding='utf-8', newline='') as o:
    o.write('nation\tseed\tyear\tgdpY\tfci\tfciOverGdpY\tinvSav\tinvSavAfter\tdivReq\tdivPaid\tflightReq\tcred\tloans\trepCap\tresCap\tcapK\tcapSavEnd\tcapEarnedM\teliteSavEnd\teliteEarnedM\tallSavEnd\tabroad\n')
    seen = set()
    for d in sorted(rows, key=lambda d: (d['nation'], d['seed'], d['q'])):
        if not d['K'] or d['year'] % 10 or (d['nation'], d['seed'], d['year']) in seen: continue
        seen.add((d['nation'], d['seed'], d['year']))
        o.write('\t'.join([d['nation'], str(d['seed']), str(d['year'])] + [g(d[k]) for k in ('gdpY',)] + [g(d['fci']), g(d['fci'] / d['gdpY'] if d['gdpY'] else float('nan'))] + [g(d[k]) for k in ('invSav', 'invSavAfter', 'divReq', 'divPaid', 'flightReq', 'cred', 'loans', 'repCap', 'resCap', 'capK', 'capSavEnd', 'capEarnedM', 'eliteSavEnd', 'eliteEarnedM', 'allSavEnd', 'abroad')]) + '\n')
# ---- 突き合わせ：計器の 9 国で 四半期の末の近代エリートの貯蓄 と 配当の後の貯蓄＋その後の受け取り
chk = []
for d in rows:
    if d['F9'] and d['eliteSavEnd'] == d['eliteSavEnd'] and d['eliteSavEnd'] > 0:
        gv = sum(3.0 * d[k] for k in ('fl_Cap124', 'fl_Cap157', 'fl_Cap168', 'fl_Cap195') if d[k] == d[k])
        chk.append((d['invSavAfter'] + gv) / d['eliteSavEnd'])
print('check eliteSavEnd vs invSavAfter+gives: med', g(med(chk)), 'p10', g(pct(chk, 0.1)), 'p90', g(pct(chk, 0.9)), 'n', len(chk))
