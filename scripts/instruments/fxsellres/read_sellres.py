"""fx/sellres（捨てた本位金属の準備を商人に買わせる売りを消す線）の読み手。読むだけ。登録＝measurements/fx_sellres_20270102_prereg.txt。
設計の台本 allcap.py・anacap.py・rs3_otto.py・rs3_mint2.py・rs3_guard.py の、採否に使う式だけを 1 本へ写した物。
使い方：python -I -X utf8 read_sellres.py <計器つき 10 種の生のフォルダ> [基準の生のフォルダ] [最初の種＝1。種 11〜20 を読むだけの時は 11]
  1 つ＝その生の数だけ。2 つ＝通る線 P1・P2、止める線 S3、世界の数（基準との差÷登録の幅）も出す。入力＝mintcap・mbill・popyear・nation の _s<種>（最初の種から 10 本）。
"""
import collections as C, math, statistics as S, sys

SEEDS = range(1, 11)
SPANS = ((1800, 1850), (1850, 1900), (1900, 1950))
num = lambda x: (lambda v: v if v == v else 0.0)(float(x or 0))


def table(folder, name, seed, cut=-1):
    with open(f'{folder}/{name}_s{seed}.tsv', encoding='utf-8-sig') as f:
        head = {k: i for i, k in enumerate(f.readline().rstrip('\n').split('\t'))}
        for line in f:
            yield head, line.rstrip('\n').split('\t', cut)


