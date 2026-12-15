#!/usr/bin/env python3
"""lx1215 帯の追加の計測（bandprobe2）：1 腕の計器の生の表から、報告の 1〜5 番に使う値を抜き出す（生を消す前に走らせる）。

使い方：PYTHONUTF8=1 python3 -I agg2.py <計器のフォルダ> <出力の頭（例 out/C12）>
書く物：
  <頭>_long.tsv    seed・year・nation・scope・metric・key・value（長い形）
  <頭>_dom.tsv     2 番：家事奉仕の本国の州の行（英・仏・普・オスマン、1840〜1930）
  <頭>_sewer.tsv   3 番：上下水道の本国の州の行（清・普・仏・英）と北京の行（全部の年末の点）
  <頭>_stuck.tsv   1 番：値段÷(参照×物価) が 1e3 以上の役務×州の行（どの組に入ったかと lastDemand）
読む表と列：
  sellr_s   year・q・region・ownerNation・good・lastDemand・lastProduced・stock・targetStock・price・inputPricePerUnit
            （作り手ごとの行。同じ州・同じ財の行は同じ値なので、州×財で 1 行に寄せる）
  cearn_s   quarter・region・tier（Colonial なら植民地、他は本国）・regionPriceLevel
  cpop_s    quarter・region・classId・popK（植民地格の州だけ）
  prodcap_s year・region・good・capacity（作り手ごと。本国の層 0 の目安＝その州のその役務の capacity が全部 0）
  pop_s     scope=N の行：nationUid・nation（国の名を元の 9 国へ戻す）、scope=C の行：classId・popK（国×階級）
  fiscal_s  year・nation・claimInfraPerMonth・ledgerAdminPerMonth・ledgerEducationPerMonth・payRateShare・adminFillShare・ledger…PerMonth
  capvan_s  year・nation・tier・lockSewer・lockInputBlockedN・lockN
"""
import csv
import math
import os
import re
import sys
from collections import defaultdict

NATIONS = ['清', 'ロシア', 'オスマン', 'フランス', 'イギリス', 'プロイセン', 'オーストリア', '日本', 'アメリカ']
YEARS = list(range(1790, 1941, 10))
SERVICES = ['医療', '教育', '行政', '家事奉仕', '上下水道']
REF = {'労働力': 0.5, '農業労働力': 0.5, '高度労働力': 0.8}   # Catalog.ServiceRefPrice（役務は 0.6）
SELLER = {'医療': (9,), '教育': (7, 6), '行政': (8,), '家事奉仕': (12,), '上下水道': (4,)}   # 医者・教師＋聖職者・官僚・使用人・技師
WORKER = 2   # 工場労働者（上下水道の作り手の LaborPopIndex）
STAPLES = {'パン', '米', '野菜', 'ジャガイモ', 'トウモロコシ'}   # GoodTier.Staple
DOM_NATIONS = ['イギリス', 'フランス', 'プロイセン', 'オスマン']
DOM_YEARS = set(range(1840, 1931, 10))
SEW_NATIONS = ['清', 'プロイセン', 'フランス', 'イギリス']
OUT_LEDGER = ['Army', 'Navy', 'Admin', 'Education', 'Welfare', 'Pension', 'Modernization', 'Interest', 'DebtRepay',
              'FactoryBuild', 'Subsidy', 'ColonialUpkeep', 'TributeOut', 'WarCost', 'OtherOut']

csv.field_size_limit(1 << 30)


def fnum(s):
    try:
        return float(s)
    except (TypeError, ValueError):
        return float('nan')


def rows(path):
    if not os.path.exists(path):
        return
    with open(path, encoding='utf-8', newline='') as f:
        r = csv.reader(f, delimiter='\t')
        try:
            head = next(r)
        except StopIteration:
            return
        idx = {h: i for i, h in enumerate(head)}
        for row in r:
            if len(row) < len(head):
                continue
            yield idx, row


