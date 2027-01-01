"""fx/loankeep の読み手：貸しの取り立てが翌月の食の代金と次の税を残す線。事前登録 measurements/fx_loankeep_20270101_prereg.txt [6]。
 fold  <計器の生のフォルダ> <種> <出力の表>     種 1 つを国×四半期の表に畳む（1 種 1〜2 分・計器つきの種 1〜10）
 judge <直前の基線の表の並び> <線の表の並び>    同じ種どうしで比べ、止める線 1〜3 と読む数を出す（表はコンマ区切り）。
        (2440) 種の組ごとに（四半期・国）の行がそろうかを見る。そろわなければ、違う国と四半期の数を先に出してから今と同じ数を出す。
        (2443) 国が片方に居ない・始まりや終わりの四半期が違うだけ（世界が分かれた組）は終了 0。終了 2 は、表の終わりの四半期の違い（全部の国がそろって早く終わる）と、国の途中の穴だけ
        （m2437 と m2441 の種 1〜10 の表は穴 0。一度消えて後で戻る国が在れば穴に数える）
        (2446) 途中で切れた表（最後の行の欄の数が足りない・改行で終わらない）・表の始まりの欠け（2 つの表の最初の四半期が違う）・同じ国×四半期の重複の行も終了 2。欄の足りない最後の行は数えない。
        (2450) 行が 0 の表も終了 2（両方 0 行の種の組も）。行の境でちょうど切れた表は見分けない：最後の四半期の後ろの国が併合で消えた正しい表とバイトまで同じになる。
 --selftest   judge の手の小さな表で自分を確かめる
 rate  <直前の基線の popyear の並び> <線の popyear の並び>   飢えの死の率（1884 年以降）の比（止める線 4・種 1〜20）
 ratio <直前の基線の表の並び> <線の表の並び>    取り立てが細る四半期と縛った四半期の〈貸し÷返せる額〉の中央と 9 割点（読むだけ・登録 [9] f）
 open  <直前の基線の生> <線の生>                開幕の四半期の資本家の貯蓄を種ごとに比べる（読むだけ・登録 [9] c の頼み・種 1〜10・為替を掛けて金でそろえる）
数え方：F＝首都の州の資本家が翌月に払う食の代金（mbill の priceGold の年の平均÷為替×人数）・底＝食を買う直前の貯蓄の四半期の最小（homeCapSavMinAtBudget）・T＝所得税の率×稼ぎ。
取り立てが 0 の四半期も外さない（直した後は、手持ちが残す額に届かない四半期の取り立てが 0 になる＝外すと、飢えたままの四半期が表から消える）。"""
import os, sys, math, collections, statistics as st
def F(x):
    try: return float(x)
    except ValueError: return math.nan
