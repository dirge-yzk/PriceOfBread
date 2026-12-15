#!/usr/bin/env python3
"""lx1215 帯の計測：1 腕の計器の生の表から、種×年×国ごとの値を長い形の TSV に抜き出す（生を消す前に走らせる）。

使い方：PYTHONUTF8=1 python3 -I agg_arm.py <計器のフォルダ> <出力.tsv>
出力の列：seed・year・nation・metric・key・value
  nation は元の 9 国の名（統一・変名した国も pop_s の nationUid で元の名へ戻す）。
読む表と列：
  pband_s   year・nation・good・regionMonths・bandHitMonths・lnPriceOverRefPlP10/P50/P90（州×月の ln(値段÷(参照価格×州の物価水準)) の分位）
  sellr_s   year・q・region・ownerNation・good・price（年末の 1 点・州ごと）
  cearn_s   quarter・region・tier・regionPriceLevel（sellr の q と同じ四半期の州の物価水準・tier が Colonial なら植民地・他は本国）
  class_s   time（q…）・nation・year・className・sizeK・earnedPerMonth
  pop_s     scope=N の行：quarter・year・nationUid・nation・popK・cdrPerMille・nEduFillShare・nEduLitShare・publicEduShare
  reform_s  year・nation・literacyShare
  fiscal_s  year・nation・ledger…PerMonth（出ていく額は負）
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
LABORS = ['労働力', '高度労働力', '農業労働力']
GOODS = SERVICES + LABORS
REF = {'労働力': 0.5, '農業労働力': 0.5, '高度労働力': 0.8}   # Catalog.ServiceRefPrice（役務は 0.6）
CLASSES = ['医者', '官僚', '教師', '技師', '使用人', '工場労働者']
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


def quantile(v, q):
    v = sorted(x for x in v if not math.isnan(x))
    if not v:
        return float('nan')
    p = (len(v) - 1) * q
    lo = math.floor(p); hi = math.ceil(p)
    return v[lo] + (v[hi] - v[lo]) * (p - lo)


def main():
    ins, out = sys.argv[1], sys.argv[2]
    seeds = sorted({int(m.group(1)) for n in os.listdir(ins) for m in [re.match(r'nation_s(\d+)\.tsv$', n)] if m})
    yset = set(YEARS)
    res = []

    def put(seed, year, nation, metric, key, value):
        res.append((seed, year, nation, metric, key, value))

    for s in seeds:
        P = lambda t: os.path.join(ins, f'{t}_s{s}.tsv')
        # 元の国の名へ戻す表（nationUid が同じ名は同じ国）
        uid_first = {}; name_uid = {}
        for idx, r in rows(P('pop')):
            if r[idx['scope']] != 'N':
                continue
            u, nm = r[idx['nationUid']], r[idx['nation']]
            uid_first.setdefault(u, nm); name_uid.setdefault(nm, u)
        canon = {nm: uid_first[u] for nm, u in name_uid.items() if uid_first[u] in NATIONS}
        canon.update({n: n for n in NATIONS})

        # 1・2 pband
        for idx, r in rows(P('pband')):
            y = int(r[idx['year']]); nm = canon.get(r[idx['nation']]); g = r[idx['good']]
            if y not in yset or nm is None or g not in GOODS:
                continue
            for c, k in [('lnPriceOverRefPlP10', 'p10'), ('lnPriceOverRefPlP50', 'p50'), ('lnPriceOverRefPlP90', 'p90')]:
                v = fnum(r[idx[c]])
                put(s, y, nm, 'band_' + k, g, math.exp(v) if not math.isnan(v) else v)
            put(s, y, nm, 'band_regionMonths', g, fnum(r[idx['regionMonths']]))
            hit, rm = fnum(r[idx['bandHitMonths']]), fnum(r[idx['regionMonths']])
            put(s, y, nm, 'band_hitMonths', g, hit)
            put(s, y, nm, 'band_hitShare', g, hit / rm if rm > 0 else float('nan'))

        # 1・2 sellr（年末の 1 点）÷ 参照価格（×州の物価水準）
        need = set()
        snap = {}
        for idx, r in rows(P('sellr')):
            y = int(r[idx['year']]); nm = canon.get(r[idx['ownerNation']]); g = r[idx['good']]
            if y not in yset or nm is None or g not in GOODS:
                continue
            key = (y, nm, g, r[idx['region']])
            if key in snap:
                continue
            q = int(r[idx['q']])
            snap[key] = (q, fnum(r[idx['price']]))
            need.add((q, r[idx['region']]))
        pl = {}; tier = {}
        for idx, r in rows(P('cearn')):
            k = (int(r[idx['quarter']]), r[idx['region']])
            if k in need:
                pl[k] = fnum(r[idx['regionPriceLevel']]); tier[k] = r[idx['tier']]
        agg = defaultdict(lambda: ([], []))
        for (y, nm, g, reg), (q, price) in snap.items():
            ref = REF.get(g, 0.6)
            r0 = price / ref
            lv = pl.get((q, reg), float('nan'))
            r1 = price / (ref * lv) if lv and not math.isnan(lv) else float('nan')
            sc = 'colony' if tier.get((q, reg)) == 'Colonial' else ('home' if (q, reg) in tier else 'unknown')
            agg[(y, nm, g, sc)][0].append(r0); agg[(y, nm, g, sc)][1].append(r1)
        for (y, nm, g, sc), (v0, v1) in agg.items():
            put(s, y, nm, f'snap_{sc}_n', g, len(v1))
            for tag, v in (('pl', v1), ('ref', v0)):
                fin = [x for x in v if not math.isnan(x)]
                fin = [x for x in fin if not math.isinf(x)]
                pre = f'snap_{sc}_{tag}'
                put(s, y, nm, pre + '_p50', g, quantile(fin, 0.5))
                put(s, y, nm, pre + '_p90', g, quantile(fin, 0.9))
                put(s, y, nm, pre + '_max', g, max(fin) if fin else float('nan'))
                put(s, y, nm, pre + '_ge20', g, sum(1 for x in fin if x >= 20))
                put(s, y, nm, pre + '_ge1000', g, sum(1 for x in fin if x >= 1000))
                put(s, y, nm, pre + '_naninf', g, sum(1 for x in v if math.isnan(x) or math.isinf(x)))

        # 3 class
        cl = defaultdict(list)   # (y, nm, cls) -> [(quarterlabel, sizeK, earned)]
        for idx, r in rows(P('class')):
            t = r[idx['time']]
            if not t.startswith('q'):
                continue
            y = int(r[idx['year']]); nm = canon.get(r[idx['nation']]); c = r[idx['className']]
            if y not in yset or nm is None or c not in CLASSES:
                continue
            cl[(y, nm, c)].append((int(t[1:]), fnum(r[idx['sizeK']]), fnum(r[idx['earnedPerMonth']])))
        pc = {}
        for (y, nm, c), lst in cl.items():
            lst.sort()
            per = [e / z for _, z, e in lst if z > 0]
            pc[(y, nm, c)] = sum(per) / len(per) if per else float('nan')
            put(s, y, nm, 'class_sizeK', c, lst[-1][1])
            put(s, y, nm, 'class_earnPerCap', c, pc[(y, nm, c)])
        for (y, nm, c), v in pc.items():
            w = pc.get((y, nm, '工場労働者'), float('nan'))
            put(s, y, nm, 'class_earnOverWorker', c, v / w if w and not math.isnan(w) else float('nan'))

        # 4 pop・reform
        pq = defaultdict(list)
        for idx, r in rows(P('pop')):
            if r[idx['scope']] != 'N':
                continue
            y = int(r[idx['year']]); nm = canon.get(r[idx['nation']])
            if y not in yset or nm is None:
                continue
            pq[(y, nm)].append((int(r[idx['quarter']]), fnum(r[idx['popK']]), fnum(r[idx['cdrPerMille']]),
                                fnum(r[idx['nEduFillShare']]), fnum(r[idx['nEduLitShare']]), fnum(r[idx['publicEduShare']])))
        for (y, nm), lst in pq.items():
            lst.sort()
            last = lst[-1]
            cdr = [x[2] for x in lst if not math.isnan(x[2])]
            put(s, y, nm, 'pop_popK', '', last[1])
            put(s, y, nm, 'pop_cdrPerMille', '', sum(cdr) / len(cdr) if cdr else float('nan'))
            put(s, y, nm, 'pop_eduFill', '', last[3])
            put(s, y, nm, 'pop_literacy', '', last[4])
            put(s, y, nm, 'pop_publicEdu', '', last[5])
        lit = {}
        for idx, r in rows(P('reform')):
            y = int(r[idx['year']]); nm = canon.get(r[idx['nation']])
            if y in yset and nm is not None:
                lit[(y, nm)] = fnum(r[idx['literacyShare']])
        for (y, nm), v in lit.items():
            put(s, y, nm, 'reform_literacy', '', v)

        # 5 fiscal（その年の 12 か月の和）
        fs = defaultdict(lambda: defaultdict(float))
        for idx, r in rows(P('fiscal')):
            y = int(r[idx['year']]); nm = canon.get(r[idx['nation']])
            if y not in yset or nm is None:
                continue
            d = fs[(y, nm)]
            for c in OUT_LEDGER:
                v = fnum(r[idx[f'ledger{c}PerMonth']])
                if not math.isnan(v):
                    d[c] += -v
        for (y, nm), d in fs.items():
            tot = sum(d.values())
            put(s, y, nm, 'fiscal_outTotal', '', tot)
            for c in ('Admin', 'Education'):
                put(s, y, nm, 'fiscal_share', c, d[c] / tot if tot else float('nan'))

    with open(out, 'w', encoding='utf-8', newline='\n') as f:
        f.write('seed\tyear\tnation\tmetric\tkey\tvalue\n')
        for t in res:
            f.write('\t'.join(str(x) if not isinstance(x, float) else repr(x) for x in t) + '\n')
    print(f'{len(seeds)} 種・{len(res)} 行 → {out}')


if __name__ == '__main__':
    main()
