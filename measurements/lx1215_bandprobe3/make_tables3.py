#!/usr/bin/env python3
"""lx1215 bandprobe3：agg3.py の抜き出し（out/<腕の片>_*.tsv）から集計の表を作る。

使い方：PYTHONUTF8=1 python3 -I make_tables3.py <抜き出しのフォルダ（.tsv か .tsv.gz）> <走りのフォルダ（腕の cost.txt）> <表の出力のフォルダ>
  例（枝の中で）：PYTHONUTF8=1 python3 -I make_tables3.py extracts runs tables
腕の片：E_1・E_5・E_9 → 腕 E、E1_1・E1_5・E1_9 → 腕 E1、C12a・C12b・S1・S2 はそのまま。
"""
import csv
import math
import os
import re
import sys
from collections import defaultdict

NATIONS = ['清', 'ロシア', 'オスマン', 'フランス', 'イギリス', 'プロイセン', 'オーストリア', '日本', 'アメリカ']
ARMS = {'E': ['E_1', 'E_5', 'E_9'], 'E1': ['E1_1', 'E1_5', 'E1_9'], 'C12a': ['C12a'], 'C12b': ['C12b'], 'S1': ['S1'], 'S2': ['S2']}
PAYK = ['payEdu', 'payAdmin', 'payInfra', 'payWelfare', 'paySoldier', 'payMilGoods', 'payFactoryBuild', 'paySubsidy']
PAYJ = {'payEdu': '教育', 'payAdmin': '行政', 'payInfra': '上下水道', 'payWelfare': '健康保険', 'paySoldier': '兵の給与',
        'payMilGoods': '軍需の財', 'payFactoryBuild': '工場の材料', 'paySubsidy': '補助'}
BINS = [(-40, -21), (-20, -9), (-8, -1), (0, 8), (9, 40)]
csv.field_size_limit(1 << 30)


def fnum(s):
    try:
        return float(s)
    except (TypeError, ValueError):
        return float('nan')


def read(path):
    if not os.path.exists(path) and os.path.exists(path + '.gz'):
        import gzip
        with gzip.open(path + '.gz', 'rt', encoding='utf-8', newline='') as f:
            return list(csv.DictReader(f, delimiter='\t'))
    if not os.path.exists(path):
        return []
    with open(path, encoding='utf-8', newline='') as f:
        return list(csv.DictReader(f, delimiter='\t'))


def exists(path):
    return os.path.exists(path) or os.path.exists(path + '.gz')


def g(v):
    if v is None or (isinstance(v, float) and math.isnan(v)):
        return '-'
    if isinstance(v, int):
        return str(v)
    a = abs(v)
    if a != 0 and (a >= 1e5 or a < 1e-3):
        return f'{v:.3g}'
    return f'{v:.4g}'


