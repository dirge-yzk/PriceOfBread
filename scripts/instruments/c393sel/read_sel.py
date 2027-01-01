# (2448) c393sel の読み手。決めは全て〈AI の推奨・確認待ち〉。事前登録＝measurements/m2448_20270102_prereg_sel.txt の [3]
#   畳む：python -I -X utf8 post_sel.py <生> <先> [種,…]（基線と線を、種 1〜10 と 11〜20 で別々に）
#   読む：python -I -X utf8 read_sel.py <線の生 M,S11> <基線を畳んだ置き場,…> <線を畳んだ置き場,…>
#   見込み：python -I -X utf8 read_sel.py --pre <基線を畳んだ置き場,…>（基線だけで、読む数・見分けられる最小の変化・効きの無い時に鳴る率）
# 【狙い】線の腕の中だけで読む（paydown_s と paydownfam_s）。外れたら採らない。
#   ① 下げた行の、次に売る値段÷払い：中央 0.95〜1.10・下から 10% が 0.85 以上（先読みの値段と本物の歩みが合う事の確かめ＝働きの証しではない。働きは単体の門と②）
#   ② 深い飢饉の前 3 か月〜後 6 か月の、切られた主食の行：残った隙間を埋めた割合＝(Σmin(量,不足)−Σmin(今の形の量,不足))÷(Σ不足−Σmin(今の形の量,不足)) が 0.50 以上。行が 20 本未満なら〈決められない〉。0.50 未満でも、埋まらなかった隙間の半分より多くが売り手の残り・お金・船で止まった行に在れば〈止めて読む〉（設計 §7 の条）
# 【世界】破れたら記録の先頭に書いて採る。種を対にせず、線の 20 種の中央÷基線の 20 種の中央で読む。
# 終わりの番号：1＝狙いの外れ／2＝決められない（表の欠け）／3＝世界の行が鳴った／0
import collections as C, csv, glob, math, os, random, re, statistics as st, sys
DEC = tuple(range(1780, 1950, 10)); PT = tuple(range(1790, 1951, 10)); VY = (1790, 1800, 1810, 1820, 1830, 1840, 1850, 1860, 1870, 1880, 1890, 1900, 1910, 1913, 1920, 1930, 1940, 1950)
csv.field_size_limit(1 << 30)
def tab(d, t):
    with open(f'{d}/{t}.tsv', encoding='utf-8') as f: return list(csv.DictReader(f, delimiter='\t'))
