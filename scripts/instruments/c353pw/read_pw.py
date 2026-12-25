"""(2273) c353pw 助走の天候と注文の読み手（事前登録 measurements/m2273_20261225_prereg_pw.txt）。
使い方：python -I -X utf8 read_pw.py gate <M の生> <種の始め> <本数>            … 門 P1・P2（1 つでも外れるか、読めない生なら終了 1）
        python -I -X utf8 read_pw.py rec <基線の M の生> <新しい M の生> <種の始め> <本数>  … 記録だけ（四半期 39・159 の人口・払える率・いつも終了 0＝採否に使わない）
P1＝opening_s の時点 opened の 61 国の行が、並べた種の全てで全ての列まで字のまま同じ。P2＝aib_s の四半期 0 の未着工の注文が 9 国の和で 0（支払い率で戻って注文を数えなかった国が在れば〈読めない〉）。"""
import statistics as st, sys
N9 = '清,フランス,日本,イギリス,アメリカ,ロシア,プロイセン,オスマン,オーストリア'.split(',')
PEND = ('pendIdleOtherCount', 'pendTreasuryLowCount', 'pendGateClosedCount'); NATIONS = 61

def rows(path):
    with open(path, encoding='utf-8-sig') as f:
        h = None
        for l in f:
            if l[0] == '#': continue
            c = l.rstrip('\n').split('\t')
            if h is None: h = c; continue
            yield h, c

def p1(d, seeds):
    first = None; bad = []
    for s in seeds:
        g = {}
        for h, c in rows(f'{d}/opening_s{s}.tsv'):
            if c[0] == 'opened': g[c[h.index('nation')]] = c
        if len(g) != NATIONS or len(h) < 48: return False, f'種 {s} 読めない：opened の行が {len(g)} 国・{len(h)} 列（{NATIONS} 国・48 列以上が要る）'
        if first is None: first = g; head = h; continue
        cols = {head[k] for n in first for k in range(len(head)) if first[n][k] != g.get(n, [None] * len(head))[k]}
        nat = sum(first[n] != g.get(n) for n in first)
        if cols: bad.append(f'種 {s}：{nat} 国・{len(cols)} 列 {sorted(cols)[:6]}')
    return not bad, f'{len(seeds)} 種×{NATIONS} 国×{len(head)} 列・種 {seeds[0]} と違う種 {len(bad)}' + ''.join('\n   ' + b for b in bad)

def p2(d, seeds):
    tot = 0; out = []
    for s in seeds:
        q0 = {}; start = []; year = []; blind = []
        for h, c in rows(f'{d}/aib_s{s}.tsv'):
            q = int(c[0])
            if q > 3: break
            r = dict(zip(h, c)); idle = sum(int(r[k]) for k in PEND); n = r['nation']
            if q == 0:
                q0[n] = idle
                if int(r['calls']) - int(r['returnFundingCount']) < 1: blind.append(n)
                if int(r['startedCount']): start.append(f"{n} {r['startedGoods']}")
            elif q == 3 and int(r['calls']) > 1 and idle: year.append(f'{n} {idle}')
        lack = [n for n in N9 if n not in q0]
        if lack: return False, f'種 {s} 読めない：四半期 0 の行が無い国 {lack}（POB_INSTRUMENTS_NATIONS に 9 国を渡して走らせ直す）'
        if blind: return False, f'種 {s} 読めない：四半期 0 に支払い率で戻り、注文を数えていない国 {blind}'
        x = sum(q0.values()); tot += x
        out.append(f"   種 {s}：{x} 件 {[f'{n} {v}' for n, v in q0.items() if v]}・四半期 0 の着工 {start}｜選んでいない国の 1783 年の和 {year}")
    return tot == 0, f'四半期 0 の未着工の注文の和 {tot} 件\n' + '\n'.join(out)

def pops(d, seeds, qs):
    g = {}
    for s in seeds:
        w = dict.fromkeys(qs, 0.0)
        for h, c in rows(f'{d}/nation_s{s}.tsv'):
            q = int(c[0])
            if q > max(qs): break
            if q in qs:
                v = float(c[h.index('populationK')]); w[q] += v
                if c[h.index('nation')] in N9: g.setdefault((c[h.index('nation')], q), []).append(v)
        for q in qs: g.setdefault(('世界', q), []).append(w[q])
    return g

def pay(d, seeds):
    n = a = 0; nat = {}; by = []
    for s in seeds:
        a0 = a
        for h, c in rows(f'{d}/fiscal_s{s}.tsv'):
            if n == 0: iy, ip, iN = h.index('year'), h.index('payRateShare'), h.index('nation')
            if int(c[iy]) <= 1850: continue
            n += 1
            if not float(c[ip]) >= 1: a += 1; nat[c[iN]] = nat.get(c[iN], 0) + 1
        by.append(a - a0)
    return a, n, nat, by

m = sys.argv[1]
if m == 'gate':
    d = sys.argv[2]; S = list(range(int(sys.argv[3]), int(sys.argv[3]) + int(sys.argv[4]))); ok = True
    for name, f in (('P1 助走の直後の盤は種によらない', p1), ('P2 助走は注文を残さない', p2)):
        o, t = f(d, S); ok &= o; print(('当たり ' if o else '★外れ ') + name + '：' + t)
    print('判定:', '門は 2 つとも通る' if ok else '★門が破れた（線を採らない）'); sys.exit(not ok)
if m == 'rec':
    b, a = sys.argv[2:4]; S = list(range(int(sys.argv[4]), int(sys.argv[4]) + int(sys.argv[5]))); Q = (39, 159)
    x, y = pops(b, S, Q), pops(a, S, Q); f = lambda v: f'{st.median(v):,.0f}（{min(v):,.0f}〜{max(v):,.0f}）' if v else '無し'
    print('四半期\t国\t基線の中央（最小〜最大）千人\t新\t中央の比\t新の中央は基線の幅の\t幅の外の種（下・上）')
    for q in Q:
        for n in ['世界'] + N9:
            u, v = x.get((n, q), []), y.get((n, q), [])
            if not u or not v: print(f'{q}\t{n}\t{f(u)}\t{f(v)}'); continue
            c = st.median(v); w = '下' if c < min(u) else '上' if c > max(u) else '中'
            print(f'{q}\t{n}\t{f(u)}\t{f(v)}\t{c / st.median(u):.3f}\t{w}\t{sum(k < min(u) for k in v)}・{sum(k > max(u) for k in v)}')
    (a0, n0, g0, y0), (a1, n1, g1, y1) = pay(b, S), pay(a, S); r0, r1 = a0 / n0, a1 / n1
    print(f'払える率 1 未満の月（1850 年より後・分母は計器の 9 国の国×月）：基線 {a0}/{n0}＝{r0:.2%} 種ごと {y0} {g0}\n 新 {a1}/{n1}＝{r1:.2%} 種ごと {y1} {g1}')
    print('〈世界の数〉2% を超え、かつ基線の 3 倍を超える:', '★触れた＝記録の先頭に書いて採る' if r1 > .02 and r1 > 3 * r0 else '触れない')