def rows(d, t, s, cols, opt=()):
    with open(f'{d}/{t}_s{s}.tsv', encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\n').split('\t'); ix = [h.index(c) for c in cols] + [h.index(c) if c in h else -1 for c in opt]; m = max(ix) + 1
        for l in f:
            a = l.rstrip('\n').split('\t', m); yield [a[i] if i >= 0 else 'na' for i in ix]
HEAD = 'q year nation K E loan foodPc homeMin repaid fam taxRate backstop held'.split()
def fold(d, s, out):
    cap = {(q, n): r for q, n, r in rows(d, 'capcol', s, ['quarter', 'nation', 'capitalRegion'])}
    earn = {(q, n): F(c) / 60 for q, n, c in rows(d, 'nation', s, ['quarter', 'nation', 'creditRepayableCapMeanStock'])}   # 返せる額＝先月の稼ぎ×60 か月
    k = {(q, n): F(x) for q, n, r, x in rows(d, 'merch', s, ['quarter', 'nation', 'region', 'capitalistK']) if cap.get((q, n)) == r}
    food = {(y, n, r): F(p) / max(1, F(m)) for y, n, r, m, p in rows(d, 'mbill', s, ['year', 'nation', 'region', 'months', 'priceGold'])}
    loan = {(y, n): F(l) / max(1, F(q)) for y, n, q, l in rows(d, 'mbilln', s, ['year', 'nation', 'quarters', 'bankLoansQ'])}
    fam = {(q, n): F(x) for q, n, c, x in rows(d, 'clsflow', s, ['quarter', 'nation', 'className', 'deathsFamineK']) if c == '資本家'}
    famr = {(q, n): F(x) for q, n, r, x in rows(d, 'popclose', s, ['quarter', 'nation', 'region', 'deathsFamineK']) if cap.get((q, n)) == r}
    tax = {(q, n): F(t) for q, n, r, t in rows(d, 'cearn', s, ['quarter', 'nation', 'region', 'taxRate']) if cap.get((q, n)) == r}
    a = {}
    for q, y, n, fx, rp, b1, b2, hm, hd in rows(d, 'invfin', s, ['quarter', 'year', 'nation', 'fxRate', 'creditRepaidSincePrevCall', 'capBackstopSincePrevCall', 'nonCapBackstopSincePrevCall', 'homeCapSavMinAtBudget'], ['creditRecallHeldSpansSincePrevCall']):
        v = a.setdefault((q, n), [y, F(fx), 0.0, 0.0, math.inf, math.nan]); v[2] += F(rp); v[3] += F(b1) + F(b2); h = F(hm)
        if h == h: v[4] = min(v[4], h)
        h = F(hd)
        if h == h: v[5] = h + (v[5] if v[5] == v[5] else 0)
    tmp = f'{out}.tmp{os.getpid()}'   # (2453) 一時の名へ書いてから置き換える＝書きかけの表が出力の名で残らない
    with open(tmp, 'w', encoding='utf-8', newline='\n') as o:
        print('\t'.join(HEAD), file=o)
        for (q, n), (y, fx, rp, bs, hm, hd) in a.items():
            r = cap.get((q, n))
            if r is None or (q, n) not in k or (q, n) not in earn: continue
            v = (k[(q, n)], earn[(q, n)], loan.get((y, n), math.nan), food.get((y, n, r), math.nan) / fx, hm, rp, min(fam.get((q, n), 0), famr.get((q, n), 0)), tax.get((q, n), math.nan), bs, hd)
            print('\t'.join([q, y, n] + ['%.9g' % x for x in v]), file=o)
    os.replace(tmp, out)
def table(p):
    """(2446) 畳んだ表の行の並びと、途中で切れた訳（無ければ空）。欄の足りない最後の行は並びに入れない。"""
    with open(p, encoding='utf-8') as f:
        assert f.readline().rstrip('\n').split('\t') == HEAD, p
        text = f.read()
    a = [l.split('\t') for l in text.split('\n')]
    ended = a[-1] == ['']   # 改行で終わる表は最後が空の 1 欄
    if ended: a.pop()
    cut = [] if ended or not a else ['改行で終わらない']
    if a and len(a[-1]) < len(HEAD): a.pop(); cut.append('最後の行の欄の数が足りない')
    return a, '・'.join(cut)
def unequal(pa, pb):
    """(2440)(2443)(2446)(2450) 表の組の（四半期・国）の行の違いを書く行の並びと、読めないか（表が途中で切れた・行が 0・始まりか終わりの四半期が違う・重複の行・国の途中の穴）。"""
    k = []; bad = []
    for side, p in (('基線', pa), ('線', pb)):
        a, cut = table(p)
        k.append(collections.Counter((int(v[0]), v[2]) for v in a))
        if cut: bad.append(f'読めない：途中で切れた表（{side}の表 {p}）：{cut}')
    x, y = k[0] - k[1], k[1] - k[0]
    out = []
    if x or y:
        nat = sorted({n for _, n in x} | {n for _, n in y})
        per = [(n, sum(v for (_, m), v in x.items() if m == n), sum(v for (_, m), v in y.items() if m == n)) for n in nat]
        out = [f'国×四半期がそろわない（{pa} と {pb}）：違う国 {len(nat)}・四半期の数 {sum(x.values()) + sum(y.values())}（基線だけ {sum(x.values())}・線だけ {sum(y.values())}）'] + [f'  {n}：基線だけ {a}・線だけ {b}' for n, a, b in per]
    start = [min((q for q, _ in t), default=None) for t in k]
    if start[0] != start[1]: bad.append(f'読めない：表の始まりの四半期が違う（基線 {start[0]}・線 {start[1]}）（{pa} と {pb}）')
    end = [max((q for q, _ in t), default=None) for t in k]
    if end[0] != end[1]: bad.append(f'読めない：表の終わりの四半期が違う（基線 {end[0]}・線 {end[1]}）（{pa} と {pb}）')
    for side, p, t in (('基線', pa, k[0]), ('線', pb, k[1])):
        if not t: bad.append(f'読めない：行が 0 の表（{side}の表 {p}）')
        qs = collections.defaultdict(set)
        for q, n in t: qs[n].add(q)
        bad += [f'読めない：同じ国×四半期の重複の行（{side}の表 {p}）：{n} 四半期 {q} が {v} 行' for (q, n), v in sorted(t.items()) if v > 1]
        holes = [(n, max(v) - min(v) + 1 - len(v)) for n, v in sorted(qs.items())]
        bad += [f'読めない：国の途中の穴（{side}の表 {p}）：{n} {h} 四半期' for n, h in holes if h]
    return out + bad, bool(bad)
def selftest():
    import os, subprocess, tempfile
    rows = [[str(q), '1800', n, '10', '1', '200', '1', '5', '1', '0.1', '0.1', '0', '1' if (q, n) == (1, 'A') else '0'] for q in (1, 2, 3) for n in 'AB']
    def drop(*keys): return [r for r in rows if (int(r[0]), r[2]) not in keys]
    bad = 0
    with tempfile.TemporaryDirectory() as d:
        def text(t, tail='\n'): return '\n'.join('\t'.join(r) for r in [HEAD] + t) + tail
        for name, a, b, want, msgs in (
                ('そろう', rows, rows, 0, ()),
                ('国が 1 つ居ない', rows, drop((1, 'B'), (2, 'B'), (3, 'B')), 0, ('違う国 1・四半期の数 3（基線だけ 3・線だけ 0）', 'B：基線だけ 3・線だけ 0')),
                ('終わりが早い国', rows, drop((3, 'B')), 0, ('違う国 1・四半期の数 1（基線だけ 1・線だけ 0）',)),
                ('始まりが遅い国', drop((1, 'A')), rows, 0, ('違う国 1・四半期の数 1（基線だけ 0・線だけ 1）',)),
                ('線の表の途中の穴', rows, drop((2, 'B')), 2, ('違う国 1・四半期の数 1（基線だけ 1・線だけ 0）', '国の途中の穴（線の表', 'B 1 四半期')),
                ('基線の表の途中の穴', drop((2, 'A')), rows, 2, ('違う国 1・四半期の数 1（基線だけ 0・線だけ 1）', '国の途中の穴（基線の表', 'A 1 四半期')),
                ('表の終わりの欠け', rows, drop((3, 'A'), (3, 'B')), 2, ('違う国 2・四半期の数 2（基線だけ 2・線だけ 0）', '表の終わりの四半期が違う（基線 3・線 2）')),
                ('切れた表（欄の足りない行）', rows, text(rows[:-1]) + '\t'.join(rows[-1][:2]), 2, ('違う国 1・四半期の数 1（基線だけ 1・線だけ 0）', '途中で切れた表（線の表', '改行で終わらない・最後の行の欄の数が足りない', '国×四半期\t6\t5')),
                ('切れた表（改行が無い）', text(rows, ''), rows, 2, ('途中で切れた表（基線の表', '改行で終わらない', '国×四半期\t6\t6')),
                ('表の始まりの欠け', rows, drop((1, 'A'), (1, 'B')), 2, ('違う国 2・四半期の数 2（基線だけ 2・線だけ 0）', '表の始まりの四半期が違う（基線 1・線 2）')),
                ('重複の行', rows, rows + rows[-1:], 2, ('違う国 1・四半期の数 1（基線だけ 0・線だけ 1）', '同じ国×四半期の重複の行（線の表', 'B 四半期 3 が 2 行')),
                ('行が 0 の表が両方', [], [], 2, ('行が 0 の表（基線の表', '行が 0 の表（線の表')),
                ('線の表が見出しだけ', rows, [], 2, ('違う国 2・四半期の数 6（基線だけ 6・線だけ 0）', '行が 0 の表（線の表')),
                ('2 種のうち 1 種が両方とも行 0', (rows, []), (rows, []), 2, ('行が 0 の表（基線の表', '行が 0 の表（線の表'))):
            ps = []
            for i, t in enumerate((a, b)):   # 組（tuple）は種ごとの表の並び
                paths = []
                for j, u in enumerate(t if isinstance(t, tuple) else (t,)):
                    paths.append(os.path.join(d, f'{i}_{j}.tsv'))
                    with open(paths[j] + '.tmp', 'w', encoding='utf-8', newline='\n') as o: o.write(u if isinstance(u, str) else text(u))
                    os.replace(paths[j] + '.tmp', paths[j])
                ps.append(','.join(paths))
            p = subprocess.run([sys.executable, '-I', '-X', 'utf8', os.path.abspath(__file__), 'judge'] + ps, capture_output=True, text=True, encoding='utf-8')
            ok = p.returncode == want and all(m in p.stdout for m in msgs) and ('そろわない' in p.stdout) == any('違う国' in m for m in msgs) and ('読めない：' in p.stdout) == (want == 2) and '線 1（' in p.stdout
            bad += not ok; print('通る' if ok else '失敗', name, f'終了 {p.returncode}（待ち {want}）')
            if not ok: print(p.stdout, p.stderr)
    sys.exit(1 if bad else 0)
def count(paths):
    c = collections.Counter(); seen = False; runs = [0]   # runs＝縛った四半期の続きの長さ（国ごと）
    for p in paths:
        run = {}
        for a in table(p)[0]:
            K, E, L, f1, hm, rp, fam, tr, bs, hd = map(F, a[3:]); c['国×四半期'] += 1; c['首都の資本家の飢えの死'] += fam
            if hd == hd:
                seen = True; c['縛った歩'] += hd; c['縛った歩の在る国×四半期'] += hd > 0; c['縛った四半期のうち貸し÷返せる額が 1.5 超'] += hd > 0 and L > 1.5 * 60 * max(E, 0)
                q0, n0 = run.get(a[2], (-9, 0))
                if hd > 0: run[a[2]] = (int(a[0]), n0 + 1 if q0 == int(a[0]) - 1 else 1); runs.append(run[a[2]][1]); c['縛った四半期が 40 続いた件数'] += runs[-1] == 40
            if L > 0 and L > 1.5 * 60 * max(E, 0): c['貸し÷返せる額が 1.5 超'] += 1; c['うち稼ぎが正'] += E > 0
            if not (K > 1e-3 and f1 == f1 and hm < math.inf): c['数えられない（食の代金か人数か底が無い）'] += 1; c['そこの死'] += fam; continue
            food = f1 * K; need = food / .95; T = tr * E if tr == tr else 0.0; short = E < need + T; tag = '取り立て在り' if rp > 0 else '取り立て 0'
            if rp > 0 and hm < need: c['取り立てが在り底が F÷0.95 未満（今の世界で細る数え方）'] += 1
            if hm < .8 * food:
                c['底 0.8F 未満'] += 1; c['底 0.8F 未満・' + tag] += 1; c['底 0.8F 未満の死'] += fam; c['底 0.8F 未満の死・' + tag] += fam
                if short: c['底 0.8F 未満・稼ぎが足りない'] += 1
    c['縛った四半期の続きの最大'] = max(runs)
    return c, seen
def ratio(paths):
    o = {'細る（取り立てが在り底が F÷0.95 未満）': [], '縛った': []}   # 稼ぎが 0 以下なら無限大＝一番外れた側に数える
    for p in paths:
        with open(p, encoding='utf-8') as f:
            assert f.readline().rstrip('\n').split('\t') == HEAD, p
            for l in f:
                K, E, L, f1, hm, rp, fam, tr, bs, hd = map(F, l.rstrip('\n').split('\t')[3:]); v = L / (60 * E) if E > 0 else math.inf
                if K > 1e-3 and f1 == f1 and hm < math.inf and rp > 0 and hm < f1 * K / .95: o['細る（取り立てが在り底が F÷0.95 未満）'].append(v)
                if hd > 0: o['縛った'].append(v)
    return o
def verdict(x, lim, over): return ('通る' if x <= lim else over) if math.isfinite(x) else '読めない（非数か無限大）＝通さず原因を見る'
OVER3 = '超えた（世界の数＝記録の先頭に書いて採る・登録 [9] f）'
if __name__ == '__main__':
    m, a = sys.argv[1], sys.argv[2:]
    if m == '--selftest': selftest()
    elif m == 'fold': fold(a[0], int(a[1]), a[2])
    elif m == 'judge':
        A, B = a[0].split(','), a[1].split(','); assert len(A) == len(B)
        gap = [unequal(pa, pb) for pa, pb in zip(A, B)]
        for lines, _ in gap:
            for l in lines: print(l)
        (x, _), (y, seen) = count(A), count(B)
        for k in sorted(set(x) | set(y)): print(f'{k}\t{x[k]:.6g}\t{y[k]:.6g}')
        r2 = 2 * x['底 0.8F 未満・稼ぎが足りない']; k3 = '貸し÷返せる額が 1.5 超'
        print('線 1（縛った歩の在る国×四半期が 0 なら止める）：', (f"{y['縛った歩の在る国×四半期']:.0f}", '止める' if y['縛った歩の在る国×四半期'] == 0 else '通る') if seen else '列が無い＝通さない')
        print('線 2（底 0.8F 未満が、直前の基線の〈底 0.8F 未満で稼ぎが足りない〉の 2 倍を超えたら止める）：', f"{y['底 0.8F 未満']}／{r2}", '止める' if y['底 0.8F 未満'] > r2 else '通る')
        g3 = (y[k3] / y['国×四半期']) / (x[k3] / x['国×四半期']) if x['国×四半期'] and y['国×四半期'] else math.nan   # 行が無い側は上で〈読めない〉
        print('線 3（貸し÷返せる額が 1.5 超の割合の、直前の基線との比の線 1.10）：', f'{g3:.4f}', verdict(g3, 1.10, OVER3))
        if any(b for _, b in gap): sys.exit(2)
    elif m == 'ratio':
        for side, ps in (('直前の基線', a[0]), ('線', a[1])):
            for k, v in ratio(ps.split(',')).items():
                v.sort(); print(side, k, len(v), *(('中央 %.4f' % st.median(v), '9 割点 %.4f' % v[int(.9 * len(v))], '1.5 超 %d' % sum(x > 1.5 for x in v)) if v else ('無し',)), sep='\t')
    elif m == 'open':
        def first(d, s):
            q0, o = None, {}
            for q, c, n, fx, e, h in rows(d, 'invfin', s, ['quarter', 'call', 'nation', 'fxRate', 'capSavEndStock', 'homeCapSavMinAtBudget']):
                if q0 is None: q0 = q
                if q != q0: break
                v = o.setdefault(n, [-1, math.nan, math.inf]); x = F(fx)
                if int(c) > v[0]: v[0], v[1] = int(c), F(e) * x   # 四半期の最後の呼びの貯蓄
                if F(h) == F(h): v[2] = min(v[2], F(h) * x)       # 食を買う直前の底
            return o
        print('種\t国\t末の貯蓄 基線\t線\t比\t首都の底 基線\t線\t比\t末の貯蓄の比の一番外れた国')
        for s in range(1, 11):
            x, y = first(a[0], s), first(a[1], s); assert set(x) == set(y), s
            t = [sum(v[j] for v in z.values() if math.isfinite(v[j])) for j in (1, 2) for z in (x, y)]
            far = max((abs(y[n][1] / x[n][1] - 1), n, y[n][1] / x[n][1]) for n in x if x[n][1] > 0)
            print(f'{s}\t{len(x)}\t{t[0]:.9g}\t{t[1]:.9g}\t{t[1] / t[0]:.6f}\t{t[2]:.9g}\t{t[3]:.9g}\t{t[3] / t[2]:.6f}\t{far[1]} {far[2]:.6f}')
    elif m == 'rate':
        def rate(p):
            d = n = 0.0
            with open(p, encoding='utf-8-sig') as f:
                h = f.readline().rstrip('\n').split('\t'); i, j, k = (h.index(c) for c in ('year', 'populationK', 'deathsFamineK'))
                for l in f:
                    v = l.rstrip('\n').split('\t')
                    if int(v[i]) >= 1884: n += F(v[j]); d += F(v[k])
            return d / n
        A, B = a[0].split(','), a[1].split(','); assert len(A) == len(B); r = [math.log(rate(y) / rate(x)) for x, y in zip(A, B)]
        g = math.exp(st.mean(r)); print('線 4（飢えの死の率の対数の平均の比の線 1.49）：', f'{g:.4f}', verdict(g, 1.49, OVER3), '種ごと', [round(math.exp(v), 3) for v in r])
