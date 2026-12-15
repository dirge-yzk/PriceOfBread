#!/usr/bin/env python3
"""lx1216 sewer：1 腕の計器の生の表（.tsv か .tsv.gz）から、上下水道の製法の確かめに使う値を抜き出す。

使い方：PYTHONUTF8=1 python3 -I agg4.py <計器のフォルダ> <出力の頭（例 ext/W0_a）>
書く物（どれも seed の列を持つ・年は 1783＋q÷4 の年末）：
  <頭>_ww.tsv     水道局：国（9 国）×年末×層（H＝本国／all）×製法（*＝全て）の州の数・作り手の居る州・産出のある州・
                  採算の因子と投入の充足の中央値（能力＞0 の作り手）・在庫の和・予算の和・在庫÷(予算÷値段)・値段の中央値・
                  InfraFill と疫病圧（人口の重み）・衛生
  <頭>_pop.tsv    国×年末：人口（pop_s の国の行）・死亡率（その年の 4 四半期の平均）・本国の人口と医療の必要の和（bp3g）
  <頭>_goods.tsv  国×年末×層×財（セメント・鉄・粘土・石炭・鋼）：値段の比（値段÷(参照×州の物価)）の中央値・配給の中央値・産出の和・需要の和
                  と 建設の現場の数・建設の残りの和・建設の日払いの和（財の列は "build"）
  <頭>_cem.tsv    国×年：セメントの値段の比が床（0.0105 未満）・0.02 未満・0.1 未満の州×月の数（全ての州／本国）と州×月の数
  <頭>_crit.tsv   種の崩れ始め q0（9 国の本国の主食の中央値が q30 の 100 倍を超えた最初の四半期）・物価 5 超の国×四半期・
                  信用で埋めた額の累計（最後の月）
"""
import csv
import gzip
import math
import os
import re
import sys
from collections import defaultdict

NATIONS = ['清', 'ロシア', 'オスマン', 'フランス', 'イギリス', 'プロイセン', 'オーストリア', '日本', 'アメリカ']
GOODS = ['cement', 'iron', 'clay', 'coal', 'steel']
csv.field_size_limit(1 << 30)


def fnum(s):
    try:
        return float(s)
    except (TypeError, ValueError):
        return float('nan')


def ok(x):
    return not (math.isnan(x) or math.isinf(x))