def load(P):
    sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'c379ob')); from read_ob import REF
    X = C.defaultdict(lambda: C.defaultdict(float)); n = C.Counter()
    for d in P.split(','):
        for r in tab(d, 'wq'):
            s, q = int(r['s']), int(r['q']); D = (1783 + q // 4) // 10 * 10; y = 1783 + (q + 1) // 4; X[s]['不', D] += float(r['unmet']); X[s]['必', D] += 1.1 * float(r['popMonths']); X[s]['人', y] += float(r['popK']); X[s]['産', y] += float(r['gdp']); n[s, y] += 1
        for r in tab(d, 'ng'): X[int(r['s'])]['輸', int(r['year'])] += float(r['importQty']) * REF[r['good']]
        for r in tab(d, 'rc'): s, q = int(r['s']), int(r['q']); X[s]['受', (1783 + q // 4) // 10 * 10] += float(r['recv'])
        for r in tab(d, 'me'): s, D = int(r['s']), int(r['decade']); X[s]['負', D] = float(r['merchNegK']); X[s]['商', D] = float(r['merchK'])
        for r in tab(d, 'md'): s, D = int(r['s']), int(r['decade']); X[s]['得', D] = float(r['take']); X[s]['損', D] = float(r['loss'])
        for r in tab(d, 'vo'): X[int(r['s'])]['揺', int(r['year'])] = float(r['spread'])
        for r in tab(d, 'fd'): s, D = int(r['s']), int(r['decade']); X[s]['飢', D] = float(r['over025'])
    R = []
    for s, x in sorted(X.items()):
        o = {'種': s}
        for D in DEC: o['不', D] = 100 * x['不', D] / x['必', D]; o['受', D] = x['受', D]; o['負', D] = 100 * x['負', D] / x['商', D]; o['深', D] = 100 * x['損', D] / (x['損', D] + x['得', D]); o['飢', D] = x['飢', D]
        for y in PT: o['輸', y] = x['輸', y]
        for y in (1850, 1900, 1949): o['人', y] = x['人', y] / n[s, y]; o['産', y] = x['産', y] / n[s, y]
        for y in VY: o['揺', y] = x['揺', y]
        o['負'] = 100 * sum(x['負', D] for D in DEC) / sum(x['商', D] for D in DEC); o['深'] = 100 * sum(x['損', D] for D in DEC) / sum(x['損', D] + x['得', D] for D in DEC); R.append(o)
    return R
# 世界の線：(名, 鍵, 点, 比か差か, 線, 鳴る点の数)
W = [('売り手の受け取り（越境の成約の額÷世界の物価・10 年の和）が 0.90 倍未満の 10 年', '受', DEC, 'lt', .90, 3), ('世界の輸入（基準の値段の重み）が 0.90 倍未満の点', '輸', PT, 'lt', .90, 3), ('食の届かなかった割合が ＋1 ポイント超の 10 年', '不', DEC, 'add', 1.0, 3),
     ('世界の人口が 0.97 倍未満の年', '人', (1850, 1900, 1949), 'lt', .97, 1), ('値段の揺れ（10%〜90% の幅）が 1.15 倍超の年', '揺', VY, 'gt', 1.15, 3), ('商人の手取りが 0 以下の月の割合が 2 倍超の 10 年', '負', DEC, 'gt', 2.0, 3),
     ('商人の赤字の深さが 2 倍超の 10 年', '深', DEC, 'gt', 2.0, 3), ('飢えの死が人口の 0.25% を超えた州×四半期が 2 倍超の 10 年', '飢', DEC, 'gt', 2.0, 3)]
md = lambda A, k: st.median(a[k] for a in A)
def world(A, B):
    out = []
    for name, k, P, how, th, need in W:
        v = [(p, md(A, (k, p)) - md(B, (k, p)) if how == 'add' else md(A, (k, p)) / max(1e-300, md(B, (k, p)))) for p in P]; h = [p for p, x in v if (x < th if how == 'lt' else x > th)]; out.append((name, len(h) >= need, h, v))
    return out
def band(B, k, n=1000):
    r = random.Random(2448); v = [b[k] for b in B]; x = sorted(st.median(r.choices(v, k=20)) / max(1e-300, st.median(r.choices(v, k=20))) for _ in range(n)); return x[int(.025 * n)], x[int(.975 * n) - 1]
def raw(P, t):
    for d in P.split(','):
        for p in sorted(glob.glob(f'{d}/{t}_s*.tsv')):
            with open(p, encoding='utf-8-sig') as f: yield int(re.search(r'_s(\d+)\.tsv$', p)[1]), list(csv.DictReader(f, delimiter='\t'))
def q(H, a):
    n, c = sum(H.values()), 0
    for b in sorted(H):
        c += H[b]
        if c >= a * n: return math.exp((b + .5) / 100)
def fill(R):
    F = lambda r, k: float(r[k]); s = sum(F(r, 'shortQty') for r in R); o = sum(min(F(r, 'oldQty'), F(r, 'shortQty')) for r in R); n = sum(min(F(r, 'newQty'), F(r, 'shortQty')) for r in R); return (n - o) / (s - o) if s > o else math.nan
def aim(P):
    """狙いの量 2 つ。返す値＝（外れたか, 決められないか）"""
    H = C.defaultdict(C.Counter); S = C.defaultdict(C.Counter); G = []; seeds = set()
    for s, T in raw(P, 'paydown_s'.replace('_s', '')):
        seeds.add(s)
        for r in T:
            g = r['group']
            for k, v in r.items():
                if k not in ('year', 'group', 'hist') and v: S[g][k] += float(v)
            for b in (r['hist'] or '').split(): a, c = b.split(':'); H[g][int(a)] += int(c)
    for s, T in raw(P, 'paydownfam'): G += [dict(r, s=s) for r in T]
    if not seeds or not any(H.values()): print('★★決められない：paydown_s が無い'); return False, True
    al = sum(H.values(), C.Counter()); m, lo = q(al, .5), q(al, .1); b1 = not (.95 <= m <= 1.10 and lo >= .85)
    print(f'{"★外れ" if b1 else "○"}［狙い①］下げた行の、次に売る値段÷払い：中央 {m:.3f}（0.95〜1.10）・下から 10% {lo:.3f}（0.85 以上）・行 {sum(al.values()):,}・種 {len(seeds)}')
    R = [r for r in G if float(r['shortQty']) > 0]; und = len(R) < 20; f = fill(R) if R else math.nan; b2 = not und and not f >= .5
    print(f'{"決められない（単体の門で決める）" if und else "★外れ" if b2 else "○"}［狙い②］深い飢饉の前後の、切られた主食の行で、残った隙間を埋めた割合 {f:.3f}（0.50 以上）・行 {len(R)}（不足の無い行 {len(G) - len(R)}）・起きた種 {len({r["s"] for r in R})}/{len(seeds)}')
    if R:
        for t, x in (('1 人', [r for r in R if r['one'] == '1']), ('2 人以上', [r for r in R if r['one'] != '1'])): print(f'   売り手 {t}：行 {len(x)}・割合 {fill(x) if x else math.nan:.3f}・止まり方 {dict(C.Counter(r["stop"] for r in x))}')
        gap = C.Counter()
        for r in R: gap[r['stop']] += max(0., float(r['shortQty']) - float(r['newQty']))
        tot = sum(gap.values()); far = sum(gap[k] for k in ('Left', 'Money', 'Sea')) / tot if tot > 0 else 0.
        if b2: print(f'   売り手の残り・お金・船で止まった隙間 {far:.2f}：{"★止めて読む（半分より多い＝設計 §7 の条）" if far > .5 else "半分以下＝〈止めて読む〉の条に当たらない"}')
        o = sum(min(float(r['oldQty']), float(r['shortQty'])) for r in R); s = sum(float(r['shortQty']) for r in R); up = lambda K: (sum(float(r['shortQty']) if r['stop'] in K else min(float(r['newQty']), float(r['shortQty'])) for r in R) - o) / (s - o) if s > o else math.nan
        print(f'   記録：必要の側で止まった行を全部埋めた時の割合 {up(("Need",)):.3f}・言い値でも買えずに閉じた行も埋めた時 {up(("Need", "NoBuy")):.3f}')
        Z = [r for r in R if float(r['demandQty']) < .01 * float(r['shortQty'])]; K = [r for r in R if float(r['demandQty']) >= .01 * float(r['shortQty'])]; print(f'   記録：先月の需要が不足の 1/100 未満の行 {len(Z)}・それを除いた割合 {fill(K) if K else math.nan:.3f}（行 {len(K)}）')
        print('   埋まらなかった隙間の、止まり方ごとの割合 ' + '・'.join(f'{k} {v / tot:.2f}' for k, v in gap.most_common()) if tot > 0 else '   隙間は残っていない')
    print('== 記録：切られた行（種の和）')
    for g, x in sorted(S.items()):
        if x['cutRows'] > 0: print(f'  {g}：切られた行 {x["cutRows"]:,.0f}・下げた行 {x["loweredRows"]:,.0f}・今の形へ戻した行 {x["keptRows"]:,.0f}・買わない行 {x["noBuyRows"]:,.0f}｜荷（基準の値段）{x["newRefQty"] / max(1e-300, x["oldRefQty"]):.2f} 倍・受け取り {x["newRecv"] / max(1e-300, x["oldRecv"]):.2f} 倍｜先月の需要の 2 か月分を超えた行 {x["overTwoOldRows"]:,.0f}→{x["overTwoNewRows"]:,.0f}｜止まり方 言い値 {x["stopAsk"]:,.0f}・必要 {x["stopNeed"]:,.0f}・売り手の側 {x["stopSell"]:,.0f}・残り {x["stopLeft"]:,.0f}・お金 {x["stopMoney"]:,.0f}・船 {x["stopSea"]:,.0f}｜次の値段 中央 {q(H[g], .5) if H[g] else math.nan:.3f}・外した行 {x["hitMoved"]:,.0f}')
    for g, x in sorted(S.items()):
        if x['cutRows'] > 0: print(f'  {g}：2 か月分を超えた行の荷÷切られた行の荷 {x["overTwoNewRefQty"] / max(1e-300, x["newRefQty"]):.2f}・目標が先月の需要の 2 倍を超える行 {x["targetTwoRows"]:,.0f}（2 か月分を超えた行のうち {x["overTwoTargetRows"]:,.0f}）｜言い値でも買えずに閉じた行 {x["shutRows"]:,.0f}・払いの安い売り手が残っていた行 {x["shutCheaperRows"]:,.0f}・着値の計算が済んでいない者が残った行 {x["shutOpenRows"]:,.0f}')
    lk, cr = sum(x['shutCheaperRefQty'] for x in S.values()), sum(x['crossRefQty'] for x in S.values()); print(f'  閉じ方の漏れ（設計 §7 の③・記録だけ）：見直せば買えた量÷国をまたぐ荷 {lk / max(1e-300, cr):.3%}{"（1% を超えた＝別の線で直す）" if lk > .01 * cr else "（1% 以下）"}')
    print(f'  主食の値段が基準の 3 倍を超えた州×月（種の和）{sum(x["deepMonths"] for x in S.values()):,.0f}'); return b1 or b2, und
def pre(P):
    B = load(P); print(f'基線だけ〈測〉・種 {len(B)}'); t = 2.0244 + .8512   # 両側 5%・検出力 80%・自由度 38
    for name, k, Pp, how, th, need in W: print(f'{name}：' + ' '.join(f'{p} {md(B, (k, p)):.4g}[{t * st.stdev(b[k, p] for b in B) * math.sqrt(2 / 20) / max(1e-300, st.mean(b[k, p] for b in B)):.1%}]' for p in Pp))
    print('  （［］＝20 種どうしで見分けられる最小の変化の割合）'); print(f'全体：0 以下の月 {md(B, "負"):.3f}%・赤字の深さ {md(B, "深"):.3f}%')
    r = random.Random(2448); hit = C.Counter()
    for _ in range(1000): hit.update({n: int(h) for n, h, _, _ in world(r.choices(B, k=20), r.choices(B, k=20))})
    print('効きの無い時に鳴る率（基線から 20 種ずつ重ねて引く・1,000 回）〈計算〉'); [print(f'  {k}：{v / 1000:.3f}') for k, v in hit.items()]
if __name__ == '__main__':
    if sys.argv[1] == '--pre': pre(sys.argv[2]); sys.exit(0)
    miss, und = aim(sys.argv[1]); B, A = load(sys.argv[2]), load(sys.argv[3]); print(f'== 世界（線の {len(A)} 種の中央÷基線の {len(B)} 種の中央・対にしない）')
    if len(A) != len(B): print('★★決められない：種の数が違う'); sys.exit(2)
    L = world(A, B)
    for (name, h, p, v), (_, k, *_ ) in zip(L, W): print(f'{"★鳴る" if h else "○"}［世界］{name}：{len(p)} 点｜' + ' '.join(f'{a} {x:.3f}' + ('' if k == '不' or (lambda b: b[0] <= x <= b[1])(band(B, (k, a))) else '＊') for a, x in v))
    print('  （＊＝基線だけを引き直した両側 5% の幅の外。食の割合は差）'); print(f'  産出 ' + ' '.join(f'{y} {md(A, ("産", y)) / md(B, ("産", y)):.3f}' for y in (1850, 1900, 1949)) + f'｜全体 0 以下の月 {md(B, "負"):.2f}→{md(A, "負"):.2f}%・赤字の深さ {md(B, "深"):.2f}→{md(A, "深"):.2f}%')
    A1, B1 = ([x for x in Q if x['種'] <= 10] for Q in (A, B))
    if any(x[1] for x in L) and A1 and B1: print('  鳴った行の、種 1〜10 だけの比（種 11〜20 の基線は 1 波古い）'); [print(f'    {n}：' + ' '.join(f'{a} {x:.3f}' for a, x in v)) for (n, h, _, v), (_, h0, *_ ) in zip(world(A1, B1), L) if h0]
    sys.exit(1 if miss else 3 if any(x[1] for x in L) else 2 if und else 0)