def med(v):
    v = sorted(x for x in v if not (math.isnan(x) or math.isinf(x)))
    n = len(v)
    if n == 0:
        return float('nan')
    return v[n // 2] if n % 2 else (v[n // 2 - 1] + v[n // 2]) / 2


def quantile(v, q):
    v = sorted(x for x in v if not (math.isnan(x) or math.isinf(x)))
    if not v:
        return float('nan')
    p = (len(v) - 1) * q
    lo, hi = math.floor(p), math.ceil(p)
    return v[lo] + (v[hi] - v[lo]) * (p - lo)


def main():
    ins, head = sys.argv[1], sys.argv[2]
    os.makedirs(os.path.dirname(head) or '.', exist_ok=True)
    seeds = sorted({int(m.group(1)) for n in os.listdir(ins) for m in [re.match(r'sellr_s(\d+)\.tsv$', n)] if m})
    yset = set(YEARS)
    flong = open(head + '_long.tsv', 'w', encoding='utf-8', newline='\n')
    flong.write('seed\tyear\tnation\tscope\tmetric\tkey\tvalue\n')
    fdom = open(head + '_dom.tsv', 'w', encoding='utf-8', newline='\n')
    fdom.write('seed\tyear\tnation\tregion\tlastDemand\tlastProduced\tdemandOverSupply\tpriceOverRef\tpriceOverRefPl\tcapacity\tnationServantPopK\n')
    fsew = open(head + '_sewer.tsv', 'w', encoding='utf-8', newline='\n')
    fstk = open(head + '_stuck.tsv', 'w', encoding='utf-8', newline='\n')
    fstk.write('seed\tyear\tnation\tscope\tgood\tregion\tpriceOverRefPl\tbucket\tsellerSource\tlastDemand\tlastProduced\tcapacity\tsellerPopK\tworkerPopK\n')
    fsew.write('seed\tyear\tq\tnation\tregion\ttier\tlastDemand\tlastProduced\tstock\ttargetStock\tprice\tinputPricePerUnit\tregionPriceLevel\tpriceOverRefPl\tcapacity\n')

    def put(s, y, nm, sc, metric, key, v):
        flong.write(f'{s}\t{y}\t{nm}\t{sc}\t{metric}\t{key}\t{v!r}\n')

    for s in seeds:
        P = lambda t: os.path.join(ins, f'{t}_s{s}.tsv')
        # 国の名を元の 9 国へ・国×階級の人数（pop_s）
        uid_first, name_uid = {}, {}
        natcls = {}   # (year, nation, classId) -> popK（その年の最後の四半期）
        natcls_q = {}
        for idx, r in rows(P('pop')):
            sc = r[idx['scope']]
            u, nm = r[idx['nationUid']], r[idx['nation']]
            if sc == 'N':
                uid_first.setdefault(u, nm); name_uid.setdefault(nm, u)
            elif sc == 'C':
                k = (int(r[idx['year']]), nm, int(r[idx['classId']]))
                qn = int(r[idx['quarter']])
                if k not in natcls_q or qn >= natcls_q[k]:
                    natcls_q[k] = qn; natcls[k] = fnum(r[idx['popK']])
        canon = {nm: uid_first[u] for nm, u in name_uid.items() if uid_first[u] in NATIONS}
        canon.update({n: n for n in NATIONS})
        natcls = {(y, canon[nm], c): v for (y, nm, c), v in natcls.items() if nm in canon}

        # sellr（州×財に寄せる）
        snap = {}   # (y, region, good) -> dict
        need = set()
        for idx, r in rows(P('sellr')):
            y = int(r[idx['year']])
            if y not in yset:
                continue
            nm = canon.get(r[idx['ownerNation']])
            if nm is None:
                continue
            k = (y, r[idx['region']], r[idx['good']])
            if k in snap:
                continue
            q = int(r[idx['q']])
            snap[k] = dict(q=q, nation=nm, dem=fnum(r[idx['lastDemand']]), prod=fnum(r[idx['lastProduced']]),
                           stock=fnum(r[idx['stock']]), tstock=fnum(r[idx['targetStock']]), price=fnum(r[idx['price']]),
                           inp=fnum(r[idx['inputPricePerUnit']]))
            need.add((q, r[idx['region']]))
        pl, tier = {}, {}
        for idx, r in rows(P('cearn')):
            k = (int(r[idx['quarter']]), r[idx['region']])
            if k in need:
                pl[k] = fnum(r[idx['regionPriceLevel']]); tier[k] = r[idx['tier']]
        # 植民地格の州の層の人数（cpop_s・同じ四半期）
        cpk = defaultdict(float)   # (q, region, classId) -> popK
        cp_regions = set()
        want_cls = {4, 6, 7, 8, 9, 12, WORKER}
        for idx, r in rows(P('cpop')):
            k = (int(r[idx['quarter']]), r[idx['region']])
            if k not in need:
                continue
            cp_regions.add(k)
            c = int(r[idx['classId']])
            if c in want_cls:
                v = fnum(r[idx['popK']])
                if not math.isnan(v):
                    cpk[(k[0], k[1], c)] += v
        # 作り手の能力（prodcap_s・同じ年の年末）
        cap = defaultdict(float); cap_seen = set()
        for idx, r in rows(P('prodcap')):
            y = int(r[idx['year']]); g = r[idx['good']]
            if y not in yset or g not in SERVICES:
                continue
            k = (y, r[idx['region']], g)
            cap_seen.add(k)
            v = fnum(r[idx['capacity']])
            if not math.isnan(v):
                cap[k] += v

        # 1 番：役務×州（本国・植民地）
        groups = defaultdict(list)
        for (y, reg, g), d in snap.items():
            if g not in SERVICES:
                continue
            q = d['q']; lv = pl.get((q, reg), float('nan'))
            sc = 'colony' if tier.get((q, reg)) == 'Colonial' else ('home' if (q, reg) in tier else 'unknown')
            rp = d['price'] / (0.6 * lv) if lv and not math.isnan(lv) else float('nan')
            d['ratio_pl'] = rp; d['scope'] = sc
            groups[(y, d['nation'], sc, g)].append((reg, d))
        for (y, nm, sc, g), lst in groups.items():
            rat = [d['ratio_pl'] for _, d in lst]
            put(s, y, nm, sc, 'n', g, len(lst))
            put(s, y, nm, sc, 'p50', g, quantile(rat, 0.5))
            put(s, y, nm, sc, 'p90', g, quantile(rat, 0.9))
            fin = [x for x in rat if not (math.isnan(x) or math.isinf(x))]
            put(s, y, nm, sc, 'max', g, max(fin) if fin else float('nan'))
            put(s, y, nm, sc, 'naninf', g, sum(1 for x in rat if math.isnan(x) or math.isinf(x)))
            for th, tag in ((20, 'ge20'), (1e3, 'ge1e3'), (1e5, 'ge1e5'), (1e6, 'ge1e6')):
                put(s, y, nm, sc, tag, g, sum(1 for x in fin if x >= th))
            stuck = [(reg, d) for reg, d in lst if d['ratio_pl'] >= 1e3]
            buckets = defaultdict(list)
            agree = disagree = 0
            for reg, d in stuck:
                q = d['q']
                capk = (y, reg, g)
                cap0 = capk not in cap_seen or not (cap[capk] > 0)
                if sc == 'colony' and (q, reg) in cp_regions:
                    sel0 = all(not (cpk.get((q, reg, c), 0.0) > 0) for c in SELLER[g])
                    (agree, disagree) = (agree + (sel0 == cap0), disagree + (sel0 != cap0))
                    src = 'cpop'
                elif sc == 'colony':
                    sel0 = cap0; src = 'capproxy'
                else:
                    sel0 = cap0; src = 'capproxy'
                if sel0:
                    b = 'sellerZero'
                elif not (d['prod'] > 0):
                    b = 'prodZero'
                else:
                    b = 'bothPos'
                buckets[b].append(d['dem'])
                spk = sum(cpk.get((q, reg, c), 0.0) for c in SELLER[g]) if (q, reg) in cp_regions else float('nan')
                wpk = cpk.get((q, reg, WORKER), 0.0) if (q, reg) in cp_regions else float('nan')
                fstk.write('\t'.join(map(str, [s, y, nm, sc, g, reg, d['ratio_pl'], b, src, d['dem'], d['prod'],
                                               cap[capk] if capk in cap_seen else 0.0, spk, wpk])) + '\n')
                if src == 'capproxy' and sc == 'colony':
                    buckets['colonyNoCpop'].append(d['dem'])
                if g == '上下水道' and sc == 'colony' and (q, reg) in cp_regions and not (cpk.get((q, reg, WORKER), 0.0) > 0):
                    buckets['workerZero'].append(d['dem'])
            for b in ('sellerZero', 'prodZero', 'bothPos', 'colonyNoCpop', 'workerZero'):
                v = buckets.get(b, [])
                put(s, y, nm, sc, f'stuck_{b}_n', g, len(v))
                put(s, y, nm, sc, f'stuck_{b}_demMed', g, med(v))
            if sc == 'colony':
                put(s, y, nm, sc, 'stuck_cpopCapAgree_n', g, agree)
                put(s, y, nm, sc, 'stuck_cpopCapDisagree_n', g, disagree)

        # 2 番：家事奉仕の本国の州
        for (y, reg, g), d in snap.items():
            if g != '家事奉仕' or y not in DOM_YEARS or d['nation'] not in DOM_NATIONS or d.get('scope') != 'home':
                continue
            ds = d['dem'] / d['prod'] if d['prod'] > 0 else float('inf') if d['dem'] > 0 else float('nan')
            capv = cap[(y, reg, g)] if (y, reg, g) in cap_seen else 0.0
            fdom.write('\t'.join(map(str, [s, y, d['nation'], reg, d['dem'], d['prod'], ds, d['price'] / 0.6, d['ratio_pl'], capv,
                                           natcls.get((y, d['nation'], 12), float('nan'))])) + '\n')

        # 3 番：上下水道の本国の州（清・普・仏・英）と北京
        for (y, reg, g), d in snap.items():
            if g != '上下水道':
                continue
            if not ((d['nation'] in SEW_NATIONS and d.get('scope') == 'home') or reg == '北京'):
                continue
            q = d['q']
            capv = cap[(y, reg, g)] if (y, reg, g) in cap_seen else 0.0
            fsew.write('\t'.join(map(str, [s, y, q, d['nation'], reg, tier.get((q, reg), ''), d['dem'], d['prod'], d['stock'], d['tstock'],
                                           d['price'], d['inp'], pl.get((q, reg), float('nan')), d.get('ratio_pl', float('nan')), capv])) + '\n')

        # 4 番：主食でない財の本国の中央値（値段・lastDemand）
        g4 = defaultdict(lambda: ([], []))
        for (y, reg, g), d in snap.items():
            if g in STAPLES:
                continue
            q = d['q']
            if tier.get((q, reg)) in (None, 'Colonial'):
                continue
            g4[(y, d['nation'], g)][0].append(d['price']); g4[(y, d['nation'], g)][1].append(d['dem'])
        for (y, nm, g), (pv, dv) in g4.items():
            put(s, y, nm, 'home', 'g4_priceMed', g, med(pv))
            put(s, y, nm, 'home', 'g4_demMed', g, med(dv))
            put(s, y, nm, 'home', 'g4_n', g, len(pv))

        # 3・5 番：fiscal（その年の 12 か月の和・率は月の平均）
        fs = defaultdict(lambda: defaultdict(float)); fr = defaultdict(lambda: defaultdict(list))
        for idx, r in rows(P('fiscal')):
            y = int(r[idx['year']]); nm = canon.get(r[idx['nation']])
            if y not in yset or nm is None:
                continue
            d = fs[(y, nm)]
            for c in OUT_LEDGER:
                v = fnum(r[idx[f'ledger{c}PerMonth']])
                if not math.isnan(v):
                    d['out_' + c] += -v
            for c in ('claimInfraPerMonth', 'claimAdminPerMonth', 'claimTotalPerMonth'):
                v = fnum(r[idx[c]])
                if not math.isnan(v):
                    d[c] += v
            for c in ('payRateShare', 'adminFillShare'):
                v = fnum(r[idx[c]])
                if not math.isnan(v):
                    fr[(y, nm)][c].append(v)
        for (y, nm), d in fs.items():
            tot = sum(d['out_' + c] for c in OUT_LEDGER)
            put(s, y, nm, 'nation', 'fiscal_outTotal', '', tot)
            for c in ('Admin', 'Education'):
                put(s, y, nm, 'nation', 'fiscal_share', c, d['out_' + c] / tot if tot > 0 else float('nan'))
                put(s, y, nm, 'nation', 'fiscal_out', c, d['out_' + c])
            for c in ('claimInfraPerMonth', 'claimAdminPerMonth', 'claimTotalPerMonth'):
                put(s, y, nm, 'nation', 'fiscal_claimYear', c, d[c])
            put(s, y, nm, 'nation', 'fiscal_infraOverClaim', '', d['claimInfraPerMonth'] / d['claimTotalPerMonth'] if d['claimTotalPerMonth'] > 0 else float('nan'))
            for c, v in fr[(y, nm)].items():
                put(s, y, nm, 'nation', 'fiscal_mean', c, sum(v) / len(v))

        # 3 番：capvan（その年の四半期の和・本国＝home・植民地＝colonial）
        cv = defaultdict(lambda: defaultdict(float))
        for idx, r in rows(P('capvan')):
            y = int(r[idx['year']]); nm = canon.get(r[idx['nation']])
            if y not in yset or nm is None:
                continue
            sc = r[idx['tier']]
            for c in ('lockSewer', 'lockInputBlockedN', 'lockN', 'months'):
                v = fnum(r[idx[c]])
                if not math.isnan(v):
                    cv[(y, nm, sc)][c] += v
        for (y, nm, sc), d in cv.items():
            for c, v in d.items():
                put(s, y, nm, sc, 'capvan', c, v)

        # 2 番の参考：国の使用人の人数（pop_s の C 行）
        for (y, nm, c), v in natcls.items():
            if y in yset and c in (12, 4, 9, 7, 6, 8, WORKER):
                put(s, y, nm, 'nation', 'natClassPopK', str(c), v)
    flong.close(); fdom.close(); fsew.close(); fstk.close()


if __name__ == '__main__':
    main()
