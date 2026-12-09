# (1729) 線 c217dv の紙の台本（累積の切り下げの記憶に出口を足す線）。基線の生と腕の生に同じ定義で掛けて並べる（どれも記録・採否の門にしない）。
# 呼び方：python -X utf8 -I read_dv.py <基線の生> <腕の生 または -> <種の起点 1|11> [種の数=10] [--thr 0.02]
#   合流の読み手（read_m1728.sh の写し）の末の行：python -X utf8 -I $S/c217dv/read_dv.py "$BASE" "$INS" $SB 10 > "$OUT/read_dv.txt"
# 読む表（エンジンの関数を呼ばない・表の列だけ）：
#   nation_s（全ての国・四半期）：ledgerDevalueCumulative（国庫の台帳の切り下げの累計）・nominalGdpPerYear・sovereignDefaultCumulativeCount
#   mintcap_s（全ての国・四半期の末）：law（0＝不換・1 銀・2 金）・onGold（兌換に加入）
#   crownpc_s（全ての国・四半期）：recentRegimeChangesIndex（同じ薄れの式＝政変の無い四半期の比 1−x(q)/x(q−1) が四半期 q の置き換わり率 r）
#   fiscal_s（選んだ 9 国・月ごと）：(1729) の 4 列（無い生は na＝基線 m1728 の生には無い）：currencyMemoryStock（エンジンの記憶・四半期の末の月は薄れの前）・
#     currencyMemoryUnfadedStock（計器が自分で足した記憶＝薄れの無い旧の規則・改革の赦しは同じ式）・currencyMemoryLineStock（閾値×月の名目GDP）・
#     currencyReformFlag（この月に通貨改革）。四半期の末の月＝monthIndex が 3 の倍数（四半期 monthIndex÷3−1）
#   invfin_s（M だけ・S11 の名簿に無い）：distrust（資本逃避の不信）
# 記録の行：
#   D1 切り下げ：台帳の累計が増えた国×四半期・額（全ての国）
#   D2 兌換：加入へ戻った回数（onGold 0→1）・〈加入 ×〉の国×四半期（金属の法なのに onGold 0＝tp20 F4 の表示）・不換の法の国×四半期（全ての国）
#   D3 通貨改革の回数（列のある生だけ・9 国）
#   D4 記憶の線を越えた国×四半期：(a) 列（エンジンの記憶・9 国）(b) 列（薄れの無い記憶＝同じ盤面の旧の規則・9 国）
#      (c) 組み直し＝台帳の累計の差（全ての国・改革を引けない＝旧の規則の上界）(d) 紙の予言＝(c) に国の r を四半期ごとに掛けた薄れ（全ての国）
#   D5 戻れる上界：〈加入 ×〉の四半期のうち (c) は線の上・(d) は線の下の物と、その連（＝薄れで改革なしに加入できる機会の上界・他の門〔覆い・支払い率〕は見ない）
#   D6 半減期：国ごとの r の中央 → ln2÷−ln(1−r)（四半期・国の中央）
#   D7 資本逃避の不信：(列) invfin の distrust の和（M だけ）／(c)(d) 紙＝Σ clamp01(記憶÷月の名目GDP−閾値)（全ての国×四半期・組み直しと紙の薄れ）
#   D8 国の不履行（nation_s の最後の値の和・全ての国）
#   I0 旗 0 の恒等の確かめ：currencyMemoryStock と currencyMemoryUnfadedStock の字の違う行の数（旗 0 の腕は 0 であるべき）
# 周りの量（戦争・空洞化・NG）は合流の読み手の既にある台本（warcount.py・an_h2.py・ng.sh）が数える。
import sys, os, csv, math

csv.field_size_limit(1 << 30)
NEW = ('currencyMemoryStock', 'currencyMemoryUnfadedStock', 'currencyMemoryLineStock', 'currencyReformFlag')


def table(d, name, s, cols):
    p = os.path.join(d, f'{name}_s{s}.tsv')
    if not os.path.exists(p):
        return None, None
    with open(p, 'r', encoding='utf-8', newline='') as f:
        r = csv.reader(f, delimiter='\t')
        h = next(r, None)
        if h is None:
            return [], {}
        ix = {c: h.index(c) for c in cols if c in h}
        return [row for row in r if len(row) >= len(h)], ix


def num(x):
    try:
        v = float(x)
        return v if math.isfinite(v) else None
    except ValueError:
        return None


