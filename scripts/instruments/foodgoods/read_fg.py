# 食の線（翌月の食の代金を残す）と日用の線（日用の財を払う額の比で同時に買う）の組の読み手。決めは全て〈AI の推奨・確認待ち〉。
#   使い方（波の合流）：goodsbuy/fold_gb.py で base（1 つ前の基線）と goods（腕）を同じ置き場へ畳み、python -I -X utf8 read_fg.py <置き場>
#   使い方（Linux の先の確かめ・5 種ずつ 4 つ）：read_fg.py <pv-out を開いた置き場> --base=<手元の基線を畳んだ置き場> --sha=<{"goods": 腕の sha, "chk": 基線の sha} の json>
#     chk_c_*＝同じ基線の木を Linux で種 11〜15 だけ走らせた表。手元の基線の同じ種と 1 字でも違えば〈決められない〉。
#   終了の番号：0＝止める線は鳴らない・1＝採らない・2＝決められない・3＝止めて読む（2 つ以上なら 1＞2＞3）。表が崩れている時は線を読まずに 2。
# 【線】新しく作らない。式と数は 2 つの線の読み手から取る：c369nf/read_nf.py の LINES 9 本（食の線・席の文書 §4）と goodsbuy/read_gb.py の LINES 11 本＋LINE2 の 2 本（日用の線・§5）。同じ物を見る線は厳しい方の数を採る＝緩めた線は 0 本。
#   組ごと（種 1〜10・11〜20）に、同じ種の比の幾何平均。どちらかの組で超えたら採らない。相手は基線 m2349（2 つの線の文書では、食の線の相手は m2344 か 1 つ前の基線・日用の線の相手は食の線の木）。
#   足した線は READ の 4 本だけ（20 種の束・止めて読む）。数は m2349 の違う種どうしの対 20 組を 2 万回組み直した 99 点を外側へ 2 桁に丸めた物（結果の前・席の文書 §4）。
# 【飛ばす物】滅んだ国・まだ無い国の行は〈表の欠け〉と読まない：国ごとの比は両方の木に在る種だけで作り、消えた種の数を並べる。清が居ない期は清の行を 0 と数え、清の線はその種を抜いて数える（抜いた数を書く）。
# 種 14 は、恒等の線 c369dp だけでも動く見込み（main に在り m2349 に無い）＝種 14 を抜いた比も必ず並べる（判じは入れた値）。
import collections as C, contextlib, io, json, math, os, random, re, sys
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [os.path.join(HERE, '..', 'goodsbuy'), os.path.join(HERE, '..', 'c369nf')]; sys.dont_write_bytecode = True
import read_gb as R, read_nf as N
ME, NAN = 'goods', float('nan'); gm, pair, say = R.gm, R.pair, R.say
# （名・食の線の表の何本目か・日用の線の表の何本目か・予言〔種 1〜10・11〜20〕）
MAP = [('死の数・世界 1816〜1949 年', 0, 0), ('死の数・世界 1784〜1815 年', 1, 1), ('死の数・世界 1820〜35 年', 2, None), ('死の数・世界 1816〜49 年', None, 2), ('死の数・世界 1850〜99 年', 3, 3), ('死の数・世界 1900〜49 年', 4, 4), ('死の率・職人 1816〜49 年', 5, 5),
       ('死の率・工場労働者 1816〜49 年', 6, 9), ('死の率・工場労働者 1850〜99 年', None, 10), ('実質の産出・世界 1850 年', 7, 6), ('実質の産出・世界 1900 年', 8, 7), ('日用の充足 1850〜99 年', None, 8)]
