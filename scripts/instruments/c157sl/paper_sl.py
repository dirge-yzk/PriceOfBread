# (1458) c157sl の紙の台本：基線の生（計器つき 10 種）の migcap_s と monlaw_s から、
# 国×四半期の越境の計画の流入 D（xbPlanNew の州の和）と、法の率 1 の越境の上限の和 R（xbCap の州の和÷その四半期の法の率）を組み、
# 旧の規則（今の (1449)・今の法の率の上限の和を D が超えたら 1 段締める）と新の規則（案 A′＝法の段ごとの目標・緩めない）と
# 記録だけの案 A（緩めあり）を、紙の上で 1 段ずつ寄せて並べる。
# 近似：D と R は基線の盤面のまま（法が変わった後の盤面の戻りを入れない）・議会の門・条約港・資本の要求は入れない・
# 四半期 q の判断は q−1 の末の migcap を読む。エンジンの関数は呼ばない（計器 migcap の写しの数を読むだけ）。
# 使い方：python paper_sl.py <基線の生のフォルダ> <出力の txt> [種の数]
import sys, os, collections

base = sys.argv[1]; out = sys.argv[2]; nseed = int(sys.argv[3]) if len(sys.argv) > 3 else 10
SEL, CLO = 0.5, 0.2          # ImmigrationSelectiveFrac・ImmigrationClosedFrac（Coefficients の既定）
FRAC = {0: 1.0, 1: SEL, 2: CLO}
WATCH = ["アメリカ", "イギリス", "フランス", "アルゼンチン", "オーストラリア"]

def target(D, R):
    """案 A の段：D≦R→0・R＜D≦R÷率（D×率≦R）→1・それより上→2。D が非有限なら None（何もしない）。"""
    if D != D or D in (float("inf"), float("-inf")): return None
    if D <= 0 or D <= R: return 0
    if D * SEL <= R: return 1
    return 2

lines = []
def P(s): lines.append(s)

