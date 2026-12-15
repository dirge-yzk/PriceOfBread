#!/usr/bin/env python3
"""lx1215 bandprobe3：1 腕の計器の生の表から、報告の 1〜6 番と E1 の物差しに使う値を抜き出す（生を消す前に走らせる）。

使い方：PYTHONUTF8=1 python3 -I agg3.py <計器のフォルダ> <出力の頭（例 out/E1_1）>
書く物：
  <頭>_jump.tsv      seed・nation・本国の主食の中央値（四半期ごと）と跳ねの印。種の崩れ始め q0（9 国の本国の主食の中央値が q30 の 100 倍を超えた最初の四半期）
  <頭>_win.tsv       1 番：崩れた種の q0−40〜q0+40 の国×四半期（bp3m を四半期に寄せた物＋fiscal_s の税と借り）
  <頭>_lf.tsv        1 番：信用で埋めた額を 層 と 州 に（q0 の前と後・崩れない種は全期間）
  <頭>_pay.tsv       2 番：国×年の払いの区分ごとの和・教育の欲しい量が縛られた州×月の数
  <頭>_hi.tsv        3 番：値段÷(参照×州の物価)≧1e3 の役務の売り上げ（国×層×財×10 年×買い手）
  <頭>_sewer.tsv     4 番：水道局の作り手×年末（英・仏・普・清の本国・1790〜1940 の 10 年ごと）
  <頭>_svc.tsv       5 番：役務×州×年末の〈能力＞0・産出 0・充足 0〉〈能力＞0・産出 0・採算 0〉の数（国×層×財×年）
  <頭>_seq.tsv       1 番の補い：9 国×四半期×全期間の少しの列（どの流れが先に立つか）
  <頭>_crit.tsv      E1 の物差しの元：物価 5 超の国×四半期・本国の役務の中央値（10 年ごと）・切り下げの余地＞貯蓄の国×月
"""
import csv
import math
import os
import re
import sys
from collections import defaultdict

NATIONS = ['清', 'ロシア', 'オスマン', 'フランス', 'イギリス', 'プロイセン', 'オーストリア', '日本', 'アメリカ']
SEW_NATIONS = ['イギリス', 'フランス', 'プロイセン', '清']
DEC_YEARS = set(range(1790, 1941, 10))
SERVICES = ['医療', '教育', '行政', '家事奉仕', '上下水道']
STAPLES = {'パン', '米', '野菜', 'ジャガイモ', 'トウモロコシ'}
WIN = 40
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


def yend(q):
    return 1783 + q // 4


# bp3m の列：四半期に寄せる時、流れ（月の和）と残高（四半期の末の値）
M_FLOW = ['claims', 'payable', 'devaluedAtRate', 'haircut', 'issue', 'lossFinancedDelta', 'backstopSum', 'backstopN',
          'lastRevenue', 'spendable', 'spendableOverLine',
          'payEdu', 'payAdmin', 'payInfra', 'payWelfare', 'paySoldier', 'payMilGoods', 'payFactoryBuild', 'paySubsidy',
          'monopolyNeg', 'stateFactoryNeg', 'stateOutTotal', 'eduRegions', 'eduBound', 'eduNeedCef', 'eduWant']
M_STOCK = ['priceLevel', 'costPriceLevel', 'fiatPressureAcc', 'gdpReal', 'gdpTrend', 'broadMoney', 'baseMoney', 'moRatio', 'moTrend',
           'convertibility', 'exchangeRate', 'govDebt', 'treasury', 'opulenceLine', 'savPos', 'savNeg', 'lossFinancedCum',
           'exportValue', 'importValue', 'immigration', 'emigration', 'foreignCapitalIn', 'capitalAbroad', 'payRate', 'devRoom', 'devCap', 'totSavAtDev']
F_FLOW = ['borrowedPerMonth', 'directTaxNetPerMonth', 'indirectRevenuePerMonth', 'ledgerTaxPerMonth', 'ledgerTariffPerMonth',
          'ledgerStateMonopolyPerMonth', 'ledgerBorrowPerMonth', 'ledgerDevaluePerMonth', 'ledgerInterestPerMonth', 'revenueBasePerMonth']
