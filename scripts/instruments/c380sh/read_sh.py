# (2397) c380sh 船の 2 本（同じ国の一番安い造船の州から買う・荷を積まない補給の船を消す）の、合流の M と S11 の読み手。エンジンの関数は呼ばない（表の数だけ）。
#   python -I -X utf8 read_sh.py <線 M の生> <線 S11 の生> <基線 M の生> <基線 S11 の生>　（種 1〜10 と 11〜20・圧縮済みでも読める）
#   python -I -X utf8 read_sh.py self　（作り物の表での自己試験）
# 止める線（事前登録 measurements/m2397_20261229_prereg_sh.txt・元は fx_supplyship の事前登録 6 の L3・L4。数は動かさない）
#   L3 年の札 1850 の四半期の、世界の海の容量（region_s の seaCapEnd の和）の平均。線÷基線の種ごとの比の平均が 0.85 未満なら当たり
#   L4 四半期 268（1850 年）の、清の植民地格の州の数の種の平均が 5 を超えたら当たり（scripts/instruments/m2396/colony_count.py と同じ数え方）
#   どちらも種 1〜10 と種 1〜20 の両方で読み、片方でも当たれば当たり。
# ほかは全て記録（採否に使わない）。同じ番号の種の比は元の事前登録の読み方。並べて、組の平均どうしの比も出す（種の対に頼らない読み）。
# 終了の番号：0＝当たらない・1＝当たった・2＝決められない（表の欠け・違う木・途中で落ちた）
import csv, math, os, statistics as st, sys, tempfile, traceback
from concurrent.futures import ProcessPoolExecutor
WH, QN, UK = '世界', '清', 'イギリス'
YEARS = (1790, 1820, 1850, 1880, 1913, 1949); NATS = (UK, 'スペイン', 'フランス', 'ネーデルラント', '日本', QN)
BUY = ('shipWantCapPerYear', 'shipBoughtOwnCapPerYear', 'shipBoughtOtherCapPerYear', 'shipShortMoneyCapPerYear', 'shipShortStockCapPerYear', 'shipBoughtSailCapPerYear', 'shipBoughtSteamCapPerYear')
def rows(d, t, s, need):
    with open(f'{d}/{t}_s{s}.tsv', encoding='utf-8-sig', newline='') as f:
        r = csv.reader(f, delimiter='\t', quoting=csv.QUOTE_NONE); h = next(r); k = [h.index(c) if c in h else -1 for c in need]
        for v in r: yield [v[i] if i >= 0 else 'nan' for i in k]
def num(x, w):
    v = float(x)
    if not math.isfinite(v): raise ValueError(f'数でない値 {w}')
    return v