def med(v):
    v = sorted(x for x in v if not (math.isnan(x) or math.isinf(x)))
    n = len(v)
    if n == 0:
        return float('nan')
    return v[n // 2] if n % 2 else (v[n // 2 - 1] + v[n // 2]) / 2


def W(path, head, rows):
    with open(path, 'w', encoding='utf-8', newline='\n') as f:
        f.write('\t'.join(head) + '\n')
        for r in rows:
            f.write('\t'.join(g(x) if not isinstance(x, str) else x for x in r) + '\n')


def main():
    ext, runs, tab = sys.argv[1], sys.argv[2], sys.argv[3]
    os.makedirs(tab, exist_ok=True)
    have = {a: [p for p in parts if exists(os.path.join(ext, f'{p}_jump.tsv'))] for a, parts in ARMS.items()}
    have = {a: p for a, p in have.items() if p}
    L = lambda a, k: [r for p in have[a] for r in read(os.path.join(ext, f'{p}_{k}.tsv'))]

    # 0 番：種ごとの崩れ始めと、どの国が先に跳ねたか
    t0 = []
    jumps = {}
    for a in have:
        J = L(a, 'jump')
        byseed = defaultdict(list)
        for r in J:
            byseed[int(r['seed'])].append(r)
        for s in sorted(byseed):
            rs = byseed[s]
            q0 = rs[0]['seedQ0']
            first = {}
            for r in rs:
                if r['nation'] == '*':
                    continue
                q = int(r['q'])
                if q >= 30 and fnum(r['ratioToQ30']) > 100 and r['nation'] not in first:
                    first[r['nation']] = q
            jumps[(a, s)] = (int(q0) if q0 else None, first)
            order = sorted(first.items(), key=lambda t: t[1])
            t0.append([a, str(s), q0 or '崩れなし', str(1783 + int(q0) // 4) if q0 else '-', str(len(first)),
                       ' '.join(f'{n}:{q}' for n, q in order[:9]) or '-'])
    W(os.path.join(tab, '0_collapse_onset.tsv'), ['arm', 'seed', 'q0', 'q0Year', 'nationsJumped', 'nationFirstQ（自国の本国の主食の中央値が自国の q30 の 100 倍を超えた最初の四半期・早い順）'], t0)

    # 1 番：崩れの前後の流れ（9 国の和・窓の区間ごと・区間 [-40,-21] を 1 とした比）
    flows = ['claims', 'payable', 'f_borrowedPerMonth', 'haircut', 'issue', 'lossFinancedDelta', 'payEdu', 'payAdmin', 'payInfra', 'paySoldier',
             'payWelfare', 'payFactoryBuild', 'paySubsidy', 'stateOutTotal', 'lastRevenue', 'spendableOverLine',
             'f_directTaxNetPerMonth', 'f_indirectRevenuePerMonth', 'f_ledgerTariffPerMonth', 'f_ledgerStateMonopolyPerMonth', 'eduBound', 'eduRegions']
    stocks = ['priceLevel', 'moRatio', 'moTrend', 'convertibility', 'broadMoney', 'baseMoney', 'savPos', 'savNeg', 'govDebt', 'treasury',
              'gdpReal', 'exportValue', 'importValue', 'immigration', 'emigration', 'foreignCapitalIn', 'capitalAbroad', 'payRate', 'homeStapleMedian']
    t1 = []
    t1n = []
    for a in have:
        Wn = L(a, 'win')
        if not Wn:
            continue
        acc = defaultdict(lambda: defaultdict(list))   # (seed, metric, bin) -> nation -> values
        for r in Wn:
            rel = int(r['rel'])
            b = next((i for i, (lo, hi) in enumerate(BINS) if lo <= rel <= hi), None)
            if b is None:
                continue
            acc[(int(r['seed']), r['metric'], b)][r['nation']].append(fnum(r['value']))
        seeds = sorted({k[0] for k in acc})
        for s in seeds:
            for m in flows + stocks:
                vals = []
                for b in range(len(BINS)):
                    d = acc.get((s, m, b), {})
                    if m in flows:
                        # 9 国の和を区間の四半期の数で割る（四半期あたり）
                        tot = sum(sum(x for x in v if not math.isnan(x)) for v in d.values())
                        nq = max((len(v) for v in d.values()), default=0)
                        vals.append(tot / nq if nq else float('nan'))
                    else:
                        vals.append(med([med(v) for v in d.values()]))
                base = vals[0]
                t1.append([a, str(s), m, '流れ（9 国の和・四半期あたり）' if m in flows else '残高（9 国の中央値）'] + vals
                          + [v / base if base and not math.isnan(base) and base != 0 else float('nan') for v in vals[1:]])
            # 国ごと：跳ねる直前 8 四半期の流れ（区間 [-40,-21] 比）
            for n in NATIONS:
                row = [a, str(s), n]
                for m in ['haircut', 'issue', 'lossFinancedDelta', 'payEdu', 'claims', 'f_borrowedPerMonth', 'priceLevel', 'homeStapleMedian']:
                    v0 = acc.get((s, m, 0), {}).get(n, [])
                    v2 = acc.get((s, m, 2), {}).get(n, [])
                    v3 = acc.get((s, m, 3), {}).get(n, [])
                    if m in flows:
                        x0 = sum(x for x in v0 if not math.isnan(x)) / len(v0) if v0 else float('nan')
                        x2 = sum(x for x in v2 if not math.isnan(x)) / len(v2) if v2 else float('nan')
                        x3 = sum(x for x in v3 if not math.isnan(x)) / len(v3) if v3 else float('nan')
                    else:
                        x0, x2, x3 = med(v0), med(v2), med(v3)
                    row += [x0, x2, x3]
                t1n.append(row)
    hb = [f'[{lo},{hi}]' for lo, hi in BINS]
    W(os.path.join(tab, '1_window_flows.tsv'), ['arm', 'seed', 'metric', 'kind'] + hb + [f'ratio{h}' for h in hb[1:]], t1)
    hn = ['arm', 'seed', 'nation']
    for m in ['haircut', 'issue', 'lossFinancedDelta', 'payEdu', 'claims', 'f_borrowedPerMonth', 'priceLevel', 'homeStapleMedian']:
        hn += [f'{m}[-40,-21]', f'{m}[-8,-1]', f'{m}[0,8]']
    W(os.path.join(tab, '1_window_by_nation.tsv'), hn, t1n)

    # 1 番の補い：全期間の筋から、国ごとに各の流れが初めて立った四半期（崩れた種だけ・_seq のある片だけ）
    tseq = []
    for a in list(have) + (['E_r'] if exists(os.path.join(ext, 'E_r_seq.tsv')) else []):
        parts = ['E_r'] if a == 'E_r' else have[a]
        S = [r for p in parts for r in read(os.path.join(ext, f'{p}_seq.tsv'))]
        if not S:
            continue
        by = defaultdict(dict)
        for r in S:
            by[(int(r['seed']), r['nation'])][int(r['q'])] = r
        arm = 'E' if a == 'E_r' else a
        for (sd, n), qs in sorted(by.items()):
            q0, first = jumps.get((arm, sd), (None, {}))
            if q0 is None:
                continue
            b = qs.get(30)
            if b is None:
                continue
            f = lambda r, k: fnum(r[k])
            tests = [
                ('切り下げ（取った＋刷った）＞貯蓄の1%', lambda r: f(r, 'haircut') + f(r, 'issue') > 0.01 * f(r, 'savPos')),
                ('教育の払い＞国の支出の半分', lambda r: f(r, 'payEdu') > 0.5 * f(r, 'stateOutTotal') and f(r, 'stateOutTotal') > 0),
                ('広義のお金＞q30の10倍', lambda r: f(r, 'broadMoney') > 10 * f(b, 'broadMoney')),
                ('外資の残高＞q30の10倍', lambda r: f(r, 'foreignCapitalIn') > 10 * f(b, 'foreignCapitalIn')),
                ('数量説の比＞趨勢の2倍', lambda r: f(r, 'moRatio') > 2 * f(r, 'moTrend')),
                ('信用で埋めた額＞貯蓄の1%', lambda r: f(r, 'lossFinancedDelta') > 0.01 * f(r, 'savPos')),
                ('物価＞5', lambda r: f(r, 'priceLevel') > 5),
                ('本国の主食＞q30の100倍', lambda r: f(r, 'homeStapleMedian') > 100 * f(b, 'homeStapleMedian')),
            ]
            row = [arm + ('（回し直し）' if a == 'E_r' else ''), str(sd), str(q0), n]
            for name, t in tests:
                qq = next((q for q in sorted(qs) if q >= 30 and t(qs[q])), None)
                row.append(str(qq) if qq is not None else '-')
            tseq.append(row)
    W(os.path.join(tab, '1_sequence_first_quarter.tsv'), ['arm', 'seed', 'q0', 'nation', '切り下げ＞貯蓄1%', '教育＞支出の半分', '広義のお金＞10倍', '外資＞10倍',
                                                          '数量説の比＞趨勢2倍', '信用で埋めた額＞貯蓄1%', '物価＞5', '本国の主食＞100倍'], tseq)

    # 1 番：信用で埋めた額（層・州）
    t1l = []
    for a in have:
        agg = defaultdict(float); cnt = defaultdict(float)
        for r in L(a, 'lf'):
            if r['kind'] != 'class':
                continue
            k = (r['phase'], r['key'], '9国' if r['nation'] in NATIONS else '他の国')
            agg[k] += fnum(r['need'])
        tot = defaultdict(float)
        for (ph, c, grp), v in agg.items():
            tot[(ph, grp)] += v
        for (ph, c, grp), v in sorted(agg.items()):
            t1l.append([a, ph, grp, c, v, v / tot[(ph, grp)] if tot[(ph, grp)] else float('nan')])
    W(os.path.join(tab, '1_lossfinanced_by_class.tsv'), ['arm', 'phase', 'nations', 'classId', 'need', 'shareInPhaseAndGroup'], t1l)
    t1r = []
    for a in have:
        agg = defaultdict(float)
        for r in L(a, 'lf'):
            if r['kind'] != 'region' or r['nation'] not in NATIONS:
                continue
            agg[(r['phase'], r['nation'], r['tier'], r['key'])] += fnum(r['need'])
        byph = defaultdict(list)
        for k, v in agg.items():
            byph[k[0]].append((v, k))
        for ph, lst in byph.items():
            tot = sum(v for v, _ in lst)
            for v, k in sorted(lst, reverse=True)[:15]:
                t1r.append([a, ph, k[1], k[2], k[3], v, v / tot if tot else float('nan')])
    W(os.path.join(tab, '1_lossfinanced_top_regions.tsv'), ['arm', 'phase', 'nation', 'tier', 'region', 'need', 'shareInPhase（9 国の中）'], t1r)

    # 2 番：払いの区分ごとの和（9 国・期間ごと）と教育の欲しい量が縛られた州×月の割合
    periods = [(1783, 1829), (1830, 1869), (1870, 1909), (1910, 1951)]
    t2 = []
    for a in have:
        acc = defaultdict(lambda: defaultdict(float))
        for r in L(a, 'pay'):
            if r['nation'] not in NATIONS:
                continue
            y = int(r['year'])
            for p in periods:
                if p[0] <= y <= p[1]:
                    acc[p][r['metric']] += fnum(r['value'])
                    acc[(0, 0)][r['metric']] += fnum(r['value'])
        for p in periods + [(0, 0)]:
            d = acc[p]
            tot = sum(d.get(k, 0) for k in PAYK)
            row = [a, '全期間' if p == (0, 0) else f'{p[0]}-{p[1]}']
            row += [d.get(k, 0) / tot if tot else float('nan') for k in PAYK]
            row += [tot, d.get('eduBound', 0) / d['eduRegions'] if d.get('eduRegions') else float('nan')]
            t2.append(row)
    # 2 番の補い：国×年の割合の中央値（名目の大きい崩れの年に和が引きずられるのを避ける）
    t2m = []
    for a in have:
        ny = defaultdict(lambda: defaultdict(float))
        for r in L(a, 'pay'):
            if r['nation'] not in NATIONS:
                continue
            ny[(r['seed'], r['nation'], int(r['year']))][r['metric']] += fnum(r['value'])
        for p in periods + [(0, 0)]:
            sh = defaultdict(list); eb = []
            for (sd, n, y), d in ny.items():
                if p != (0, 0) and not (p[0] <= y <= p[1]):
                    continue
                tot = sum(d.get(k, 0) for k in PAYK)
                if tot > 0:
                    for k in PAYK:
                        sh[k].append(d.get(k, 0) / tot)
                if d.get('eduRegions', 0) > 0:
                    eb.append(d.get('eduBound', 0) / d['eduRegions'])
            t2m.append([a, '全期間' if p == (0, 0) else f'{p[0]}-{p[1]}'] + [med(sh[k]) for k in PAYK] + [str(len(sh['payEdu'])), med(eb)])
    W(os.path.join(tab, '2_pay_shares_median.tsv'), ['arm', 'period'] + [f'med_share_{PAYJ[k]}' for k in PAYK] + ['nationYears', 'eduBoundShareMed（国×年）'], t2m)
    W(os.path.join(tab, '2_pay_shares.tsv'), ['arm', 'period'] + [f'share_{PAYJ[k]}' for k in PAYK] + ['sum8（9 国の和）', 'eduBoundShare（州×月）'], t2)

    # 3 番：値段÷(参照×物価)≧1e3 の役務の売り上げ（本国・9 国・全期間）
    t3 = []
    for a in have:
        acc = defaultdict(lambda: [0.0, 0.0, 0])
        for r in L(a, 'hi'):
            k = (r['tier'], r['good'], r['buyer'])
            acc[k][0] += fnum(r['statePay']); acc[k][1] += fnum(r['other']); acc[k][2] += int(r['regionMonths'])
        for (tr, gd, b), (sp, ot, n) in sorted(acc.items()):
            t3.append([a, tr, gd, b, sp, ot, sp / (sp + ot) if sp + ot > 0 else float('nan'), str(n)])
    W(os.path.join(tab, '3_hiprice_sales.tsv'), ['arm', 'tier(H=本国・C=植民地)', 'good', 'stateBuyer', 'statePay', 'other（家計ほか）', 'stateShare', 'regionMonths'], t3)

    # 4 番：水道局（S1・S2・本国・英仏普清・10 年ごと）
    t4 = []
    for a in ['S1', 'S2', 'E', 'E1', 'C12a', 'C12b']:
        if a not in have:
            continue
        acc = defaultdict(list)
        for r in L(a, 'sewer'):
            acc[(r['nation'], int(r['yearEnd']))].append(r)
        for (n, y), rs in sorted(acc.items()):
            cap = [fnum(r['capacity']) for r in rs]
            out = [fnum(r['output']) for r in rs]
            lock = [r for r in rs if fnum(r['output']) == 0 and fnum(r['desired']) > 0]
            row = [a, n, str(y), str(len(rs)), sum(cap), sum(out), str(len(lock)),
                   med([fnum(r['lastInputFill']) for r in rs]), med([fnum(r['profitFactor']) for r in rs]), med([fnum(r['invAdj']) for r in rs])]
            for inp in ['cement', 'steel', 'iron', 'labor', 'adv']:
                row += [med([fnum(r[f'{inp}Ration']) for r in rs]), med([fnum(r[f'{inp}Stock']) for r in rs])]
            row += [sum(fnum(r['restartOrderValue']) for r in rs if not math.isnan(fnum(r['restartOrderValue']))),
                    med([fnum(r['restartOrderFill']) for r in rs]),
                    med([fnum(r['ownerSavingsNow']) for r in rs]),
                    str(sum(1 for r in rs if not fnum(r['ownerSavingsNow']) > 0)),
                    med([fnum(r['infraFill']) for r in rs]), med([fnum(r['sanitation']) for r in rs]),
                    med([fnum(r['diseasePressure']) for r in rs]), med([fnum(r['healthDemandBoost']) for r in rs])]
            t4.append(row)
    h4 = ['arm', 'nation', 'yearEnd', 'producers', 'capacitySum', 'outputSum', 'lockN（産出0・欲しい量>0）', 'lastInputFillMed', 'profitFactorMed', 'invAdjMed']
    for inp in ['セメント', '鋼', '鉄', '労働力', '高度労働力']:
        h4 += [f'{inp}の配給Med', f'{inp}の在庫Med']
    h4 += ['再開の注文の額の和', '再開の注文の充足Med', '持ち主の貯蓄Med', '持ち主の貯蓄≦0の数', 'InfraFillMed', '衛生Med', '疫病圧Med', '医療の需要の上乗せMed']
    W(os.path.join(tab, '4_sewer_waterworks.tsv'), h4, t4)

    # 4 番の補い：水道局の止まり方の内訳（本国・英仏普清・10 年ごとの年末・種の和）
    t4b = []
    for a in ['S1', 'S2', 'E', 'E1', 'C12a', 'C12b']:
        if a not in have:
            continue
        acc = defaultdict(lambda: defaultdict(int))
        for r in L(a, 'sewer'):
            y = int(r['yearEnd']); per = '1790-1860' if y <= 1860 else '1870-1940'
            k = (r['nation'], per)
            d = acc[k]
            if not fnum(r['capacity']) > 0:
                continue
            d['cap>0'] += 1
            if fnum(r['output']) > 0:
                d['産出>0'] += 1
                continue
            d['産出0'] += 1
            pf = fnum(r['profitFactor'])
            if not pf > 0:
                d['採算0'] += 1
                if fnum(r['cementPrice']) * 0.4 > fnum(r['outPrice']):
                    d['採算0のうちセメント代だけで値段超え'] += 1
                continue
            d['採算>0'] += 1
            if fnum(r['lastInputFill']) == 0:
                d['採算>0・充足0'] += 1
                for inp, nm in [('cement', 'セメント'), ('steel', '鋼'), ('iron', '鉄'), ('labor', '労働力'), ('adv', '高度労働力')]:
                    if r[f'{inp}Uses'] == '1' and fnum(r[f'{inp}Ration']) == 0:
                        d[f'配給0:{nm}'] += 1
                if fnum(r['restartOrderFill']) == 0:
                    d['再開の注文の充足0'] += 1
        cols = ['cap>0', '産出>0', '産出0', '採算0', '採算0のうちセメント代だけで値段超え', '採算>0', '採算>0・充足0', '配給0:セメント', '配給0:鋼', '配給0:鉄', '配給0:労働力', '配給0:高度労働力', '再開の注文の充足0']
        for (n, per), d in sorted(acc.items()):
            t4b.append([a, n, per] + [str(d.get(c, 0)) for c in cols])
        cm = defaultdict(list)
        for r in L(a, 'sewer'):
            cm[(r['nation'], r['yearEnd'])].append(fnum(r['cementPrice']) / fnum(r['outPrice']) if fnum(r['outPrice']) > 0 else float('nan'))
    W(os.path.join(tab, '4_sewer_lock_breakdown.tsv'), ['arm', 'nation', 'period（年末・10 年ごと）', '能力>0（作り手×年末）', '産出>0', '産出0', '産出0・採算0', '同・セメント0.4単位の代＞上下水道の値段',
                                                         '産出0・採算>0', '産出0・採算>0・充足0', '…配給0:セメント', '…配給0:鋼', '…配給0:鉄', '…配給0:労働力', '…配給0:高度労働力', '…再開の注文の充足0'], t4b)

    # 5 番：役務×州×年末（全期間の和）
    t5 = []
    for a in have:
        acc = defaultdict(lambda: [0, 0, 0, 0])
        for r in L(a, 'svc'):
            if r['nation'] not in NATIONS:
                continue
            k = (r['tier'], r['good'])
            for i, c in enumerate(['capPos', 'capPosOut0Fill0', 'capPosOut0Pf0', 'capPosOut0']):
                acc[k][i] += int(r[c])
        for (tr, gd), v in sorted(acc.items()):
            t5.append([a, tr, gd] + [str(x) for x in v])
    W(os.path.join(tab, '5_service_zero.tsv'), ['arm', 'tier', 'good', '能力>0（州×年末×作り手）', '能力>0・産出0・充足0', '能力>0・産出0・採算0', '能力>0・産出0'], t5)

    # 6 番：速さ
    t6 = []
    base = None
    pa = next((x for x in [os.path.join(runs, 'A9_cost.txt'), os.path.join(runs, 'A9_cost_lx1215_bandprobe2.txt')] if os.path.exists(x)), '')
    def cost(path):
        if not os.path.exists(path):
            return None
        tx = open(path, encoding='utf-8').read()
        m = re.search(r'1試合あたりの CPU ([\d.]+) 秒.*?バッチの壁 ([\d.]+) 秒', tx)
        return (float(m.group(1)), float(m.group(2))) if m else None
    base = cost(pa)
    for p in ['E_1', 'E1_1', 'E_5', 'E1_5', 'E_9', 'E1_9', 'C12a', 'C12b', 'S1', 'S2']:
        c = cost(next((x for x in [os.path.join(runs, 'arm_' + p, 'cost.txt'), os.path.join(runs, p, 'cost.txt')] if os.path.exists(x)), ''))
        if c is None:
            continue
        t6.append([p, c[0], c[1], c[0] / base[0] - 1 if base else float('nan'), c[1] / base[1] - 1 if base else float('nan')])
    W(os.path.join(tab, '6_speed.tsv'), ['run', 'cpuPerMatchSec', 'batchWallSec', 'cpuVsA9', 'wallVsA9'], t6)

    # E1 の物差し（E と E1）
    tc = []
    for a in [x for x in ['E', 'E1', 'C12a', 'C12b', 'S1', 'S2'] if x in have]:
        C = L(a, 'crit')
        d = defaultdict(float)
        svc = defaultdict(lambda: False)
        for r in C:
            if r['kind'] == 'homeSvcMedian':
                y, n, gd = int(r['key1']), r['key2'], r['key3']
                if fnum(r['value']) > 100:
                    svc[(r['seed'], n, gd, (y // 10) * 10)] = True
            else:
                d[r['kind']] += fnum(r['value'])
        pay = defaultdict(lambda: defaultdict(float))
        for r in L(a, 'pay'):
            if r['metric'] in ('payEdu', 'stateOutTotal'):
                pay[(r['seed'], r['nation'], int(r['year']))][r['metric']] += fnum(r['value'])
        over = [(k, v['payEdu'] / v['stateOutTotal']) for k, v in pay.items() if v.get('stateOutTotal', 0) > 0]
        over9 = [x for x in over if x[0][1] in NATIONS]
        allsum = defaultdict(float)
        for k, v in pay.items():
            if k[1] in NATIONS:
                allsum['e'] += v.get('payEdu', 0); allsum['t'] += v.get('stateOutTotal', 0)
        tc.append([a, str(int(d['pl5_all'])), str(int(d['pl5_9'])), str(int(d['nq_all'])), str(sum(1 for v in svc.values() if v)),
                   allsum['e'] / allsum['t'] if allsum['t'] else float('nan'),
                   str(sum(1 for _, x in over9 if x > 0.3)), str(len(over9)), max((x for _, x in over9), default=float('nan')),
                   str(sum(1 for _, x in over if x > 0.3)), str(len(over)),
                   str(int(d['roomOverSav_all'])), str(int(d['roomOverSav_9'])), str(int(d['months_all']))])
    W(os.path.join(tab, '7_e1_criteria.tsv'),
      ['arm', '物価5超の国×四半期（全ての国）', '同（9 国）', '国×四半期の数', '本国の役務の中央値100倍超の役務×国×10年（9 国）',
       '教育の払い÷国の支出（9 国・全期間の和）', '教育÷支出>0.3 の国×年（9 国）', '国×年（9 国）', '教育÷支出の最大（9 国×年）',
       '教育÷支出>0.3 の国×年（全ての国）', '国×年（全ての国）', '切り下げの余地>貯蓄の和の国×月（全ての国）', '同（9 国）', '国×月（全ての国）'], tc)


if __name__ == '__main__':
    main()
