# (1989) c286cr 線の頭の数え：通貨改革の件数・同じ国の改革の間の月数・待ちだけが止めた月の数。
# 使い方: python -I -X utf8 head_cr.py <生のフォルダ> [種...]（既定 1..10）
# 母集合＝fiscal_s（計器が選んだ 9 国・月の行）。改革の月＝currencyReformFlag=1（基線の見分け＝待ち＝係数の月数）。
# 門の再現（数え方 B）：記憶 currencyMemoryStock > 線 currencyMemoryLineStock（Fiscal.CurrencyMemoryBroken と同じ不等号・
#   行の値は月の決算の後＝次の月の頭の判定に使う値）・onGold=0・切下げゼロの連続月 ≥ 24（devaluedPerMonth>0 で 0 に戻す・
#   行の月の後で数える）。財源の比（FiscalFundingRatio）と MonetaryEnabled は表に無い＝数えに入れない（上界）。
# 〈待ちだけが止めた月〉＝この再現の条件が揃い、かつ同じ国の前の改革から 120 か月の内の月（改革の月の翌月から 120 か月目まで）。
import sys, os, collections
raw = sys.argv[1]; seeds = [int(s) for s in sys.argv[2:]] or list(range(1, 11))
CALM, CD = 24, 120
tot_ref = 0; gaps = []; blocked = 0; blocked_q = 0; cand = 0; cand_nations = collections.Counter()
for s in seeds:
    p = os.path.join(raw, f'fiscal_s{s}.tsv')
    with open(p, encoding='utf-8') as f:
        h = f.readline().rstrip('\n').split('\t')
        ix = {k: h.index(k) for k in ('monthIndex', 'nation', 'currencyMemoryStock', 'currencyMemoryLineStock', 'currencyReformFlag', 'onGold', 'devaluedPerMonth')}
        rows = collections.defaultdict(list)
        for line in f:
            c = line.rstrip('\n').split('\t')
            rows[c[ix['nation']]].append(c)
    for nat, rs in rows.items():
        rs.sort(key=lambda c: int(c[ix['monthIndex']]))
        last = None; calm = 0; bq = set()
        for c in rs:
            m = int(c[ix['monthIndex']])
            def fl(k):
                try: return float(c[ix[k]])
                except ValueError: return float('nan')
            dv = fl('devaluedPerMonth')
            calm = 0 if dv > 0 else calm + 1
            if c[ix['currencyReformFlag']] == '1':
                tot_ref += 1
                if last is not None: gaps.append(m - last)
                last = m
                print(f'reform seed={s} nation={nat} month={m}')
                continue
            ok = fl('currencyMemoryStock') > fl('currencyMemoryLineStock') and fl('onGold') == 0 and calm >= CALM
            if ok:
                cand += 1; cand_nations[nat] += 1
                if last is not None and m - last <= CD:
                    blocked += 1; bq.add(m // 3)
        blocked_q += len(bq)
print(f'seeds={len(seeds)} reforms={tot_ref} gaps={gaps} cond_months={cand} blocked_by_cooldown_months={blocked} blocked_quarters={blocked_q}')
print('cond_months_by_nation=' + ','.join(f'{k}:{v}' for k, v in cand_nations.most_common()))