def rows(path):
    if os.path.exists(path + '.gz'):
        f = gzip.open(path + '.gz', 'rt', encoding='utf-8', newline='')
    elif os.path.exists(path):
        f = open(path, encoding='utf-8', newline='')
    else:
        return
    with f:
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
    v = sorted(x for x in v if ok(x))
    n = len(v)
    if n == 0:
        return float('nan')
    return v[n // 2] if n % 2 else (v[n // 2 - 1] + v[n // 2]) / 2


def yend(q):
    return 1783 + q // 4


def wmean(pairs):
    sw = sum(w for x, w in pairs if ok(x) and ok(w) and w > 0)
    return sum(x * w for x, w in pairs if ok(x) and ok(w) and w > 0) / sw if sw > 0 else float('nan')


def main():
    ins, head = sys.argv[1], sys.argv[2]
    os.makedirs(os.path.dirname(head) or '.', exist_ok=True)
    seeds = sorted({int(m.group(1)) for n in os.listdir(ins) for m in [re.match(r'bp3m_s(\d+)\.tsv(\.gz)?$', n)] if m})
    out = {k: open(f'{head}_{k}.tsv', 'w', encoding='utf-8', newline='\n') for k in ['ww', 'pop', 'goods', 'cem', 'crit', 'build']}
    out['ww'].write('seed\tyear\tnation\tscope\trecipe\tregions\twithProducer\tproducing\tprodPfPos\tprodPf0\tprodPf0Tail\tpfMed\tfillMed\tmatFillMed\tstock\tbudget\tmonthsUnsold\tpriceMed\tinfraFillW\tdiseaseW\tsanitationW\toutput\tcapacity\tinfraNeed\tinfraGot\tbuyOverNeed\tmonthsUnsoldBuy\tpriceOverMcMed\tcapOverNeed\n')
    out['pop'].write('seed\tyear\tnation\tpopK\tcdrPerMille\thomePopK\thomeHealthDemand\thomeHealthPriceMed\thomeInfraFillW\thomeDiseaseW\n')
    out['goods'].write('seed\tyear\tnation\tscope\tgood\tratioMed\trationMed\tproduced\tdemand\tpriceMed\n')
    out['cem'].write('seed\tyear\tnation\tregionMonths\tfloor0105\tbelow002\tbelow01\tregionMonthsHome\tfloor0105Home\tbelow002Home\tbelow01Home\n')
    out['crit'].write('seed\tkind\tnation\tkey\tvalue\n')
    out['build'].write('seed\tyear\tnation\tbuiltYear\tstartedYear\tbuildingProducedYear\tbuildingDemandYear\tinfraNeedYear\tinfraGotYear\n')

    for s in seeds:
        P = lambda t: os.path.join(ins, f'{t}_s{s}.tsv')
        # 国の名を元の 9 国へ（pop_s の nationUid）
        uid_first, name_uid = {}, {}
        popn = {}; cdr = defaultdict(list)
        for idx, r in rows(P('pop')):
            if r[idx['scope']] != 'N':
                continue
            u, nm = r[idx['nationUid']], r[idx['nation']]
            uid_first.setdefault(u, nm); name_uid.setdefault(nm, u)
        canon = {nm: uid_first[u] for nm, u in name_uid.items()}
        for n in NATIONS:
            canon.setdefault(n, n)
        C = lambda nm: canon.get(nm, nm)
        for idx, r in rows(P('pop')):
            if r[idx['scope']] != 'N':
                continue
            nm = C(r[idx['nation']])
            if nm not in NATIONS:
                continue
            q = int(r[idx['quarter']]); y = yend(q)
            cdr[(y, nm)].append(fnum(r[idx['cdrPerMille']]))
            if q % 4 == 3:
                popn[(y, nm)] = popn.get((y, nm), 0.0) + fnum(r[idx['popK']])

        # 崩れ始め q0（cearn_s）
        stall = defaultdict(list)
        for idx, r in rows(P('cearn')):
            if r[idx['tier']] == 'Colonial':
                continue
            if C(r[idx['nation']]) in NATIONS:
                stall[int(r[idx['quarter']])].append(fnum(r[idx['staplePrice']]))
        allmed = {q: med(v) for q, v in stall.items()}
        base = allmed.get(30, float('nan'))
        q0 = None
        for q in sorted(allmed):
            if q >= 30 and allmed[q] > 100 * base:
                q0 = q; break
        out['crit'].write(f'{s}\tq0\t*\t\t{q0 if q0 is not None else ""}\n')

        # bp3m：物価 5 超・セメントの床・信用で埋めた額
        pl5 = defaultdict(int); nq = defaultdict(int); lfc = {}
        cem = defaultdict(lambda: [0.0] * 8)
        bld = defaultdict(lambda: [0.0] * 6)   # (y, key) -> built started buildingProduced buildingDemand infraNeed infraGot
        for idx, r in rows(P('bp3m')):
            if r[idx['warm']] == '1':
                continue
            q = int(r[idx['q']]); nm = C(r[idx['nation']])
            key = nm if nm in NATIONS else '他'
            if r[idx['monthInQ']] == '3':
                nq[key] += 1
                if fnum(r[idx['priceLevel']]) > 5:
                    pl5[key] += 1
            lfc[nm] = fnum(r[idx['lossFinancedCum']])
            bb = bld[(yend(q), key)]
            for i, k in enumerate(['built', 'started', 'buildingProduced', 'buildingDemand', 'infraNeed', 'infraGot']):
                v = fnum(r[idx[k]])
                if ok(v):
                    bb[i] += v
            c = cem[(yend(q), key)]
            for i, k in enumerate(['cemRegions', 'cemFloor0105', 'cemBelow002', 'cemBelow01', 'cemRegionsHome', 'cemFloor0105Home', 'cemBelow002Home', 'cemBelow01Home']):
                v = fnum(r[idx[k]])
                if ok(v):
                    c[i] += v
        for k in sorted(set(nq)):
            out['crit'].write(f'{s}\tpl5\t{k}\t\t{pl5[k]}\n{s}\tnq\t{k}\t\t{nq[k]}\n')
        for nm, v in sorted(lfc.items()):
            if nm in NATIONS:
                out['crit'].write(f'{s}\tlossFinancedCum\t{nm}\t\t{v!r}\n')
        out['crit'].write(f'{s}\tlossFinancedCum\t他\t\t{sum(v for n, v in lfc.items() if n not in NATIONS and ok(v))!r}\n')
        for (y, k), bb in sorted(bld.items()):
            out['build'].write(f'{s}\t{y}\t{k}\t' + '\t'.join(repr(x) for x in bb) + '\n')
        for (y, k), c in sorted(cem.items()):
            out['cem'].write(f'{s}\t{y}\t{k}\t' + '\t'.join(f'{x:g}' for x in c) + '\n')

        # bp3g：州×年末（人口・衛生・医療・財・建設）
        greg = defaultdict(list)   # (y, nm, scope) -> rows of dict
        goods = defaultdict(lambda: defaultdict(list))
        for idx, r in rows(P('bp3g')):
            nm = C(r[idx['nation']])
            if nm not in NATIONS:
                continue
            y = yend(int(r[idx['q']])); tier = r[idx['tier']]
            d = {k: fnum(r[idx[k]]) for k in ['popK', 'infraFill', 'sanitation', 'diseasePressure', 'healthDemand', 'healthPrice', 'sites', 'constructionLeftSum', 'constructionPayPerDaySum', 'infraBudget',
                                              'infraNeed', 'infraGot', 'wwIronDemand', 'facilities', 'buildingProduced', 'buildingDemand']}
            for g in GOODS:
                for f in ['Price', 'Ratio', 'Ration', 'Produced', 'Demand']:
                    d[g + f] = fnum(r[idx[g + f]])
            for sc in (['H', 'all'] if tier == 'H' else ['all']):
                greg[(y, nm, sc)].append(d)
        for (y, nm, sc), L in sorted(greg.items()):
            for g in GOODS:
                out['goods'].write(f'{s}\t{y}\t{nm}\t{sc}\t{g}\t{med([d[g + "Ratio"] for d in L])!r}\t{med([d[g + "Ration"] for d in L])!r}\t'
                                   f'{sum(d[g + "Produced"] for d in L if ok(d[g + "Produced"]))!r}\t{sum(d[g + "Demand"] for d in L if ok(d[g + "Demand"]))!r}\t{med([d[g + "Price"] for d in L])!r}\n')
            sm = lambda k: sum(d[k] for d in L if ok(d[k]))
            out['goods'].write(f'{s}\t{y}\t{nm}\t{sc}\twwIron\t\t\t\t{sm("wwIronDemand")!r}\t\n')
            out['goods'].write(f'{s}\t{y}\t{nm}\t{sc}\tfacilities\t{sm("facilities")!r}\t\t{sm("buildingProduced")!r}\t{sm("buildingDemand")!r}\t\n')
            out['goods'].write(f'{s}\t{y}\t{nm}\t{sc}\tbuild\t{sum(d["sites"] for d in L if ok(d["sites"]))!r}\t\t'
                               f'{sum(d["constructionPayPerDaySum"] for d in L if ok(d["constructionPayPerDaySum"]))!r}\t{sum(d["constructionLeftSum"] for d in L if ok(d["constructionLeftSum"]))!r}\t\n')
        ys = sorted({(y, nm) for (y, nm, sc) in greg} | set(popn))
        for (y, nm) in ys:
            H = greg.get((y, nm, 'H'), [])
            cd = cdr.get((y, nm), [])
            out['pop'].write(f'{s}\t{y}\t{nm}\t{popn.get((y, nm), float("nan"))!r}\t{(sum(cd) / len(cd) if cd else float("nan"))!r}\t'
                             f'{sum(d["popK"] for d in H if ok(d["popK"]))!r}\t{sum(d["healthDemand"] for d in H if ok(d["healthDemand"]))!r}\t'
                             f'{med([d["healthPrice"] for d in H])!r}\t{wmean([(d["infraFill"], d["popK"]) for d in H])!r}\t{wmean([(d["diseasePressure"], d["popK"]) for d in H])!r}\n')

        # bp3w：水道局の作り手×年末
        ww = defaultdict(list)   # (y, nm, region) -> [(recipe, dict)]
        for idx, r in rows(P('bp3w')):
            nm = C(r[idx['nation']])
            if nm not in NATIONS:
                continue
            y = yend(int(r[idx['q']]))
            d = {k: fnum(r[idx[k]]) for k in ['capacity', 'output', 'lastInputFill', 'lastMaterialFill', 'profitFactor', 'outPrice', 'outStock', 'infraFill', 'diseasePressure', 'sanitation', 'infraBudget',
                                              'mc', 'outPrev', 'outAfterSupply', 'infraNeed', 'infraGot']}
            d['tier'] = r[idx['tier']]; d['recipe'] = r[idx['recipe']]
            ww[(y, nm, r[idx['region']])].append(d)
        agg = defaultdict(list)   # (y, nm, scope, recipe) -> list of (region, [producers])
        regs = defaultdict(list)
        for (y, nm, reg), L in ww.items():
            tier = L[0]['tier']
            scopes = ['H', 'all'] if tier == 'H' else ['all']
            recs = sorted({d['recipe'] for d in L})
            for sc in scopes:
                agg[(y, nm, sc, '*')].append(L)
                for rc in recs:
                    agg[(y, nm, sc, rc)].append([d for d in L if d['recipe'] == rc])
        # 州の数（作り手の居ない州も数える）は bp3g から
        for (y, nm, sc), L in greg.items():
            regs[(y, nm, sc)] = L
        for (y, nm, sc, rc), LL in sorted(agg.items()):
            G = regs.get((y, nm, sc), [])
            nreg = len(G)
            withp = sum(1 for L in LL if any(d['capacity'] > 0 for d in L))
            prod = sum(1 for L in LL if any(d['output'] > 0 for d in L))
            P_ = [d for L in LL for d in L if d['capacity'] > 0]
            stock = sum(d['outStock'] for L in LL for d in L[:1] if ok(d['outStock']))   # 在庫は州の市場の物＝州ごとに 1 回
            budget = sum(L[0]['infraBudget'] for L in LL if ok(L[0]['infraBudget']))
            perPrice = sum(L[0]['infraBudget'] / L[0]['outPrice'] for L in LL if ok(L[0]['infraBudget']) and L[0]['outPrice'] > 0)
            mu = stock / perPrice if perPrice > 0 else float('nan')
            # 採算＞0 で産出のある州・採算 0 で産出のある州（州の作り手のどれか）・そのうち供給の追従の減り（産出＝0.85×前の産出）だけの物
            def pfpos(L): return any(d['output'] > 0 and d['profitFactor'] > 0 for d in L)
            def pf0(L): return any(d['output'] > 0 and d['profitFactor'] == 0 for d in L)
            def tail(L): return any(d['output'] > 0 and d['profitFactor'] == 0 and d['outPrev'] > 0 and abs(d['outAfterSupply'] / d['outPrev'] - 0.85) < 1e-6 for d in L)
            npos = sum(1 for L in LL if pfpos(L)); n0 = sum(1 for L in LL if pf0(L) and not pfpos(L)); nt = sum(1 for L in LL if tail(L) and not pfpos(L))
            need = sum(L[0]['infraNeed'] for L in LL if ok(L[0]['infraNeed']))
            got = sum(L[0]['infraGot'] for L in LL if ok(L[0]['infraGot']))
            # 必要・買えた量は作り手の居ない州も含めて bp3g から
            needG = sum(d['infraNeed'] for d in G if ok(d['infraNeed'])); gotG = sum(d['infraGot'] for d in G if ok(d['infraGot']))
            pom = med([d['outPrice'] / d['mc'] for d in P_ if d['mc'] > 0])
            cap = sum(d['capacity'] for L in LL for d in L if ok(d['capacity']))
            out['ww'].write(f'{s}\t{y}\t{nm}\t{sc}\t{rc}\t{nreg}\t{withp}\t{prod}\t{npos}\t{n0}\t{nt}\t{med([d["profitFactor"] for d in P_])!r}\t{med([d["lastInputFill"] for d in P_])!r}\t'
                            f'{med([d["lastMaterialFill"] for d in P_])!r}\t{stock!r}\t{budget!r}\t{mu!r}\t{med([L[0]["outPrice"] for L in LL])!r}\t'
                            f'{wmean([(d["infraFill"], d["popK"]) for d in G])!r}\t{wmean([(d["diseasePressure"], d["popK"]) for d in G])!r}\t{wmean([(d["sanitation"], d["popK"]) for d in G])!r}\t'
                            f'{sum(d["output"] for L in LL for d in L if ok(d["output"]))!r}\t{cap!r}\t'
                            f'{needG!r}\t{gotG!r}\t{(gotG / needG if needG > 0 else float("nan"))!r}\t{(stock / got if got > 0 else float("nan"))!r}\t{pom!r}\t{(cap / needG if needG > 0 else float("nan"))!r}\n')
    for f in out.values():
        f.close()


if __name__ == '__main__':
    main()