def ottoman(folder, seed):
    """オスマンが銀本位をやめた最初の四半期と、その首都の商人：返し残しの月が増えたか・貯蓄（食の何か月分）が半分未満か・8 年で半分へ戻ったか・後 3 年の破産（千人）。替わらないか、前の年の貯蓄か次の年の表が無ければ None＝読めない。替わった年か次の年に首都の商人の食の代金が無い（居なくなった）種は、両方とも害の側に数える（登録 [9] f）。"""
    last = when = None
    for h, v in table(folder, 'mintcap', seed):
        if v[h['nation']] != 'オスマン': continue
        if last == '1' and v[h['law']] != '1':
            when = ((1783 * 4 + int(v[h['q']])) // 4, v[h['capRegion']]); break
        last = v[h['law']]
    if when is None: return None
    y, cap = when; rows = {}; end = 0
    for h, v in table(folder, 'mbill', seed):
        end = max(end, int(v[0]))
        if v[h['region']] == cap: rows[int(v[0])] = {k: num(v[h[k]]) for k in ('savF', 'foodMonthsK', 'leftMonths', 'bankruptK')}
    g = lambda t, k: rows.get(t, {}).get(k, 0.0)
    sav = lambda t: g(t, 'savF') / g(t, 'foodMonthsK') if g(t, 'foodMonthsK') > 0 else float('nan')
    s0, s1 = sav(y - 1), min(sav(y), sav(y + 1))
    if not s0 > 0 or y + 1 > end: return None
    gone = not (math.isfinite(sav(y)) and math.isfinite(sav(y + 1)))
    back = [sav(y + k) / s0 for k in range(2, 9) if y + k in rows] if s0 > 0 else []
    return dict(year=y, left=gone or g(y, 'leftMonths') + g(y + 1, 'leftMonths') > g(y - 1, 'leftMonths') + g(y - 2, 'leftMonths'),
                half=gone or s1 < .5 * s0, back=bool(back) and max(back) >= .5, ratio=s1 / s0 if s0 > 0 else float('nan'),
                broke=sum(g(y + k, 'bankruptK') for k in range(3)))


def amsterdam(folder, seed):
    """読むだけ（登録 [9] b）：売りが 1783 年の最初の月から起きていたオランダの首都の商人の 1783〜1799 年。貯蓄（食の何か月分）の平均と最小・返し残しの月の和・破産の和（千人）。"""
    sav, left, broke = [], 0.0, 0.0
    for h, v in table(folder, 'mbill', seed):
        if v[h['region']] != 'アムステルダム' or int(v[0]) >= 1800: continue
        g = lambda k: num(v[h[k]])
        left += g('leftMonths'); broke += g('bankruptK')
        if g('foodMonthsK') > 0: sav.append(g('savF') / g('foodMonthsK'))
    return S.mean(sav), min(sav), left, broke


def mint(folder, seed):
    """実際の買い÷計器の影（十年ごとの最小・影が 1 単位以下の十年は読まない）と、1790〜1809 年の銀の買いの和。"""
    dec = C.defaultdict(lambda: [0.0] * 4); early = 0.0
    for h, v in table(folder, 'mintcap', seed):
        y = int(v[0]); z = dec[y // 10 * 10]; g = lambda k: num(v[h[k]])
        ag = g('boughtCapAg') + g('boughtOtherAg')
        z[0] += ag; z[1] += g('oldShadowAg'); z[2] += g('boughtCapAu') + g('boughtOtherAu'); z[3] += g('oldShadowAu')
        if 1790 <= y < 1810: early += ag
    low = lambda i: min((z[i] / z[i + 1] for z in dec.values() if z[i + 1] > 1), default=float('nan'))
    return low(0), low(2), early


def world(folder, seed):
    d = C.defaultdict(float)
    for h, v in table(folder, 'popyear', seed):
        for a, b in SPANS:
            if a <= int(v[0]) < b:
                for who in ('世界',) + (('清',) if v[1] == '清' else ()):
                    d[who, 'x', a] += num(v[h['deathsFamineK']]); d[who, 'n', a] += num(v[h['populationK']])
    for h, v in table(folder, 'nation', seed, 240):
        for a, b in SPANS:
            if a <= int(v[1]) < b:
                d['y', a] += num(v[h['realGdpPerYear']]) / 4 / (b - a); p, n = num(v[h['priceLevel']]), num(v[h['totalPopulationK']])
                if p > 0:
                    d['lp', a] += n * math.log(p); d['ln', a] += n
                    if v[h['nation']] == '清': d['qp', a] += math.log(p); d['qn', a] += 1
    out = {}
    for a, _ in SPANS:
        out['世界の飢えの死（千人あたり・年）', a] = 1000 * d['世界', 'x', a] / d['世界', 'n', a]
        out['世界の実質の産出（年・百万）', a] = d['y', a] / 1e6
        out['世界の物価（人口の重み）', a] = math.exp(d['lp', a] / d['ln', a])
        out['清の飢えの死（千人あたり・年）', a] = 1000 * d['清', 'x', a] / d['清', 'n', a] if d['清', 'n', a] else float('nan')
        out['清の物価', a] = math.exp(d['qp', a] / d['qn', a]) if d['qn', a] else float('nan')
    return out


def read(folder):
    otto = {s: ottoman(folder, s) for s in SEEDS}; m = {s: mint(folder, s) for s in SEEDS}; w = {s: world(folder, s) for s in SEEDS}
    print('##', folder)
    for s in SEEDS:
        o = otto[s]
        print(s, '読めない（オスマンが銀をやめていないか、前の年の貯蓄か次の年の表が無い）' if o is None else f"{o['year']} 年 返し残しが増えた={o['left']} 貯蓄が半分未満={o['half']}（前の年の {o['ratio']:.2f} 倍・8 年で戻る={o['back']}） 破産 {o['broke']:.0f} 千人",
              f'| 実際÷影の最小 銀 {m[s][0]:.4f} 金 {m[s][1]:.4f} 1790〜1809 年の銀 {m[s][2]:.0f}')
    ams = [amsterdam(folder, s) for s in SEEDS]
    print('アムステルダムの商人 1783〜1799 年（読むだけ・10 種の平均） 貯蓄＝食の', f'{S.mean(a[0] for a in ams):.2f} か月分・最小の年 {S.mean(a[1] for a in ams):.2f}・返し残しの月の和 {S.mean(a[2] for a in ams):.2f}・破産の和 {S.mean(a[3] for a in ams):.2f} 千人',
          '｜種ごとの返し残しの月', [round(a[2], 1) for a in ams], '破産', [round(a[3], 1) for a in ams])
    return otto, m, w


def main(arm, base=None, first=1):
    global SEEDS
    SEEDS = range(int(first), int(first) + 10)
    otto, m, w = read(arm); seen = [o for o in otto.values() if o]
    n1, n2 = sum(o['left'] for o in seen), sum(o['half'] for o in seen); stay = sum(o['half'] and not o['back'] for o in seen)
    early = S.mean(x[2] for x in m.values())
    print(f'読める種 {len(seen)}・返し残しが増えた種 {n1}・貯蓄が半分未満の種 {n2}（うち戻らない {stay}）・破産の和 {sum(o["broke"] for o in seen):.0f} 千人・1790〜1809 年の銀の買いの平均 {early:.0f}')
    if base is None:
        for k in next(iter(w.values())): print(k[0], k[1], f'{S.mean(r[k] for r in w.values()):.5g}')
        return
    _, mb, wb = read(base)
    if len(seen) < 8: print('P1・P2：読めない（替わった種が 8 に満たない）')
    else: print('P1', '通る' if n1 <= 1 else '落ちる', '・P2', '通る' if n2 <= 2 else '落ちる')
    low = lambda i: min((x[i] for x in m.values() if x[i] == x[i]), default=float('nan')); move = early / S.mean(x[2] for x in mb.values()) - 1
    print('S3', f'銀の最小 {low(0):.4f} 金の最小 {low(1):.4f} 銀の買いの動き {100 * move:+.2f}%', '通る' if low(0) >= .95 and low(1) >= .95 and abs(move) <= .03 else '止める')
    for k in next(iter(w.values())):
        if k == ('清の飢えの死（千人あたり・年）', 1900): continue   # 散りが平均の 1.6 倍＝読まない（登録）
        b = [r[k] for r in wb.values()]; mean = S.mean(b); wide = 3 * S.stdev(b) * math.sqrt(.2); d = S.mean(r[k] for r in w.values()) - mean
        print(k[0], k[1], f'基準 {mean:.5g}（±{100 * wide / mean:.1f}%） 差 {100 * d / mean:+.1f}%', '★幅の外' if not abs(d) <= wide else '')


main(*sys.argv[1:4])