# 予言は線を固定した後（コミット af36a933f の後）に、もう在る表から書いた：①別の木の組 53dcce15c（波368 の 2 本が無い）÷m2349 ②食の線の実測÷m2349 × 日用の線の実測÷食の線。どちらも種 1〜20＝見た種（席の文書 §4）
PRE = {1: ((.58, .78), (.56, .76)), 2: ((.74, .90), (.78, .95)), 3: ((.62, .92), (.54, .78)), 4: ((.54, .78), (.48, .68)), 5: ((.66, .95), (.66, .95)), 6: ((.72, 1.10), (.78, 1.15)), 7: ((.48, .68), (.38, .55)), 8: ((.55, 1.0), (.60, 1.0)), 9: ((.65, 1.15), (.65, 1.10)), 10: ((.975, 1.015), (.985, 1.025)), 11: ((.99, 1.045), (.98, 1.04)), 12: ((.94, .97), (.955, .985))}   # 線の番号 → 種 1〜10 と 11〜20 の（下, 上）
PRE_B = {'清の死 1784-1815': (.80, 1.05), '清の死 1816-1849': (.60, 1.0), '清の死 1850-1899': (.60, 1.05), '清の死 1900-1949': (.60, 1.40), '9 国の外の死 1784-1815': (.95, 1.30), '9 国の外の死 1816-1849': (.48, .72), '9 国の外の死 1850-1899': (.50, .75), '9 国の外の死 1900-1949': (.72, 1.0), '清の工場労働者の率 1816-1849': (.05, .80), '清の職人の率 1816-1849': (.60, .95), '日用の充足 1850〜99 年': (.955, .98)}   # 束の行の名 → 20 種の束の（下, 上）
def table():
    """線の表：（番号つきの名・式・向き・厳しい方の数・食の線の数・日用の線の数）。どちらの表の線も 1 本ずつ必ず使う"""
    assert sorted(a for _, a, _b in MAP if a is not None) == list(range(9)) == list(range(len(N.LINES))) and sorted(b for *_x, b in MAP if b is not None) == list(range(11)) == list(range(len(R.LINES))) and len(R.LINE2) == 2, '元の読み手の線の本数が違う'
    o = []
    for i, (nm, a, b) in enumerate(MAP, 1):
        x, y = N.LINES[a] if a is not None else None, R.LINES[b] if b is not None else None; assert not (x and y) or x[2] == y[2]
        op = (x or y)[2]; v = [z[3] for z in (x, y) if z]; o.append((f'{i} {nm}', (y or x)[1], op, min(v) if op == '>' else max(v), x and x[3], y and y[3]))
    return o
QING = lambda p, c=None, k='famineK': R.fam(p, '清', c, k)
QRATE = lambda p, c: lambda T, a, s: 0.0 if QING(p, [c], 'personYearsK')(T, a, s) == 0 else R.rate(p, [c], '清')(T, a, s)   # 清が居ない期は 0（比は出ない）＝読めない種と取り違えない
READ = [('清の飢えの死 1816〜49 年', QING('1816-1849'), 1.16), ('9 国の外の飢えの死 1784〜1815 年', R.OUT9('1784-1815'), 1.22), ('清の飢えの死 1900〜49 年', QING('1900-1949'), 2.21), ('清の工場労働者の飢えの率 1816〜49 年', QRATE('1816-1849', '工場労働者'), 4.74)]
def load():
    a = [x for x in sys.argv[1:] if not x.startswith('--')]; o = dict(x[2:].split('=', 1) for x in sys.argv[1:] if x.startswith('--')); assert len(a) == 1 and set(o) <= {'base', 'sha', 'nochk'}, '引数'
    keep = sys.argv
    if 'base' not in o: T, H = R.load(a[0], ('base', ME))
    else:   # Linux の腕は 5 種ずつ 4 つ・工房の表も 20 種。手元の基線は 10 種ずつ 2 つ
        sys.argv = ['read_fg.py', o['base']]; T, H = R.load(o['base'], ('base',)); par = (R.PARTS, R.HALF, R.NP, R.NOS4)
        R.PARTS, R.HALF, R.NP, R.NOS4 = 'abcd', 2, 5, set(); sys.argv = ['read_fg.py', a[0], f'--sha={o["sha"]}']; t, h = R.load(a[0], (ME,)); T.update(t)
        R.PARTS, R.HALF, R.NP, R.NOS4 = par
        if all(g in h[ME] for g in 'abcd'): H[ME] = {g: {k: (sum(h[ME][x][k] for x in z) / (2 if k == '計算量' else 1)) for k in h[ME][z[0]]} for g, z in (('a', 'ab'), ('b', 'cd'))}   # 数は足し、計算量は平均
        if 'nochk' not in o: chk(a[0], o['base'], json.load(open(o['sha'], encoding='utf-8')).get('chk'))
    sys.argv = keep
    for arm in ('base', ME):   # 清が居ない期＝階級の表に清の行が無い。0 人・0 死と置く（表の欠けではない）
        for s in R.S20:
            if not T[arm]['cls'].get(s): continue
            for p in R.PER:
                miss = [c for c in R.CLS if (p, '清', c) not in T[arm]['cls'][s]]
                if len(miss) == len(R.CLS): print(f'  {arm} 種 {s} {p}：清が居ない＝清の行を 0 と数える')
                elif miss: say(1, f'{arm} 種 {s} {p} の清の階級の行が一部だけ無い {miss[:3]}')
                for c in miss if len(miss) == len(R.CLS) else (): T[arm]['cls'][s][p, '清', c] = {'personYearsK': 0.0, 'famineK': 0.0}
    return T, H