def one(a):
    d, s = a; o = {}; q50 = {}; fr = {}
    def add(k, v): o[k] = o.get(k, 0.0) + v
    for q, y, n, t, c, h in rows(d, 'region', s, ('quarter', 'year', 'nation', 'tier', 'seaCapEnd', 'regionShareEnd')):
        q = int(q)
        if q < 0: continue
        if y == '1850':
            c, h = num(c, 'seaCapEnd'), num(h, 'regionShareEnd'); q50[q] = q50.get(q, 0.0) + c
            if h > 0: e = fr.setdefault((q, n), [math.inf, 0.0]); e[0] = min(e[0], c / h); e[1] += h
        if q == 268:
            add('rows268', 1)
            if n == QN and t == 'Colonial': add('col', 1)
    if not q50 or not o.get('rows268'): raise ValueError(f'{d} 種 {s}：1850 年の行が無い')
    o['sea'] = math.fsum(q50.values()) / len(q50); o['ship'] = math.fsum(a * b for a, b in fr.values()) / len(q50); o.setdefault('col', 0.0)
    for y, n, cap, tgt, *b in rows(d, 'trnation', s, ('year', 'nation', 'shipCapacityEnd', 'shipTargetIndex', *BUY)):
        if cap == 'nan': continue   # 年の終わりに国が無い行
        for g in (WH, n):
            add(('cap', int(y), g), num(cap, 'shipCapacityEnd')); add(('tgt', int(y), g), num(tgt, 'shipTargetIndex'))
        for c, v in zip(BUY, b): o[c, int(y) // 10 * 10] = o.get((c, int(y) // 10 * 10), 0.0) + float(v)
    ny = {}
    for q, y, n, g in rows(d, 'nation', s, ('quarter', 'year', 'nation', 'realGdpPerYear')):
        if int(q) < 0 or int(y) not in YEARS: continue
        ny.setdefault(int(y), set()).add(q)
        for x in (WH, n): add(('gdp', int(y), x), num(g, 'realGdpPerYear'))
    for k in [k for k in o if k[0] == 'gdp']: o[k] /= len(ny[k[1]])
    for y, g, m, dq, p in rows(d, 'nationgood', s, ('year', 'good', 'producedQty', 'demandQty', 'priceMeanGold')):
        if g != '帆船': continue
        dq = num(dq, 'demandQty'); add(('made', int(y)), num(m, 'producedQty'))
        if dq > 0 and p != 'nan': add(('dq', int(y)), dq); add(('dp', int(y)), dq * num(p, 'priceMeanGold'))
    e = [(int(q), n) for k, q, n, r in rows(d, 'disc', s, ('kind', 'quarter', 'nation', 'row')) if k == 'E' and r == '汽船']
    o['steam'] = min(e) if e else None
    return s, o
def load(dm, ds):
    with ProcessPoolExecutor(int(os.environ.get('READ_POOL', '6'))) as ex: return dict(ex.map(one, [(dm, s) for s in range(1, 11)] + [(ds, s) for s in range(11, 21)]))
def lines(A, B):
    hit = []
    for lab, S in (('種 1〜10', range(1, 11)), ('種 1〜20', range(1, 21))):
        v = [A[s]['sea'] / B[s]['sea'] for s in S]; m = st.mean(v); g = st.mean(A[s]['sea'] for s in S) / st.mean(B[s]['sea'] for s in S)
        if m < .85: hit.append(f'L3 {lab} {m:.3f}')
        print(f'[止め] L3 {lab}：1850 年の世界の海の容量 線÷基線 {m:.3f}（種の幅 {min(v):.2f}〜{max(v):.2f}・組の平均の比 {g:.3f}）　0.85 未満で当たり　{"★当たり" if m < .85 else "○"}')
        print(f'　　記録：船の分だけの比 {st.mean(A[s]["ship"] / B[s]["ship"] for s in S):.3f}・海の容量に占める船の分 {st.mean(B[s]["ship"] / B[s]["sea"] for s in S):.2f}→{st.mean(A[s]["ship"] / A[s]["sea"] for s in S):.2f}')
        c, d = ([W[s]['col'] for s in S] for W in (A, B)); m = st.mean(c)
        if m > 5: hit.append(f'L4 {lab} {m:.2f}')
        print(f'[止め] L4 {lab}：1850 年の清の植民地の州の平均 {m:.2f}（基線 {st.mean(d):.2f}・種ごと {" ".join(f"{x:.0f}" for x in c)}）　5 を超えたら当たり　{"★当たり" if m > 5 else "○"}')
    return hit
def rat(A, B, k):
    v = [(A[s].get(k, 0.0), B[s].get(k, 0.0)) for s in A]
    if any(not (a > 0 and b > 0) for a, b in v): a, b = (st.mean(x) for x in zip(*v)); return f'{a / b:.3f}（組の平均の比・0 の種あり）' if b > 0 else '出せない'
    x = [math.log(a / b) for a, b in v]; m = st.mean(x); h = 2.093 * st.stdev(x) / math.sqrt(len(x)); return f'{math.exp(m):.3f}［{math.exp(m - h):.3f}〜{math.exp(m + h):.3f}］'
def records(A, B):
    print('== 記録（線÷基線・同じ種の比の幾何平均［95% の幅］・採否に使わない）')
    print('  元の予言（1850 年・相手は船の買いだけの腕）：世界の船腹 .25〜.40・イギリスの船腹 .05〜.12・使える容量 .95〜1.15')
    for lab, k in (('船腹', 'cap'), ('船の目標', 'tgt'), ('産出', 'gdp')):
        for n in (WH, *NATS): print(f'  {n}の{lab}：' + '・'.join(f'{y} {rat(A, B, (k, y, n))}' for y in ((1790, 1820, 1850, 1880, 1913, 1949) if n == WH else (1850, 1913))))
    print('  帆船の作った量：' + '・'.join(f'{y} {rat(A, B, ("made", y))}' for y in YEARS))
    p = lambda W, s, y: W[s].get(('dp', y), 0.0) / W[s][('dq', y)] if W[s].get(('dq', y), 0.0) > 0 else math.nan
    print('  帆船の値段（欲しい量の重み・種の中央の比）：' + '・'.join(f'{y} {st.median(p(A, s, y) for s in A) / st.median(p(B, s, y) for s in B):.3f}' for y in YEARS[:-1]))
    for lab, W in (('基線', B), ('線', A)):
        h = [W[s]['steam'] for s in W if W[s]['steam']]; c = {}
        for _, n in h: c[n] = c.get(n, 0) + 1
        print(f'  汽船が出た種（{lab}）：{len(h)}/20・1850 年まで {sum(q < 268 for q, _ in h)}' + (f'・初めの年の中央 {1783 + st.median(q for q, _ in h) / 4:.0f}・' + '・'.join(f'{n} {x}' for n, x in sorted(c.items(), key=lambda z: -z[1])[:4]) if h else ''))
        print(f'  船腹÷目標（{lab}・世界・種の平均）：' + '・'.join(f'{y} {st.mean(W[s][("cap", y, WH)] / max(1e-9, W[s][("tgt", y, WH)]) for s in W):.2f}' for y in YEARS))
    print('  商船の欲しい量の行き先（線・世界・20 種の和）')
    for y in range(1790, 1950, 20):
        t = {c: math.fsum(A[s].get((c, y), 0.0) for s in A) for c in BUY}; w = max(1e-9, t[BUY[0]]); print(f'    {y}〜{y + 9}：' + '・'.join(f'{n} {t[c] / w:.2f}' for n, c in zip(('自分の州', '他の州', '金が足りない', '国に在庫が無い', '帆船', '汽船'), BUY[1:])))
# --- 追加の記録（追記 2・腕の前の反証の中 2。元の補給の船の事前登録 7 に挙げた物。読めなくても止める線の答えは変えない）
TECH = ('汽船', '装甲艦', '弩級戦艦'); FN = (WH, UK, 'スペイン', 'ネーデルラント', QN, '日本'); FY = (1820, 1850, 1913); GY = (1790, 1820, 1850, 1880, 1913, 1940); RY = (1790, 1820, 1850, 1880, 1910); DEC = tuple(range(1790, 1950, 10)); ON = (WH, 'ロシア', 'フランス', UK)
def more(a):
    d, s = a; o = {}
    def add(k, v): o[k] = o.get(k, 0.0) + v
    for q, n, r in ((int(q), n, r) for k, q, n, r in rows(d, 'disc', s, ('kind', 'quarter', 'nation', 'row')) if k == 'E' and r in TECH): o[r] = min(o.get(r, (9999, '')), (q, n))
    for c, q in rows(d, 'canal', s, ('canalId', 'openedQuarter')):
        if c == 'suez' and int(q) >= 0: o['suez'] = int(q)
    sh = {}
    for q, y, n, p, x in rows(d, 'nation', s, ('quarter', 'year', 'nation', 'populationK', 'shipSteamShare')):
        if int(q) < 0: continue
        if int(y) in YEARS: add(('pop', int(y)), num(p, 'populationK') / (3 if y == '1783' else 4))
        if '汽船' in o and n == o['汽船'][1]: sh.setdefault(int(y), []).append(num(x, 'shipSteamShare'))
    if '汽船' in o: y0 = 1783 + o['汽船'][0] // 4; z = [st.mean(sh[y]) for y in range(y0 + 11, min(y0 + 20, 1950) + 1) if y in sh]; o['share'] = st.mean(z) if z else None
    for y, n, *v in rows(d, 'warentry', s, ('year', 'nation', 'r_ok', 'r_ship', 'r_surplus')):
        for g in (WH, n):
            for c, x in zip(('通った', '船が不足', '陸の余りが無い'), v): add((c, int(y) > 1850, g), num(x, c))
    for y, n in rows(d, 'invade', s, ('year', 'targetIsNation')): add(('iv', n != '0', int(y) > 1850), 1)
    for c, in rows(d, 'wars', s, ('civilWarFlag',)): add(('war', c == '1'), 1)
    for y, n, c, t, f in rows(d, 'trnation', s, ('year', 'nation', 'shipCapacityEnd', 'shipTargetIndex', 'freightReceivedGoldPerYear')):
        if c == 'nan': continue
        c, t, y = num(c, 'cap'), num(t, 'tgt'), int(y)
        for g in (WH, n): add(('c', y // 10 * 10, g), c); add(('t', y // 10 * 10, g), t); add(('over', y // 10 * 10, g), max(0.0, c - t)); add(('fr', y, g), num(f, 'freight'))
    for q, n, t in rows(d, 'region', s, ('quarter', 'nation', 'tier')):
        if t == 'Colonial' and q in ('148', '268', '520'): add(('col', int(q), n), 1)
    for y, g, m in rows(d, 'nationgood', s, ('year', 'good', 'producedQty')):
        if g in ('漁獲', '干物') and int(y) in GY: add((g, int(y)), num(m, 'producedQty'))
    for y, r, w, k in rows(d, 'trroute', s, ('year', 'routeCode', 'weightUnitsPerYear', 'realSeaKm')):
        if r == '1': add(('w', int(y)), num(w, 'weight')); add(('wk', int(y)), num(w, 'weight') * num(k, 'realSeaKm'))
    return s, o
def extra(am, as_, bm, bs):
    X = []
    for dm, ds in ((bm, bs), (am, as_)):
        with ProcessPoolExecutor(int(os.environ.get('READ_POOL', '6'))) as ex: X.append(dict(ex.map(more, [(dm, s) for s in range(1, 11)] + [(ds, s) for s in range(11, 21)])))
    B, A = X; S = range(1, 21); m = lambda W, *k: st.mean(W[s].get(k, 0.0) for s in S); ar = lambda *k, p='.1f': f'{m(B, *k):{p}}→{m(A, *k):{p}}'
    print('== 追加の記録（種 1〜20 の平均・基線→線・採否に使わない）')
    for t in TECH:
        for lab, W in (('基線', B), ('線', A)):
            h = [W[s][t] for s in S if t in W[s]]; c = {}
            for _, n in h: c[n] = c.get(n, 0) + 1
            print(f'  {t}が出た種（{lab}）：{len(h)}/20・1850 年まで {sum(q < 268 for q, _ in h)}' + (f'・初めの年の中央 {1783 + st.median(q for q, _ in h) / 4:.0f}・' + '・'.join(f'{n} {x}' for n, x in sorted(c.items(), key=lambda z: -z[1])[:4]) if h else ''))
    for lab, W in (('基線', B), ('線', A)):
        h = [1783 + W[s]['suez'] / 4 for s in S if 'suez' in W[s]]; v = [W[s]['share'] for s in S if W[s].get('share') is not None]
        print(f'  スエズの開いた種（{lab}）：{len(h)}/20' + (f'・年の中央 {st.median(h):.0f}（{min(h):.0f}〜{max(h):.0f}）' if h else '') + f'｜最初に見つけた国の 11〜20 年後の汽船の割合：{len(v)} 種' + (f'・中央 {100 * st.median(v):.1f}%' if v else ''))
    for n in (WH, QN, '日本', UK): print(f'  {n}の標的の試しの行：' + '｜'.join(f'{lab} ' + '・'.join(f'{c} {ar(c, late, n, p=".0f")}' for c in ('通った', '船が不足', '陸の余りが無い')) for lab, late in (('〜1850 年', False), ('1851 年〜', True))))
    print('  侵略の件数：' + '・'.join(f'{a}{b} {ar("iv", k, l)}' for a, k in (('国の無い土地', False), ('国のある標的', True)) for b, l in (('〜1850 年', False), ('1851 年〜', True))) + f'｜戦争 {ar("war", False)}・内戦 {ar("war", True)}')
    for n in ON: print(f'  {n}の船腹÷目標（10 年の和の比・括弧は船腹のうち目標を超えた分の割合）：' + '・'.join(f'{y} ' + '→'.join(f'{st.mean(W[s].get(("c", y, n), 0.0) / max(1e-9, W[s].get(("t", y, n), 0.0)) for s in S):.2f}（{st.mean(W[s].get(("over", y, n), 0.0) / max(1e-9, W[s].get(("c", y, n), 0.0)) for s in S):.2f}）' for W in (B, A)) for y in DEC[3::2]))
    print('  運賃の受け取りの割り %：' + '｜'.join(f'{n} ' + '・'.join(f'{y} ' + '→'.join(f'{100 * m(W, "fr", y, n) / max(1e-9, m(W, "fr", y, WH)):.1f}' for W in (B, A)) for y in FY) for n in FN[1:]))
    print('  運賃の受け取り（世界・線÷基線）：' + '・'.join(f'{y} {rat(A, B, ("fr", y, WH))}' for y in FY))
    print('  植民地格の州の数：' + '｜'.join(f'{n} ' + '・'.join(f'{1783 + q // 4} {ar("col", q, n)}' for q in (148, 268, 520)) for n in (UK, 'スペイン', 'ネーデルラント', QN, '日本')))
    for lab, k, Y in (('世界の人口', 'pop', YEARS), ('漁獲の作った量', '漁獲', GY), ('干物の作った量', '干物', GY)): print(f'  {lab}：' + '・'.join(f'{y} {rat(A, B, (k, y))}' for y in Y))
    print('  海の荷（名指しの組だけ）の重さ：' + '・'.join(f'{y} {rat(A, B, ("w", y))}' for y in RY) + '｜平均の km ' + '・'.join(f'{y} ' + '→'.join(f'{m(W, "wk", y) / max(1e-9, m(W, "w", y)):,.0f}' for W in (B, A)) for y in RY))
def self():
    def w(d, t, s, h, R): open(f'{d}/{t}_s{s}.tsv', 'w', encoding='utf-8', newline='\n').write('\n'.join('\t'.join(map(str, r)) for r in [h, *R]) + '\n')
    with tempfile.TemporaryDirectory() as T:
        def make(name, sea, col):
            d = f'{T}/{name}'; os.makedirs(d)
            for s in range(1, 21):
                w(d, 'region', s, ('quarter', 'year', 'nation', 'tier', 'seaCapEnd', 'regionShareEnd'), [(-1, 1850, QN, 'Colonial', 999, 1), (267, 1850, UK, 'Core', sea, 1), (268, 1850, UK, 'Core', sea, 1), *((268, 1850, QN, 'Colonial', 0, 0) for _ in range(col))])
                w(d, 'trnation', s, ('year', 'nation', 'shipCapacityEnd', 'shipTargetIndex', *BUY), [(y, n, 10, 10, *(1,) * 7) for y in YEARS for n in NATS])
                w(d, 'nation', s, ('quarter', 'year', 'nation', 'realGdpPerYear'), [((y - 1783) * 4, y, n, 5) for y in YEARS for n in NATS])
                w(d, 'nationgood', s, ('year', 'good', 'producedQty', 'demandQty', 'priceMeanGold'), [(y, '帆船', 1, 1, 1) for y in YEARS])
                w(d, 'disc', s, ('kind', 'quarter', 'nation', 'row'), [('E', 200, UK, '汽船')])   # 追加の記録の表は置かない＝読めなくても終了の番号が変わらない事を見る
            return d
        b = make('b', 100, 2); ok = True
        for n, sea, col, want in (('同じ', 100, 2, 0), ('L3 の下', 84.9, 2, 1), ('L3 の上', 85.1, 2, 0), ('L4 の上', 100, 6, 1), ('L4 の端', 100, 5, 0)):
            a = make(n, sea, col); got = main(a, a, b, b); print(f'## 自己試験 {n}：終了 {got}（期待 {want}）'); ok &= got == want
        open(f'{b}/region_s3.tsv', 'w').write('quarter\tyear\n'); ok &= (g := main(b, b, b, b)) == 2; print(f'## 自己試験 壊れた表：終了 {g}（期待 2）')
        print('## 自己試験の結び：' + ('全て期待どおり' if ok else '★外れ')); return 0 if ok else 2
def main(am, as_, bm, bs):
    try: A, B = load(am, as_), load(bm, bs); hit = lines(A, B); records(A, B)
    except Exception: traceback.print_exc(limit=2); print('## 結び（終了 2）：決められない'); return 2
    try: extra(am, as_, bm, bs)
    except Exception: traceback.print_exc(limit=2); print('★追加の記録は出せない（止める線の答えは上の表だけで決まる）')
    print(f'## 結び（終了 {1 if hit else 0}）：' + ('★止める線に当たった：' + '・'.join(hit) if hit else '止める線 L3・L4 に当たらない')); return 1 if hit else 0
if __name__ == '__main__': sys.exit(self() if sys.argv[1:] == ['self'] else main(*sys.argv[1:5]))