def median(a):
    a = sorted(a)
    return a[len(a) // 2] if a else float('nan')


def clamp01(x):
    return 0.0 if x < 0 else 1.0 if x > 1 else x


def rates(d, s):
    """crownpc の政変の記憶の比から国ごと四半期ごとの r（政変の無い四半期だけ・0〜0.2 の物）。"""
    rows, ix = table(d, 'crownpc', s, ('quarter', 'nation', 'recentRegimeChangesIndex'))
    if rows is None or 'recentRegimeChangesIndex' not in ix:
        return {}
    by = {}
    for r in rows:
        by.setdefault(r[ix['nation']], []).append((int(r[ix['quarter']]), num(r[ix['recentRegimeChangesIndex']])))
    out = {}
    for n, a in by.items():
        a.sort()
        m = {}
        for (q0, x0), (q1, x1) in zip(a, a[1:]):
            if q1 == q0 + 1 and x0 is not None and x1 is not None and x0 > 1e-9 and x1 < x0:
                rr = 1.0 - x1 / x0
                if 0 < rr < 0.2:
                    m[q1] = rr
        out[n] = m
    return out


def one(d, s, thr):
    R = {}
    # --- mintcap_s（全ての国の兌換）---
    mrows, mix = table(d, 'mintcap', s, ('q', 'nation', 'law', 'onGold'))
    gold = {}
    rejoin = closed = fiat = 0
    if mrows:
        by = {}
        for r in mrows:
            by.setdefault(r[mix['nation']], []).append((int(r[mix['q']]), int(float(r[mix['law']])), int(float(r[mix['onGold']]))))
        for n, a in by.items():
            a.sort()
            prev = None
            for q, law, ongold in a:
                gold[(n, q)] = (law, ongold)
                if law == 0:
                    fiat += 1
                elif ongold == 0:
                    closed += 1
                if prev == 0 and ongold == 1:
                    rejoin += 1
                prev = ongold
    R.update(rejoin=rejoin if mrows else None, closed=closed if mrows else None, fiat=fiat if mrows else None)
    # --- fiscal_s（(1729) の列）---
    rows, ix = table(d, 'fiscal', s, ('monthIndex', 'nation') + NEW)
    has_new = bool(rows) and all(c in ix for c in NEW)
    reforms = ov_a = ov_b = ident_diff = 0
    if has_new:
        for r in rows:
            m, u, ln, rf = (r[ix[c]] for c in NEW)
            if m != u:
                ident_diff += 1
            if (num(rf) or 0) > 0:
                reforms += 1
            if int(r[ix['monthIndex']]) % 3 == 0:
                mv, uv, lv = num(m), num(u), num(ln)
                if mv is not None and lv is not None and lv > 0 and mv > lv:
                    ov_a += 1
                if uv is not None and lv is not None and lv > 0 and uv > lv:
                    ov_b += 1
    R.update(reforms=reforms if has_new else None, ov_a=ov_a if has_new else None, ov_b=ov_b if has_new else None,
             ident_diff=ident_diff if has_new else None)
    # --- nation_s（全ての国）---
    rr = rates(d, s)
    allr = [v for m in rr.values() for v in m.values()]
    rstd = median(allr) if allr else 0.0088
    nrows, nix = table(d, 'nation', s, ('quarter', 'nation', 'ledgerDevalueCumulative', 'nominalGdpPerYear', 'sovereignDefaultCumulativeCount'))
    devQ = 0; devS = 0.0; cl_c = cl_d = 0; ov_c = ov_d = up_q = up_ep = 0; defaults = 0; hl = []; dis_c = dis_d = 0.0
    if nrows:
        by = {}
        for r in nrows:
            by.setdefault(r[nix['nation']], []).append(r)
        for n, a in by.items():
            a.sort(key=lambda r: int(r[nix['quarter']]))
            base = None; f = 0.0; last = None; was_up = False
            mr = rr.get(n, {})
            rn = median(list(mr.values())) if mr else rstd
            if mr:
                hl.append(math.log(2) / -math.log(1 - rn))
            for r in a:
                q = int(r[nix['quarter']])
                c = num(r[nix['ledgerDevalueCumulative']])
                gdp = num(r[nix['nominalGdpPerYear']])
                if c is None:
                    continue
                if base is None:
                    base = c; last = c
                if c - last > 0:
                    devQ += 1; devS += c - last
                rec = c - base
                f = (f + (c - last)) * (1.0 - mr.get(q, rn))
                last = c
                if gdp is None or not gdp > 0:
                    was_up = False
                    continue
                gm = gdp / 12.0
                line = thr * gm
                dis_c += clamp01(rec / gm - thr); dis_d += clamp01(f / gm - thr)
                oc, od = rec > line, f > line
                ov_c += oc; ov_d += od
                lg = gold.get((n, q))
                up = oc and not od and lg is not None and lg[0] > 0 and lg[1] == 0
                up_q += up; cl_c += oc and lg is not None and lg[0] > 0 and lg[1] == 0; cl_d += od and lg is not None and lg[0] > 0 and lg[1] == 0
                if up and not was_up:
                    up_ep += 1
                was_up = up
            dc = num(a[-1][nix['sovereignDefaultCumulativeCount']]) if 'sovereignDefaultCumulativeCount' in nix else None
            defaults += int(dc or 0)
    R.update(devQ=devQ, devS=devS, cl_c=cl_c, cl_d=cl_d, ov_c=ov_c, ov_d=ov_d, up_q=up_q, up_ep=up_ep, defaults=defaults, dis_c=dis_c, dis_d=dis_d,
             rstd=rstd, hl=median(hl) if hl else float('nan'))
    # --- invfin_s ---
    irows, iix = table(d, 'invfin', s, ('distrust',))
    R['distrust'] = None if irows is None or 'distrust' not in iix else sum(v for v in (num(r[iix['distrust']]) for r in irows) if v is not None)
    return R


def fmt(v, k=0):
    if v is None:
        return 'na'
    if isinstance(v, float):
        return f'{v:.{k}f}'
    return str(v)


KEYS = [('devQ', 'D1 切り下げの国×四半期（全ての国）', 0), ('devS', 'D1 切り下げの額（全ての国）', 0),
        ('rejoin', 'D2 加入へ戻った回数（全ての国）', 0), ('closed', 'D2 〈加入 ×〉の国×四半期（金属の法・全ての国）', 0), ('fiat', 'D2 不換の法の国×四半期', 0),
        ('reforms', 'D3 通貨改革（列・9 国）', 0),
        ('ov_a', 'D4a 線の上の国×四半期（列・エンジンの記憶・9 国）', 0), ('ov_b', 'D4b 線の上の国×四半期（列・薄れの無い記憶・9 国）', 0),
        ('ov_c', 'D4c 線の上の国×四半期（組み直し・旧の上界・全ての国）', 0), ('ov_d', 'D4d 線の上の国×四半期（紙の薄れ・全ての国）', 0),
        ('cl_c', 'D5 〈加入 ×〉のうち線の上（組み直し）', 0), ('cl_d', 'D5 〈加入 ×〉のうち線の上（紙の薄れ）', 0),
        ('up_q', 'D5 戻れる上界の四半期（全ての国）', 0), ('up_ep', 'D5 戻れる上界の連（全ての国）', 0),
        ('distrust', 'D7 資本逃避の不信の和（列・invfin）', 3), ('dis_c', 'D7c 紙の不信の和（組み直し）', 1), ('dis_d', 'D7d 紙の不信の和（紙の薄れ）', 1),
        ('defaults', 'D8 国の不履行（全ての国）', 0), ('ident_diff', 'I0 記憶の 2 列の違う行', 0)]


def main():
    args = sys.argv[1:]
    thr = 0.02
    if '--thr' in args:
        i = args.index('--thr'); thr = float(args[i + 1]); del args[i:i + 2]
    base, arm, sb = args[0], args[1], int(args[2])
    n = int(args[3]) if len(args) > 3 else 10
    arms = [('基線', base)] + ([('腕', arm)] if arm != '-' else [])
    print(f'(1729) read_dv 閾値 {thr}（月の名目GDP 比）・種 {sb}〜{sb + n - 1}・基線 {base}・腕 {arm}')
    tot = {lab: {k: None for k, _, _ in KEYS} for lab, _ in arms}
    print('種\t生\t' + '\t'.join(k for k, _, _ in KEYS) + '\tr中央\t半減期q')
    for s in range(sb, sb + n):
        for lab, d in arms:
            R = one(d, s, thr)
            print(f'{s}\t{lab}\t' + '\t'.join(fmt(R.get(k), p) for k, _, p in KEYS) + f"\t{R['rstd']:.5f}\t{R['hl']:.0f}")
            for k, _, _ in KEYS:
                v = R.get(k)
                if v is not None:
                    tot[lab][k] = (tot[lab][k] or 0) + v
    print('--- 合計')
    for k, name, p in KEYS:
        line = f'{name}：' + '・'.join(f'{lab} {fmt(tot[lab][k], p)}' for lab, _ in arms)
        if len(arms) == 2 and tot['基線'][k] and tot['腕'][k] is not None:
            line += f'・腕÷基線 {tot["腕"][k] / tot["基線"][k]:.3f}'
        print(line)


if __name__ == '__main__':
    main()