SEQ = ['priceLevel', 'moRatio', 'moTrend', 'broadMoney', 'savPos', 'haircut', 'issue', 'lossFinancedDelta', 'payEdu', 'paySoldier', 'payAdmin',
       'stateOutTotal', 'claims', 'payable', 'lastRevenue', 'spendableOverLine', 'treasury', 'govDebt', 'gdpReal', 'foreignCapitalIn']
PAY = ['payEdu', 'payAdmin', 'payInfra', 'payWelfare', 'paySoldier', 'payMilGoods', 'payFactoryBuild', 'paySubsidy', 'stateOutTotal', 'eduRegions', 'eduBound']


def main():
    ins, head = sys.argv[1], sys.argv[2]
    os.makedirs(os.path.dirname(head) or '.', exist_ok=True)
    seeds = sorted({int(m.group(1)) for n in os.listdir(ins) for m in [re.match(r'bp3m_s(\d+)\.tsv$', n)] if m})
    out = {k: open(f'{head}_{k}.tsv', 'w', encoding='utf-8', newline='\n') for k in ['jump', 'win', 'lf', 'pay', 'hi', 'sewer', 'svc', 'crit', 'seq']}
    out['seq'].write('seed\tnation\tq\t' + '\t'.join(SEQ) + '\thomeStapleMedian\n')
    out['jump'].write('seed\tnation\tq\thomeStapleMedian\tratioToQ30\tseedQ0\n')
    out['win'].write('seed\tq0\tq\trel\tnation\tmetric\tvalue\n')
    out['lf'].write('seed\tq0\tphase\tnation\tkind\tkey\ttier\tneed\tpopMonths\n')
    out['pay'].write('seed\tyear\tnation\tmetric\tvalue\n')
    out['hi'].write('seed\tdecade\tnation\ttier\tgood\tbuyer\tstatePay\tother\tregionMonths\n')
    out['svc'].write('seed\tyear\tnation\ttier\tgood\tcapPos\tcapPosOut0Fill0\tcapPosOut0Pf0\tcapPosOut0\n')
    out['crit'].write('seed\tkind\tkey1\tkey2\tkey3\tvalue\n')
    sewer_head = None

    for s in seeds:
        P = lambda t: os.path.join(ins, f'{t}_s{s}.tsv')
        # 国の名を元の 9 国へ（pop_s の nationUid）
        uid_first, name_uid = {}, {}
        for idx, r in rows(P('pop')):
            if r[idx['scope']] != 'N':
                continue
            u, nm = r[idx['nationUid']], r[idx['nation']]
            uid_first.setdefault(u, nm); name_uid.setdefault(nm, u)
        canon = {nm: uid_first[u] for nm, u in name_uid.items()}
        for n in NATIONS:
            canon.setdefault(n, n)
        C = lambda nm: canon.get(nm, nm)

        # 本国の主食の中央値（cearn_s：国×四半期・層が Colonial でない州）と州の物価
        st = defaultdict(list); stall = defaultdict(list)
        pl = {}
        for idx, r in rows(P('cearn')):
            q = int(r[idx['quarter']]); reg = r[idx['region']]
            pl[(q, reg)] = fnum(r[idx['regionPriceLevel']])
            if r[idx['tier']] == 'Colonial':
                continue
            nm = C(r[idx['nation']])
            v = fnum(r[idx['staplePrice']])
            if nm in NATIONS:
                st[(nm, q)].append(v); stall[q].append(v)
        allmed = {q: med(v) for q, v in stall.items()}
        base = allmed.get(30, float('nan'))
        q0 = None
        for q in sorted(allmed):
            if q >= 30 and allmed[q] > 100 * base:
                q0 = q; break
        for nm in NATIONS:
            b = med(st.get((nm, 30), []))
            for q in sorted(k[1] for k in st if k[0] == nm):
                m = med(st[(nm, q)])
                out['jump'].write(f'{s}\t{nm}\t{q}\t{m!r}\t{(m / b if b > 0 else float("nan"))!r}\t{q0 if q0 is not None else ""}\n')
        for q in sorted(allmed):
            out['jump'].write(f'{s}\t*\t{q}\t{allmed[q]!r}\t{(allmed[q] / base if base > 0 else float("nan"))!r}\t{q0 if q0 is not None else ""}\n')

        # bp3m：四半期に寄せる（9 国＝窓・物差し）と、年に寄せる（全ての国＝2 番）
        qagg = {}   # (nation, q) -> dict
        yagg = defaultdict(lambda: defaultdict(float))
        pl5 = 0; pl5_9 = 0; nq = 0; room_over = 0; room_over9 = 0; nmon = 0
        for idx, r in rows(P('bp3m')):
            if r[idx['warm']] == '1':
                continue
            q = int(r[idx['q']]); nm = C(r[idx['nation']])
            mq = int(r[idx['monthInQ']])
            nmon += 1
            room, sav = fnum(r[idx['devRoom']]), fnum(r[idx['savPos']])
            if room > sav and room > 0:
                room_over += 1
                if nm in NATIONS:
                    room_over9 += 1
            y = yend(q)
            ya = yagg[(y, nm)]
            for k in PAY:
                v = fnum(r[idx[k]])
                if not math.isnan(v):
                    ya[k] += v
            if nm not in NATIONS:
                if mq == 3:
                    nq += 1
                    if fnum(r[idx['priceLevel']]) > 5:
                        pl5 += 1
                continue
            d = qagg.setdefault((nm, q), defaultdict(float))
            for k in M_FLOW:
                v = fnum(r[idx[k]])
                if not math.isnan(v):
                    d[k] += v
            if mq == 3 or 'priceLevel' not in d:
                for k in M_STOCK:
                    d[k] = fnum(r[idx[k]])
            if mq == 3:
                nq += 1
                if fnum(r[idx['priceLevel']]) > 5:
                    pl5 += 1; pl5_9 += 1
        out['crit'].write(f'{s}\tpl5_all\t\t\t\t{pl5}\n{s}\tpl5_9\t\t\t\t{pl5_9}\n{s}\tnq_all\t\t\t\t{nq}\n')
        out['crit'].write(f'{s}\troomOverSav_all\t\t\t\t{room_over}\n{s}\troomOverSav_9\t\t\t\t{room_over9}\n{s}\tmonths_all\t\t\t\t{nmon}\n')
        for (y, nm), ya in sorted(yagg.items()):
            for k, v in ya.items():
                out['pay'].write(f'{s}\t{y}\t{nm}\t{k}\t{v!r}\n')
        # fiscal_s（国×月：monthIndex を四半期へ）
        fq = defaultdict(lambda: defaultdict(float))
        for idx, r in rows(P('fiscal')):
            nm = C(r[idx['nation']])
            if nm not in NATIONS:
                continue
            try:
                mi = int(r[idx['monthIndex']])
            except ValueError:
                continue
            q = mi // 3
            for k in F_FLOW:
                v = fnum(r[idx[k]])
                if not math.isnan(v):
                    fq[(nm, q)][k] += v
        # 全期間の筋（9 国×四半期・少しの列）：どの流れが先に立つか
        fs = out['seq']
        for (nm, q), d in sorted(qagg.items()):
            vals = [d.get(k, float('nan')) for k in SEQ] + [med(st.get((nm, q), []))]
            fs.write(f'{s}\t{nm}\t{q}\t' + '\t'.join(repr(v) for v in vals) + '\n')
        # 窓
        if q0 is not None:
            for (nm, q), d in qagg.items():
                if abs(q - q0) > WIN:
                    continue
                for k, v in d.items():
                    out['win'].write(f'{s}\t{q0}\t{q}\t{q - q0}\t{nm}\t{k}\t{v!r}\n')
                for k, v in fq.get((nm, q), {}).items():
                    out['win'].write(f'{s}\t{q0}\t{q}\t{q - q0}\t{nm}\tf_{k}\t{v!r}\n')
                for k in [(nm, q)]:
                    m = med(st.get(k, []))
                    out['win'].write(f'{s}\t{q0}\t{q}\t{q - q0}\t{nm}\thomeStapleMedian\t{m!r}\n')
        # 信用で埋めた額（層・州）
        lf = defaultdict(lambda: [0.0, 0])
        for idx, r in rows(P('bp3lf')):
            q = int(r[idx['q']]); nm = C(r[idx['nation']])
            ph = 'all' if q0 is None else ('pre' if q < q0 - WIN else 'winpre' if q < q0 else 'winpost' if q <= q0 + WIN else 'post')
            k = (ph, nm, r[idx['kind']], r[idx['key']], r[idx['tier']])
            lf[k][0] += fnum(r[idx['need']])
            p = fnum(r[idx['pops']])
            lf[k][1] += 1 if math.isnan(p) else p
        for (ph, nm, kd, key, tr), (v, n) in sorted(lf.items()):
            out['lf'].write(f'{s}\t{q0 if q0 is not None else ""}\t{ph}\t{nm}\t{kd}\t{key}\t{tr}\t{v!r}\t{n}\n')
        # 3 番
        hi = defaultdict(lambda: [0.0, 0.0, 0])
        for idx, r in rows(P('bp3hi')):
            q = int(r[idx['q']]); nm = C(r[idx['nation']])
            if nm not in NATIONS:
                continue
            dec = (yend(q) // 10) * 10
            k = (dec, nm, r[idx['tier']], r[idx['good']], r[idx['stateBuyer']])
            a = hi[k]
            a[0] += fnum(r[idx['statePay']]); a[1] += fnum(r[idx['other']]); a[2] += 1
        for (dec, nm, tr, g, b), (sp, ot, n) in sorted(hi.items()):
            out['hi'].write(f'{s}\t{dec}\t{nm}\t{tr}\t{g}\t{b}\t{sp!r}\t{ot!r}\t{n}\n')
        # 4 番
        for idx, r in rows(P('bp3w')):
            if sewer_head is None:
                sewer_head = [h for h, _ in sorted(idx.items(), key=lambda t: t[1])]
                out['sewer'].write('seed\tyearEnd\t' + '\t'.join(sewer_head) + '\n')
            q = int(r[idx['q']]); nm = C(r[idx['nation']])
            if nm not in SEW_NATIONS or r[idx['tier']] != 'H' or yend(q) not in DEC_YEARS:
                continue
            r2 = list(r); r2[idx['nation']] = nm
            out['sewer'].write(f'{s}\t{yend(q)}\t' + '\t'.join(r2) + '\n')
        # 5 番
        sv = defaultdict(lambda: [0, 0, 0, 0])
        for idx, r in rows(P('bp3e')):
            q = int(r[idx['q']]); nm = C(r[idx['nation']])
            cap, o = fnum(r[idx['capacity']]), fnum(r[idx['output']])
            if not cap > 0:
                continue
            k = (yend(q), nm, r[idx['tier']], r[idx['good']])
            a = sv[k]; a[0] += 1
            if o == 0:
                a[3] += 1
                if fnum(r[idx['lastInputFill']]) == 0:
                    a[1] += 1
                if fnum(r[idx['profitFactor']]) == 0:
                    a[2] += 1
        for (y, nm, tr, g), a in sorted(sv.items()):
            out['svc'].write(f'{s}\t{y}\t{nm}\t{tr}\t{g}\t{a[0]}\t{a[1]}\t{a[2]}\t{a[3]}\n')
        # E1 の物差し 2：本国の役務の中央値（sellr の年末・10 年ごと・州×財に寄せる）
        tier = {}
        for idx, r in rows(P('cearn')):
            tier[(int(r[idx['quarter']]), r[idx['region']])] = r[idx['tier']]
        seen = set(); vals = defaultdict(list)
        for idx, r in rows(P('sellr')):
            y = int(r[idx['year']])
            if y not in DEC_YEARS:
                continue
            g = r[idx['good']]
            if g not in SERVICES:
                continue
            nm = C(r[idx['ownerNation']])
            if nm not in NATIONS:
                continue
            k = (y, r[idx['region']], g)
            if k in seen:
                continue
            seen.add(k)
            q = int(r[idx['q']])
            if tier.get((q, r[idx['region']])) == 'Colonial':
                continue
            p = pl.get((q, r[idx['region']]), float('nan'))
            vals[(y, nm, g)].append(fnum(r[idx['price']]) / (0.6 * p))
        for (y, nm, g), v in sorted(vals.items()):
            out['crit'].write(f'{s}\thomeSvcMedian\t{y}\t{nm}\t{g}\t{med(v)!r}\n')
    for f in out.values():
        f.close()


if __name__ == '__main__':
    main()