def chk(D, base, sha):
    """同じ基線の木を Linux で走らせた種 11〜15 と、手元の同じ種の表を、字のまま比べる"""
    i = f'{D}/chk_c_info.txt'
    if not os.path.exists(i): return say(1, '手元と Linux が同じ世界かの確かめの走り（chk_c）が無い')
    h = re.search(r'head=([0-9a-f]{40})', open(i, encoding='utf-8').read()); b = json.load(open(f'{base}/sha.json', encoding='utf-8'))['base']
    if not h or not h[1] == sha == b: return say(1, f'確かめの走りの木が基線と違う（{h and h[1][:9]}・{str(sha)[:9]}・手元 {b[:9]}）')
    def rows(p):
        with open(p, encoding='utf-8') as f: k = f.readline(); return [k] + [l for l in f if 11 <= int(l.split('\t', 1)[0]) <= 15]
    bad = []
    for t in ('wld', 'nat', 'cls', 'arty', 'close', 'hol', 'jmp', 'sav', 'reg', 'dft'):
        if not os.path.exists(f'{D}/chk_c_{t}.tsv'): return say(1, f'確かめの走りの表 {t} が無い')
        x, y = rows(f'{D}/chk_c_{t}.tsv'), rows(f'{base}/base_b_{t}.tsv')
        if x != y or len(x) < 6: bad.append(f'{t}（行 {len(x) - 1}・{len(y) - 1}）')
    print('  手元と Linux の同じ木（基線・種 11〜15）：' + ('10 の表が 1 字も違わない' if not bad else '★違う ' + '・'.join(bad)))
    if bad: say(1, '手元と Linux が同じ世界でない ' + '・'.join(bad))
@contextlib.contextmanager
def fix(*sub):
    """元の読み手の節をそのまま回し、この組では当てはまらない字（前の走りの予言・前の木の名）だけを出力から外す"""
    b = io.StringIO()
    try:
        with contextlib.redirect_stdout(b): yield
    finally:
        t = re.sub(r'　予言 -?[\d.]+〜-?[\d.]+(＝外れ)?|＝外れ|　予言 (額 )?[\d.]+〜[\d.]+', '', b.getvalue())
        for x, y in sub: t = t.replace(x, y)
        print(t, end='')
def bundle(T, nm, f, S=R.S20):
    r = {s: x[0] for s in S if (x := pair(T, ME, f, [s]))}; l = [math.log(x) for x in r.values()]; n = len(l); m = sum(l) / n if n else NAN; sd = (sum((x - m) ** 2 for x in l) / (n - 1)) ** .5 if n > 1 else NAN; b = math.exp(m) if n else NAN; g = [gm([r[s] for s in gg if s in r]) for _g, gg in R.GP]; z = [[f(T, a, s) for s in S] for a in ('base', ME)]
    no = [s for s in S if s not in r]; bl = [s for s in no if not all(map(R.fin, (f(T, a, s) for a in ('base', ME))))]
    print(f'  {nm}：{g[0]:.3f}／{g[1]:.3f} 倍・束 {b:.3f}・種 14 を抜くと {gm([x for s, x in r.items() if s != 14]):.3f}・増えた種 {sum(x > 1 for x in r.values())}/{n}・t={m / (sd / n ** .5) if n > 1 and sd > 0 else 0:.1f}・20 種の和 {sum(x for x in z[0] if R.fin(x)):,.4g}→{sum(x for x in z[1] if R.fin(x)):,.4g}' + (f'・比の出ない種 {no}（どちらかが 0）' if no and not bl else f'・★読めない種 {bl}' if bl else '') + R.out(b, PRE_B.get(nm)))
    return b, n, bl
def half(T, sd):
    d = [T[ME]['close'][s][()]['half'] - T['base']['close'][s][()]['half'] for s in R.S20]; rnd = random.Random(sd); return sum(d), (1 + sum(sum(x if rnd.random() < .5 else -x for x in d) >= sum(d) for _ in range(20000))) / 20001