tot = collections.Counter(); first = {}
for s in range(1, nseed + 1):
    ml = os.path.join(base, f"monlaw_s{s}.tsv"); mc = os.path.join(base, f"migcap_s{s}.tsv")
    if not (os.path.exists(ml) and os.path.exists(mc)): P(f"s{s} 表が無い"); continue
    law = {}; year = {}
    with open(ml, encoding="utf-8") as f:
        h = f.readline().rstrip("\n").split("\t"); iq, iy, inat, il = h.index("quarter"), h.index("year"), h.index("nation"), h.index("ImmigrationRestriction")
        for ln in f:
            c = ln.rstrip("\n").split("\t"); q = int(c[iq]); law[(q, c[inat])] = int(c[il]); year[q] = int(c[iy])
    D = collections.defaultdict(float); Rc = collections.defaultdict(float)
    with open(mc, encoding="utf-8") as f:
        h = f.readline().rstrip("\n").split("\t"); iq, inat, ipl, icp = h.index("quarter"), h.index("nation"), h.index("xbPlanNewKPerQuarter"), h.index("xbCapKPerQuarter")
        for ln in f:
            c = ln.rstrip("\n").split("\t"); k = (int(c[iq]), c[inat])
            D[k] += float(c[ipl]); cp = float(c[icp])
            if cp > 0: Rc[k] += cp   # NaN と負は 0 の側（エンジンと同じ向き）
    nations = sorted({n for (_, n) in law}); quarters = sorted(year)
    # 実際の段（基線＝旧の規則の木）
    realreach = {1: set(), 2: set()}
    real = collections.Counter(); realup = collections.Counter(); realdn = collections.Counter(); chain = 0; chainN = set()
    for n in nations:
        prev = None; tsel = None
        for q in quarters:
            v = law.get((q, n))
            if v is None: continue
            real[v] += 1
            if prev is not None and v > prev: realup[n] += 1
            if prev is not None and v < prev: realdn[n] += 1
            if prev == 0 and v == 1: tsel = q
            if prev == 1 and v == 2 and tsel is not None and q - tsel <= 2: chain += 1; chainN.add(n)
            if prev is not None and v > prev: realreach[v].add(n)
            prev = v
    # 紙：旧（判定の再現）・A′（新・緩めない）・A（記録・緩めあり）
    sim = {"old": {}, "Ap": {}, "A": {}}
    cnt = {k: collections.Counter() for k in sim}; sw = {k: collections.Counter() for k in sim}
    reach = {k: {1: set(), 2: set()} for k in sim}; loos = {k: set() for k in sim}
    agree_old = [0, 0]; ratio = collections.defaultdict(list)
    for n in nations:
        q0 = next((q for q in quarters if (q, n) in law), None)
        if q0 is None: continue
        for k in sim: sim[k][n] = law[(q0, n)]
        for q in quarters:
            if (q, n) not in law or q == q0: continue
            k0 = (q - 1, n)
            d = D.get(k0, 0.0); lv = law.get(k0, law[(q, n)]); r = Rc.get(k0, 0.0) / FRAC[lv]
            t = target(d, r)
            if n in WATCH and 1850 <= year[q] <= 1913 and r > 0: ratio[n].append(d / r)
            for k in sim:
                cur = sim[k][n]
                if k == "old":
                    want = cur
                    if cur != 2 and d > 0 and d == d and (Rc.get(k0, 0.0) / FRAC[lv]) * FRAC[cur] < d: want = cur + 1
                elif t is None: want = cur
                elif k == "Ap": want = max(cur, t) if cur != 2 else cur
                else: want = t
                nxt = cur + (1 if want > cur else -1 if want < cur else 0)
                if nxt != cur:
                    sw[k][n] += 1
                    if nxt < cur: loos[k].add(n)
                    if nxt >= 1 and n not in reach[k][nxt]: reach[k][nxt].add(n); first[(k, s, n, nxt)] = year[q]
                sim[k][n] = nxt; cnt[k][nxt] += 1
    P(f"s{s} 国 {len(nations)}・基線の実際：Open {real[0]} Selective {real[1]} Closed {real[2]}・Selective から 2 四半期以内に Closed {chain} 件（{len(chainN)} 国）・実際に Selective へ {len(realreach[1])} 国・Closed へ {len(realreach[2])} 国")
    P(f"   旧の紙の再現：Closed へ進んだ国 紙 {len(reach['old'][2])}・実際 {len(realreach[2])}・両方 {len(reach['old'][2] & realreach[2])}（紙は議会の門・条約港・資本の要求を入れない）")
    for k, nm in (("old", "旧（紙）"), ("Ap", "A′（新）"), ("A", "A（記録）")):
        P(f"   {nm}：Open {cnt[k][0]} Selective {cnt[k][1]} Closed {cnt[k][2]}・Selective へ {len(reach[k][1])} 国・Closed へ {len(reach[k][2])} 国・緩めた国 {len(loos[k])}・切り替え {sum(sw[k].values())}・1 国の切り替えの最大 {max(sw[k].values()) if sw[k] else 0}")
        tot[(k, 'sel')] += len(reach[k][1]); tot[(k, 'clo')] += len(reach[k][2]); tot[(k, 'loos')] += len(loos[k]); tot[(k, 'sw')] += sum(sw[k].values())
        tot[(k, 'swmax')] = max(tot[(k, 'swmax')], max(sw[k].values()) if sw[k] else 0)
        if k == "A": P(f"   A で緩めた国：{' '.join(sorted(loos[k]))[:300]}")
    for n in WATCH:
        v = ratio.get(n)
        if not v: P(f"   {n} 1850-1913：国が無いか R＝0"); continue
        v.sort(); P(f"   {n} 1850-1913 D÷R：中央 {v[len(v)//2]:.3g}・最大 {v[-1]:.3g}・D＞R の四半期 {sum(x > 1 for x in v)}/{len(v)}・D＞2R {sum(x > 2 for x in v)}")
    tot['chain'] += chain; tot['chainN'] += len(chainN)
P("# 合計（10 種）")
P(f"# 基線の実際の連鎖（Selective から 2 四半期以内に Closed）：{tot['chain']} 件・のべ {tot['chainN']} 国")
for k, nm in (("old", "旧（紙）"), ("Ap", "A′（新）"), ("A", "A（記録）")):
    P(f"# {nm}：Selective へのべ {tot[(k,'sel')]} 国・Closed へのべ {tot[(k,'clo')]} 国・緩めた国のべ {tot[(k,'loos')]}・切り替え {tot[(k,'sw')]}・1 国の最大 {tot[(k,'swmax')]}")
P("# 国ごとに初めて Selective（1）と Closed（2）へ進んだ年（A′・種ごと）")
byN = collections.defaultdict(dict)
for (k, s, n, lv), y in first.items():
    if k == "Ap": byN[(n, lv)][s] = y
for (n, lv) in sorted(byN):
    P(f"{n} {lv} " + " ".join(str(byN[(n, lv)].get(s, "-")) for s in range(1, nseed + 1)))
with open(out, "wb") as f: f.write(("\n".join(lines) + "\n").encode("utf-8"))