def judge(T, H):
    print(f'\n== 止める線 12 本（goods÷base・組ごと・どちらかの組で超えたら採らない）')
    for i, (nm, f, op, L, a, b) in enumerate(table()):
        for j, (gn, S) in enumerate(R.GP):
            r = pair(T, ME, f, S); x = gm([v for s in S if s != 14 for v in pair(T, ME, f, [s])]); R.ring(nm, gn, r, op, L, f'（中央 {R.mid(T, "base", f, S):.4g}→{R.mid(T, ME, f, S):.4g}）' + (f'・種 14 を抜くと {x:.3f}' if j else '') + f'・元の数 食 {a}・日用 {b}', pre=PRE.get(i + 1, (None, None))[j])
    print('\n== 止める線 2 本（20 種の束・日用の線の席の 12・13 本目のまま）')
    for nm, f, L, _w in R.LINE2:
        b, n, bl = bundle(T, nm, f); print(f'    線 {L} 倍超')
        if bl or n < 15: say(1, f'{nm} の比が読めない（比の出た種 {n}・読めない種 {bl}）')
        elif b > L: say(0, f'{nm}（{b:.3f} 倍）')
    L, R.LINES = R.LINES, []
    with fix(('：止める線 11 本（設計 §7・数はこの元に合わせた）', '：働いた事の線・揺れでは鳴らない線・止めて読む線（2 つの線の読み手のまま）')): R.lines(T, H, ME)
    R.LINES = L
    print('\n== 止めて読む線（食の線の席）')
    for gn, S in R.GP:
        v = R.vals(T, ME, N.fed('1816-1849'), S); m = R.med(v); nm = '稼ぎの足りない職人のうち食を買えた目安 1816〜49 年'; print(f'  {nm} 種{gn}：{R.mid(T, "base", N.fed("1816-1849"), S):.1f}→{m:.1f}%　線 15 未満')
        if R.ok(nm, gn, v) and m < 15: say(2, f'食の仕組みが働いていない＝{nm} 種{gn}（{m:.1f}%）')
    t, p = half(T, 39); print(f'  人口が頂点の半分を割って終わった州：20 種の和の増え {t:+.0f}・並べ替えの検定（片側）p={p:.4f}　線 0.05 未満')
    if p < .05: say(2, f'頂点の半分を割った州が増えた（{t:+.0f}・p={p:.4f}）')
    print('\n== 足した止めて読む線 4 本（20 種の束）')
    for nm, f, L in READ:
        b, n, bl = bundle(T, nm, f); print(f'    線 {L} 倍超')
        if bl or n < 10: say(1, f'{nm} の比が読めない（比の出た種 {n}・読めない種 {bl}）')
        elif b > L: say(2, f'悪い側：{nm}（{b:.3f} 倍）')
def must(T):
    print('\n== 必ず書く行（悪い側として分かっている物）')
    for sc, f in (('清', QING), ('9 国の外', R.OUT9), ('9 国で清の外', lambda p, c=None: lambda T, a, s: R.fam(p, '9国', c)(T, a, s) - QING(p, c)(T, a, s))):
        for p in R.Q4: bundle(T, f'{sc}の死 {p}', f(p))
    for p in R.Q4:
        for c in ('工場労働者', '職人', '使用人'): bundle(T, f'清の{c}の率 {p}', QRATE(p, c))
    for c in ('商人', '資本家', '使用人'):
        for p in R.Q4: bundle(T, f'世界の{c}の率 {p}', R.rate(p, [c]))
    bundle(T, '日用の充足 1850〜99 年', table()[11][1])
    print('  -- 国ごとの産出と人口（両方の木に残った種だけの比・消えた種の数）'); has = lambda a, s, y, n: (v := R.cell(T, a, 'nat', s, (str(y), n), 'popK')) == v and v > 0
    for n in R.N9:
        print(f'  {n}：' + '　'.join(f'{y} 年 ' + '・'.join(f'{lab} {gm(pair(T, ME, lambda T_, a, s: R.cell(T_, a, "nat", s, (str(y), n), c), g)):.2f}' for c, lab in (('realGdp', '産出'), ('popK', '人口'))) + f'（{len(g)} 種・消えた種 {sum(not has("base", s, y, n) for s in R.S20)}→{sum(not has(ME, s, y, n) for s in R.S20)}）' for y in (1820, 1850, 1900, 1913, 1949) for g in [[s for s in R.S20 if has('base', s, y, n) and has(ME, s, y, n)]]))
    l2, R.LINE2, R.PRE2 = R.LINE2, [], {}
    with fix(('\n== 足した止める線 2 本（20 種の束の幾何平均・今より大きく悪くなった時だけ止める線）\n', '')): R.more(T, ME)
    R.LINE2 = l2
def main():
    try:
        assert not any(k in os.environ for k in ('GB_NP', 'GB_NOS4', 'GB_OLD', 'NF_S0', 'NF_NP', 'NF_NOS4')), '元の読み手の確かめ用の環境の値が残っている'
        T, H = load()
        if R.WHY: R.show('走りの頭', 1, sorted(R.WHY)); return 2
        judge(T, H); must(T); w = list(R.WHY)
        with fix(('食の線だけ＝base÷m2344／2 本＝腕÷m2344', '1 つ前の基線＝base÷m2344／腕÷m2344'), ('：食の線だけ ', '：基線 '), ('／2 本 ', '／腕 '), ('（この節の予言は前の走りの物）', '')): R.reads(T, ME); R.record(T, ME)
        assert len(R.WHY) == len(w), '読む行か記録の節が判じを変えた'
        k = min((x for x, _t in w), default=3); R.show('goods（食の線＋日用の線）÷基線', k, sorted(w)); return (1, 2, 3, 0)[k]
    except Exception as e: print(f'\n== 判じ：★★決められない　読み手が表を読めない：{type(e).__name__} {e}'); return 2
if __name__ == '__main__': sys.exit(main())
