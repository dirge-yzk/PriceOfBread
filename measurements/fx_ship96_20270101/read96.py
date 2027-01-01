# 種 1〜20・668 四半期・木 3 本で、〈船の線だけ〉と〈贅沢の直し〉を別々に 1 度だけ決める読み手。決めは全て〈AI の推奨・確認待ち〉
#   python -I -X utf8 read96.py <pv-out/ship96 を開いた置き場> --full=<pv-out/fx-shiplux5 を開いた置き場> --fullb=<pv-out/fx-shipbuy5 を開いた置き場> [--only=ship または --only=lux]
#   python -I -X utf8 read96.py - --full=<同> --fullb=<同> --only=gate   走り（arms96）を送る前の関所。全試験・壊し・セーブ・木の一致・種 901 の開幕の船腹だけを読む。終了 0 の時だけ arms96 を送る（1 当たり・2 読めないか幅の外＝送らない）
# 線と数え方の元＝枝 fx/shiplux5 の measurements/fx_shiplux5_20270101_prereg.txt。線の値はここで決めていない
# 【木】m＝main に計器の列だけ（probe/shipbase5）／b＝船の線だけ（fx/shipbuy5）／t＝船の線＋贅沢の直し（fx/shiplux5）。同じ種どうし
# 【終了の番号】決めが 2 つ在るので番号も 2 つ。1 つの決めごとに 0＝全部通った／1＝どれかの線に当たった（採らない）／2＝当たりは無いが決められない。
#   何も付けない時の終了の番号は 10×船の番号＋贅沢の番号（例 1＝船は通り贅沢は外れ・11＝両方外れ・20＝船が決められない）。--only を付けると、その決めの番号 0・1・2 だけを返す。引数の誤りや落ちた時は 99
#   船が 0 でない時は、贅沢の番号が 0 でも贅沢の直しは出さない（結びの字に書く）
# 【決める線】船：K1 破綻・行き詰まり・損失 financing の外の異常・数でない値・全試験か壊しの赤・セーブを挟む走りの違い／K2 推定 280 秒超／K3 海の残りのずれと容量の超え 1e-9 超／K4 片方の国の船が残るのに通らなかった重さ 1e-9 倍超／K5 港の段の確かめ／K7 船腹÷目標 0.7 未満の 10 年 2 個以上／H1〜H3（÷main）
#   贅沢：同じ壊れと害を直した木で＋W1（.9〜1.1・両方の期）＋線 1（実際に細った額÷実の払い .40 以上・両方の期）＋線 2（商人の贅沢の払いの減り÷引いた額 1784〜1809 年 .14〜.42、かつ減った種 16/20 以上）
# 【決めに使わない】W2（同じ数え方で先頭に並べる）・飢えの死・産出・稼ぎ−必需。K6 と G1〜G3 は種 141〜150 の下見で済ませた（相手の木が要る）
# 【開幕の幅】1784〜89 年の船腹・船腹÷目標・海の荷が、古い main の上の同じ木の下見（種 141〜150 の平均・kit/sha.json の open）から外れたら、その木の決めは〈決められない〉。1 に当たる線ではない
#   ★関所の比べる側は、2027-01-01 の関所の結果（種 901 の直した木の船腹÷目標 1.58 倍）を見た後に、種 901 の 1 本から、物差しと同じ種 141〜150 の平均（open10/）へ替えた。物差しも幅も決める線も動かしていない＝枝 fx/ship96reg の measurements/fx_ship96_20270101_prereg2.txt
import collections as C, contextlib, csv, importlib.util, io, json, math, os, re, shutil, statistics as st, sys, tarfile, tempfile, traceback
sys.stdout.reconfigure(encoding='utf-8'); sys.dont_write_bytecode = True; sys.excepthook = lambda *e: (traceback.print_exception(*e), sys.stdout.flush(), os._exit(99))
H = os.path.dirname(os.path.abspath(__file__)); D = sys.argv[1]; opt = lambda k: next((a[len(k):] for a in sys.argv[2:] if a.startswith(k)), None); FULL = {'t': opt('--full='), 'b': opt('--fullb=')}; ONLY = opt('--only='); assert ONLY in (None, 'ship', 'lux', 'gate')
sha = json.load(open(H + '/kit/sha.json', encoding='utf-8')); f = float; med = st.median; ARMS = 'mbt'; NM = {'m': 'main', 'b': '船だけ', 't': '直した木'}; WN = {'m': 'ma', 'b': 'sb', 't': 'lx'}; DN = {'b': '船の線だけの決め', 't': '贅沢の直しの決め'}
JOB = {'a': range(1, 6), 'b': range(6, 11), 'c': range(11, 16), 'd': range(16, 21)}; SEEDS = [str(s) for r in JOB.values() for s in r]; NS = len(SEEDS); DEC = tuple(range(1790, 1950, 10)); LATE = DEC[10:]; ALL = range(1783, 1951); LONG = range(1790, 1950); TERMS = ((1784, 1889), (1890, 1949))
BAD = {a: [] for a in ARMS}; HIT = {a: {} for a in 'bt'}; UND = {a: {} for a in 'bt'}; SEC = C.defaultdict(list); V = {a: C.defaultdict(lambda: C.defaultdict(float)) for a in ARMS}; RGN = {a: C.defaultdict(float) for a in ARMS}; CLS = {a: C.defaultdict(float) for a in ARMS}; FAM3 = {a: [0.0] * 3 for a in ARMS}
rd = lambda d, n: open(f'{d}/{n}', encoding='utf-8', errors='replace').read(); hit = lambda a, k, t: HIT[a].setdefault(k, []).append(t); und = lambda a, k, t: UND[a].setdefault(k, []).append(t); say = lambda q: '／'.join(f'{k}（{"・".join(x)[:160]}）' for k, x in sorted(q.items()))
TOP = {'pg.drift', 'ck.over', 'ck.left'}; NEED = ('sh', 'ck', 'sx', 'pg', 'mb', 'bk', 'lu', 'pf', 'gd', 'wg', 'fd', 'pd', 'cd', 'chk')
def T(a, k, h, t): print(f'  {"★" if h else "○"} {k}：{t}'); h and hit(a, k.split(' ')[0], t.split('・')[0])
def take(a, t, rows):   # 畳んだ表を、木×欄×(種, 年, 国) の和へ。国 None＝世界
    v = V[a]
    for r in rows:
        y = int(r['year'])
        if t == 'pd': RGN[a][r['s'], y, r['nation'], r['region']] += f(r['famineK']); continue
        if t == 'cd': CLS[a][r['s'], y, r['nation'], r['className']] += f(r['famineK']); continue
        n = r.get('nation'); p = t + '.' + (r['cls'] + '.' if 'cls' in r else '')
        for k, z in r.items():
            if k in ('s', 'year', 'nation', 'cls'): continue
            z = f(z); u = v[p + k]
            if p + k in TOP: u[r['s'], y, None] = max(u[r['s'], y, None], z); continue
            u[r['s'], y, None] += z
            if n is not None: u[r['s'], y, n] += z
def batch(a, j):
    B = BAD[a]; w = WN[a] + '_' + j; Z = [str(s) for s in JOB[j]]; i, b = (rd(D, f'{w}_{x}.txt') if os.path.exists(f'{D}/{w}_{x}.txt') else '' for x in ('info', 'b')); e = lambda p, t: (lambda m: m[1] if m else None)(re.search(p, t))
    v = [e(r'破綻（未完走）: (\d+)/5\b', b), e(r'デッドロック発生: (\d+)/5\b', b), e(r'異常総数: (\d+)', b)]; odd = [l for l in b.split('\n') if l.startswith('異常の行')]; harm = [l for l in odd if '損失financing' not in l]
    def broke(t): hit(a, 'K1', t) if a != 'm' else B.append('main の側の壊れ：' + t)
    if 'head=' + sha[a] in i and '★係数の上書き' not in b and (v[0] not in (None, '0') or v[1] not in (None, '0') or harm): broke(f'{w} 破綻 {v[0]}・行き詰まり {v[1]}・異常 {len(harm)}' + ''.join('／' + l[:120] for l in harm[:2]))   # 壊れは、表がそろうかを見る前に数える
    if os.path.exists(f'{D}/{w}_error.txt'): B.append(f'{w}：' + rd(D, w + '_error.txt')[:300].replace('\n', '／')); return
    lost = [x for x in ('info.txt', 'b.txt', 'cost.txt', 'rd.tgz') if not os.path.exists(f'{D}/{w}_{x}')]
    if lost: B.append(f'{w} の {lost} が無い'); return
    if 'head=' + sha[a] not in i or 'post_rc=0' not in i: B.append(f'{w}：違う木か、畳む台本の失敗（{i[:160]}）'); return
    c = rd(D, f'{w}_cost.txt'); q = e(r'推定の計算量（1試合）: ([\d.]+) 秒', c)
    if None in v or q is None or '各668四半期' not in c or int(v[2]) != len(odd): B.append(f'{w} の成績表か計算量の行が無いか、異常の数が合わない（{v}・{len(odd)}）'); return
    if '★係数の上書き' in b: B.append(f'{w}：係数の上書きが在る'); return
    SEC[a].append(f(q)); print(f'  {NM[a]} {w} {sha[a][:9]}：破綻 {v[0]}・行き詰まり {v[1]}・異常 {v[2]}（損失の旗の外 {len(harm)}）・ハーネス不合格の試合 {e(r"ハーネス不合格を含む試合: ([0-9/]+)", b)}・推定 {f(q):.1f} 秒')
    try:
        with tarfile.open(f'{D}/{w}_rd.tgz') as z:
            M = {os.path.basename(m.name)[:-4]: m for m in z.getmembers() if m.name.endswith('.tsv')}; lack = [t for t in NEED if t not in M] + ([f'{t}_s{s}' for t in ('lux', 'trnation') for s in Z if f'{t}_s{s}' not in M] if a == 't' else [])
            if lack: B.append(f'{w} の表 {lack} が無い'); return
            if a != 't' and any(k.startswith('lux_s') for k in M): B.append(f'{w}：直した木でないのに、船の列の写しが在る＝木の取り違え')
            for t in NEED:
                r = csv.DictReader(io.TextIOWrapper(z.extractfile(M[t]), encoding='utf-8'), delimiter='\t', quoting=csv.QUOTE_NONE)
                if t != 'chk': take(a, t, r); continue
                r = list(r)
                if sorted(x['s'] for x in r) != sorted(Z) or any((x['lastQ'], x['quarters']) != ('667', '668') for x in r): B.append(f'{w}：種か四半期が足りない')
                for x in r:
                    FAM3[a] = [p + f(x[k]) for p, k in zip(FAM3[a], ('famYear', 'famRegion', 'famClass'))]
                    if x['badN'] != '0': broke(f'種 {x["s"]} の数でない値 {x["badN"]}（{x["badCols"]}）')
    except (OSError, EOFError, KeyError, ValueError, tarfile.TarError, UnicodeDecodeError) as q: B.append(f'{w}_rd.tgz が読めない（{q!r}）')
def opening(a, S, stop=True):   # 開幕の船腹（1784〜89 年の、種と年の平均）。下見の同じ木の何倍か。stop なら、幅の外は〈決められない〉
    w = lambda k, ys: math.fsum(V[a][k].get((s, y, None), math.nan) for s in S for y in ys) / len(S) / len(ys); ys = range(1784, 1790); R = sha['open'][a]
    v = {'cap84': w('sh.cap', [1784]), 'cap': w('sh.cap', ys), 'fill': div(w('sh.cap', ys), w('sh.target', ys)), 'sea': w('ck.seaWeight', ys)}; q = {k: div(v[k], R[k]) for k in v}; W = {k: (.8, 1.25) if 'cap' in k else (.5, 1.5) for k in v}; out = [k for k in v if not W[k][0] <= q[k] <= W[k][1]]; J = {'cap84': '1784 年の船腹', 'cap': '1784〜89 年の船腹', 'fill': '船腹÷目標', 'sea': '海の荷'}
    print(f'  {"★ 幅の外" if out and stop else "○" if stop else "・"} 開幕 {NM[a]}（{len(S)} 種の平均）：' + '・'.join(f'{J[k]} {v[k]:,.3f}（下見の {q[k]:.3f} 倍' + (f'・幅 {W[k][0]}〜{W[k][1]}）' if stop else '）') for k in v))
    if out and stop: und(a, '開幕の幅', '・'.join(f'{J[k]} {q[k]:.2f} 倍' for k in out))
def gate(a):   # 種 901 の 1 本（全試験の回に在る）：形・壊れ・開幕の船腹
    d, w = FULL[a], {'b': 'sb901', 't': 'lx901'}[a]
    try:
        i, b = (open(f'{d}/{w}_{x}.txt', encoding='utf-8', errors='replace').read() for x in ('info', 'b'))
        if 'head=' + sha[a] not in i or 'post_rc=0' not in i: und(a, '種 901', f'違う木か、畳む台本の失敗（{i[:120]}）'); return
        m = [re.search(p, b) for p in (r'破綻（未完走）: (\d+)/1\b', r'デッドロック発生: (\d+)/1\b', r'異常総数: (\d+)')]; odd = [l for l in b.split('\n') if l.startswith('異常の行')]; bad = [l for l in odd if '損失financing' not in l]
        if None in m or int(m[2][1]) != len(odd): und(a, '種 901', '成績表の行が無いか、異常の数が合わない'); return
        with tarfile.open(f'{d}/{w}_rd.tgz') as z:
            M = {os.path.basename(x.name)[:-4]: x for x in z.getmembers() if x.name.endswith('.tsv')}; lack = [t for t in (*NEED, *(('lux_s901', 'trnation_s901') if a == 't' else ())) if t not in M]
            if lack: und(a, '種 901', f'表 {lack} が無い'); return
            if a == 't' and z.extractfile(M['lux_s901']).readline().decode('utf-8').rstrip('\n') != 'year\tquarter\tnation\tshipDue\tshipCut': und(a, '種 901', '実際に細った額の列の見出しが違う')
            for t in ('sh', 'ck', 'chk'):
                r = list(csv.DictReader(io.TextIOWrapper(z.extractfile(M[t]), encoding='utf-8'), delimiter='\t', quoting=csv.QUOTE_NONE))
                if t != 'chk': take(a, t, r); continue
                if [(x['s'], x['lastQ'], x['quarters']) for x in r] != [('901', '667', '668')]: und(a, '種 901', '種か四半期が足りない')
                if any(x['badN'] != '0' for x in r): hit(a, 'K1', '種 901 に数でない値')
        T(a, 'K1 種 901', m[0][1] != '0' or m[1][1] != '0' or bool(bad), f'破綻 {m[0][1]}・行き詰まり {m[1][1]}・異常 {len(odd)}（損失の旗の外 {len(bad)}）' + ''.join('／' + l[:120] for l in bad[:3])); opening(a, ['901'], False); open10(a)
    except (TypeError, OSError, EOFError, KeyError, ValueError, tarfile.TarError) as e: und(a, '種 901', f'読めない（{e!r}）'[:160])
def open10(a):   # 開幕の幅は、物差し（古い main の上の同じ木・種 141〜150）と同じ 10 種の平均で見る。登録 measurements/fx_ship96_20270101_prereg2.txt。種 901 の 1 本の値は並べるだけ
    S = [str(s) for s in range(141, 151)]; seen = []
    try:
        for j in 'ab':
            w = f'{WN[a]}_{j}'; i = rd(H + '/open10', w + '_info.txt')
            if 'head=' + sha[a] not in i or 'post_rc=0' not in i or 'q=28' not in i: und(a, '開幕の幅', f'10 種の走り {w} が違う木か、畳む台本の失敗'); return
            with tarfile.open(f'{H}/open10/{w}_rd.tgz') as z:
                M = {os.path.basename(x.name)[:-4]: x for x in z.getmembers() if x.name.endswith('.tsv')}
                for t in ('sh', 'ck'):
                    r = list(csv.DictReader(io.TextIOWrapper(z.extractfile(M[t]), encoding='utf-8'), delimiter='\t', quoting=csv.QUOTE_NONE)); take(a, t, r); seen += [x['s'] for x in r if t == 'sh']
    except (OSError, EOFError, KeyError, ValueError, tarfile.TarError) as e: und(a, '開幕の幅', f'10 種の走りが読めない（{e!r}）'[:160]); return
    if sorted(set(seen)) != sorted(S): und(a, '開幕の幅', f'10 種の走りの種が違う（{sorted(set(seen))}）'); return
    opening(a, S)
def full(a):   # 全試験・重い試験（a の木）・壊しとセーブと土台の腕の一致（直した木の回に在る＝両方の決めに同じ結果を使う）。試験の抜けは、組ごとでなく全部の和を、その木の名簿〔--list-tests〕と突き合わせる
    d = FULL[a]
    if not d: print('  － K1 全試験：未読'); und(a, '全試験', '未読'); return
    def ft(n, d=d):
        try: return open(f'{d}/{n}', encoding='utf-8', errors='replace').read()
        except OSError: und(a, '全試験', f'{n} が無い'); return ''
    if 'code=' + sha[a] not in ft('code.txt'): und(a, '全試験', '違う木か、木の札が無い＝赤も緑も数えない'); return
    red = []; cnt = ran = 0; parts = []
    for p in ('H1', 'H2', 'I1', 'I2', 'T1', 'T2', 'R', 'UI'):
        t = ft(f'tests_{p}.txt'); m = re.match(r'part=\S+ rc=(\d+) sec=\d+ (\{.*\})', t); k = m and {x: int(y) for x, y in re.findall(r"'(\w+)': (\d+)", m[2])}
        if not k: und(a, '全試験', f'組 {p} が走っていない'); continue
        cnt += k.get('Passed', 0); ran += sum(k.values()); parts.append(f'{p} {k.get("Passed", 0)}'); r = [l for l in t.split('\n')[1:] if l.startswith('PriceOfBread')]; red += [f'{p}：{x[:170]}' for x in (r if r or m[1] == '0' else [f'rc={m[1]}'])]
    m = re.match(r'tests=(\d+) ui=(\d+) heavy=(\d+)', ft('list.txt')); h = re.search(r'Failed:\s*(\d+), Passed:\s*(\d+), Skipped:\s*(\d+)', ft('full.txt'))
    if not h: und(a, '全試験', '重い試験が走っていない')
    elif int(h[1]): red.append('重い試験 ' + h[0])
    if not m: und(a, '全試験', '試験の名簿の数が無い')
    else:
        if ran != int(m[1]) + int(m[2]): und(a, '全試験', f'試験の和が名簿と合わない（走った {ran}・名簿 {int(m[1]) + int(m[2])}）')
        if h and sum(map(int, h.groups())) != int(m[3]): und(a, '全試験', f'重い試験の数が名簿と合わない（{h[0]}・名簿 {m[3]}）')
        if int(m[1]) + int(m[2]) < sha['least'][a]: und(a, '全試験', f'名簿の数 {int(m[1]) + int(m[2])} が前の回の本数 {sha["least"][a]} より少ない')
    wrong = []; oks = []; dm = FULL['t']
    if dm is None or 'code=' + sha['t'] not in ft('code.txt', dm): und(a, '全試験', '壊しの表（直した木の回）が読めない')
    else:
        for nm, gs, mu in (('船の線の壊し', sha['gb'], sha['mutb']), *((('贅沢の直しの壊し', sha['gl'], sha['mutl']),) if a == 't' else ())):
            ls = [l for k in gs for l in ft(f'mut_{k}.tsv', dm).split('\n')]; ok = sum('\t予定どおり' in l for l in ls); wr = [l for l in ls if '★違う' in l]; ctl = [l for l in ls if l.startswith('n0 ')]; wrong += wr; left = [l for l in ls if re.match(r'( [MDA]|[MDARU][ MDU]|\?\?) ', l)]; left and und(a, '全試験', f'{nm}の後に、木が元へ戻っていない（{left[0][:90]}）'); oks.append(f'{nm} {ok}/{mu}')
            if len(ctl) != len(gs) or any('\t緑\t' not in l for l in ctl): und(a, '全試験', f'{nm}の対照が緑でない（{len(ctl)} 本）')
            elif ok + len(wr) != mu: und(a, '全試験', f'{nm}の数が合わない（予定どおり {ok}・違う {len(wr)}・要る {mu}）')
        idn = ft('ident.txt', dm); sv = ft('save.txt', dm)
        print('  ' + ('○ 土台の腕：main と計器の列だけを足した木は、種 901・240 四半期で 1 バイトも違わない' if '土台の結び：合う' in idn else '－ 土台の腕が main と同じ世界を出すかが、合わないか読めない')); '土台の結び：合う' in idn or und(a, '土台の腕', '計器の列だけを足した木が main と違うか、比べていない')
        if re.search(r'^savetest OK', sv, re.M): print('  ○ セーブを挟む走り：緑' + ('（直した木で回した物）' if a == 'b' else ''))
        elif re.search(r'^savetest 不一致', sv, re.M): T(a, 'K1 セーブ', True, 'セーブを挟む走りが続けた走りと違う')
        else: print('  － セーブを挟む走り：結びの行が無い'); und(a, 'セーブ', 'セーブを挟む走りが終わっていない')
        if a == 't':
            if 'ident の結び：合う' not in idn: T(a, 'K1 同じ木', True, '同じ木の 2 回か、計器の列の前と後の表が違う') if re.search(r'^★\w+ .*違う', idn, re.M) else und(a, '全試験', '同じ木の 2 回の比べが読めない')
    T(a, 'K1 全試験', bool(red or wrong), f'全試験 赤 {len(red)}、壊しの違い {len(wrong)}・緑 {cnt:,}（{" ".join(parts)}）・走った {ran:,}・名簿 {m and m[0]}・重い試験 {h and h[0]}・' + '、'.join(oks) + ('（壊しは直した木で回した物）' if a == 'b' else '') + ''.join('\n      ' + x for x in red[:20] + wrong[:10]))
d10 = lambda d: range(d, d + 10); div = lambda p, q: p / q if q > 0 else (math.nan if p != p or q != q else math.inf if p > 0 else 1.0)
if ONLY == 'gate':
    for a in 'bt': print(f'== 関所 {NM[a]} {sha[a][:9]}'); full(a); gate(a)
    c = {a: 1 if HIT[a] else 2 if UND[a] else 0 for a in 'bt'}
    for a in 'bt': print(f'## 関所 {NM[a]}：{c[a]}' + (f'・当たり {say(HIT[a])}' if HIT[a] else '') + (f'・読めないか幅の外 {say(UND[a])}' if UND[a] else ''))
    r = 1 if 1 in c.values() else max(c.values()); print('## ' + ('arms96 を送ってよい' if r == 0 else 'arms96 を送らない・元を読む') + '〈AI の推奨・確認待ち〉'); sys.stdout.flush(); os._exit(r)
print('== 1 走りの札')
for a in ARMS:
    for j in JOB: batch(a, j)
for a in ARMS:
    if BAD[a]: continue
    for s in SEEDS:
        for k, ys in (('sh.cap', range(1784, 1950)), ('ck.seaWeight', range(1783, 1950)), ('bk.savings', range(1783, 1950)), ('wg.gdp', range(1783, 1950)), ('mb.merchMonthsK', range(1783, 1950)), ('mb.merchQ', range(1783, 1950)), ('mb.foodK', range(1783, 1950)), ('pf.popK', range(1783, 1950)), ('lu.m.popMonths', range(1783, 1950)), ('lu.a.luxPaid', range(1783, 1950)), ('fd.popMonths', range(1783, 1950))):
            miss = [y for y in ys if not V[a][k].get((s, y, None), 0) > 0]
            if miss: BAD[a].append(f'{NM[a]} 種 {s}：{k} が無い年 {miss[:4]}')
def tot(a, k, s, ys, n=None): u = V[a][k]; return math.fsum(u.get((s, y, n), 0.0) for y in ys)
one = lambda k: (lambda a, s, ys, n=None: tot(a, k, s, ys, n)); ALLS = lambda a, k, ys, S=SEEDS, n=None: math.fsum(tot(a, k, s, ys, n) for s in S)
R1 = lambda p, q, g, ys, *n: div(med(g(p, s, ys, *n) for s in SEEDS), med(g(q, s, ys, *n) for s in SEEDS)); pg = lambda a, k: sum(tot(a, 'pg.' + k, s, ALL) for s in SEEDS); mx = lambda a, k: max((z, s, y) for (s, y, n), z in V[a][k].items() if n is None); row = lambda v, p='.3f', ds=DEC: '・'.join(f'{d} {x:{p}}' for d, x in zip(ds, v))
for a in 'bt':
    if BAD[a]: continue
    if pg(a, 'newRows') == 0 or pg(a, 'open') == 0: BAD[a].append(f'{NM[a]}の港の表に、得と費用の列か、建つべき港が無い')
    if not ALLS(a, 'sx.capT', ALL) > 0 or not ALLS(a, 'sx.used', ALL) > 0: BAD[a].append(f'{NM[a]}の清算の表に、使った船の時間か容量の時間が無い')
    if any(not any((s, y, None) in V[a]['sx.full'] for y in d10(d)) for s in SEEDS for d in DEC): BAD[a].append(f'{NM[a]}の清算の表に、通らない荷の列が無い年代が在る')
if not BAD['m'] and V['m']['sx.full']: BAD['m'].append('main の側に、船の線の列が在る＝木の取り違え')
for a in ARMS:
    if not BAD[a] and any((x == x) != (a == 't') for k in ('shipDue', 'shipCut') for x in V[a]['lu.m.' + k].values()): BAD[a].append(f'{NM[a]}：引いた船の列の在る無しが違う＝木の取り違え')
if not BAD['m'] and any(ALLS('m', k, d10(d)) <= 0 for k in ('mb.bankruptK', 'mb.starve') for d in DEC): BAD['m'].append('main の商人の破産か飢えの深さが 0 の 10 年が在る＝比を作れない')
for a, B in BAD.items():
    for x in B[:8]: print(f'  － 読めない（{NM[a]}）：{x}')
    if B: [und(z, '走りの表', f'{NM[a]} ' + B[0][:120]) for z in 'bt' if a in {'b': 'mb', 't': 'mbt'}[z]]
CANB = not BAD['m'] and not BAD['b']; CANT = CANB and not BAD['t']
bank = lambda a, ys, S=SEEDS: 100 * div(ALLS(a, 'mb.bankruptK', ys, S), ALLS(a, 'mb.merchQ', ys, S) / 4); hung = lambda a, ys, S=SEEDS: 1e4 * div(ALLS(a, 'mb.starve', ys, S), ALLS(a, 'mb.merchMonthsK', ys, S)); low = lambda a, ys, S=SEEDS, m=1: 100 * div(ALLS(a, f'mb.low{m}', ys, S), ALLS(a, 'mb.foodK', ys, S))
def harm(a, S):
    r = {}
    for k, g, lim in (('H1', bank, 1.25), ('H2', hung, 1.35)): v = [div(g(a, d10(d), S), g('m', d10(d), S)) for d in DEC]; w = div(g(a, LONG, S), g('m', LONG, S)); c = sum(not x <= 2 for x in v); r[k] = (c >= 2 or not w <= lim, c, w, v)
    v = [low(a, d10(d), S) for d in DEC]; c = sum(not x <= 1 for x in v); r['H3'] = (c >= 2, c, max(v), v); return r
def w1(col):   # read_w1.py の足し方と外し方のまま、列 col の和÷実の払いの和。（終了 2 の字か None, {期: 値}, {期: 種ごと}, 読み手の字と番号）
    q = tempfile.mkdtemp(prefix='w1_', dir=H)
    try:
        for j in JOB:
            with tarfile.open(f'{D}/lx_{j}_rd.tgz') as z:
                for m in z.getmembers():
                    b = os.path.basename(m.name)
                    if not re.fullmatch(r'(lux|trnation)_s\d+\.tsv', b): continue
                    t = z.extractfile(m).read().decode('utf-8')
                    if b[0] == 'l' and col != 'shipDue': h, _, x = t.partition('\n'); assert h == 'year\tquarter\tnation\tshipDue\tshipCut', h; t = 'year\tquarter\tnation\tx\tshipDue\n' + x
                    open(f'{q}/{b}', 'w', encoding='utf-8', newline='\n').write(t)
        sp = importlib.util.spec_from_file_location('read_w1', H + '/kit/read_w1.py'); m = importlib.util.module_from_spec(sp); sp.loader.exec_module(m); S = range(1, NS + 1); o = io.StringIO()
        with contextlib.redirect_stdout(o): code = m.read(q, S)
        due, paid = m.load(q, S); both = due.keys() & paid.keys(); rat = lambda ks: div(math.fsum(due[k] for k in ks), math.fsum(paid[k] for k in ks)); P = {p: [k for k in both if p[0] <= k[1] <= p[1]] for p in TERMS}
        return ('★1% を超えた' in o.getvalue() or '決められない（' in o.getvalue()), {p: rat(k) for p, k in P.items()}, {p: [rat([x for x in k if x[0] == s]) for s in S] for p, k in P.items()}, code, o.getvalue()
    except Exception as e: return True, {}, {}, 2, repr(e)
    finally: shutil.rmtree(q, ignore_errors=True)
def split(x, y, more):   # 種の割れ：x が y より悪い（more＝多いほど悪い）種の数と、同じ種どうしの比の幅
    z = [div(p, q) for p, q in zip(x, y)]; return sum((p > q) if more else (p < q) for p, q in zip(x, y)), f'{med(z):.3f}〔{min(z):.2f}〜{max(z):.2f}〕'
NEP = lambda a, s, ys, n=None: tot(a, 'lu.m.earned', s, ys, n) - tot(a, 'lu.m.needPaid', s, ys, n); SV = one('bk.savings'); FAM = one('pf.famineK')
print('\n== 2 先頭に書く数（悪い側と、決めに使わない W2。開幕の幅のほかは終了の番号に入らない）')
if not BAD['m']: opening('m', SEEDS, False)
for a in 'bt':
    if not BAD[a]: opening(a, SEEDS)
if CANT:
    z = {d: [div(SV('t', s, d10(d)), SV('b', s, d10(d))) for s in SEEDS] for d in LATE}; v = [med(z[d]) for d in LATE]; c = sum(x >= 1.08 for x in v)
    print(f'  {"☆" if c < 5 else "・"} W2（決めに使わない・下見では外れた）：商人の貯蓄 直した木÷船だけ 1.08 倍以上の 10 年 {c} 個（元の線は 6 個のうち 5 個以上）・' + row(v, ds=LATE) + '｜' + '・'.join(f'{d} 幅 {min(z[d]):.2f}〜{max(z[d]):.2f}（1.08 以上 {sum(x >= 1.08 for x in z[d])}/{NS}）' for d in LATE) + '｜通っても効いた根拠にせず、外れても読み替えない')
    print('  走る前に決めた読み方（船だけの木より悪い種が 15 以上＝贅沢の直しが足した害・14 以下＝揺れと区別できない）')
    for nm, g, ys, n, more in (('日本の飢えの死 1835〜89 年（千人）', FAM, range(1835, 1890), '日本', True), ('イギリスの飢えの死 1850 年代（千人）', FAM, d10(1850), 'イギリス', True), ('商人の〈稼ぎ−必需〉1784〜1899 年の和（国の通貨のまま）', NEP, range(1784, 1900), None, False)):
        x = {a: [g(a, s, ys, n) for s in SEEDS] for a in ARMS}; k, w = split(x['t'], x['b'], more); km, wm = split(x['b'], x['m'], more); print(f'    {"☆ 贅沢の直しが足した害" if k >= 15 else "・ 揺れと区別できない"}：{nm} 悪い種 {k}/{NS}・直した木÷船だけ {w}｜{NS} 種の和 ' + '→'.join(f'{math.fsum(x[a]):.4g}' for a in ARMS) + f'（main→船だけ→直した木）｜船だけが main より悪い種 {km}/{NS}・{wm}')
if CANB:
    arms = 'bt' if CANT else 'b'
    for a in arms:
        for nm, g, n, more in (('世界の飢えの死', FAM, None, True), ('日本の飢えの死', FAM, '日本', True), ('世界の産出', one('wg.gdp'), None, False), ('清の産出', one('gd.gdp'), '清', False)):
            out = []
            for p, q in ((1784, 1834), (1835, 1889), (1840, 1869), (1890, 1949)): k, w = split(*([g(x, s, range(p, q + 1), n) for s in SEEDS] for x in (a, 'm')), more); out.append(f'{p}〜{q} 年 {w}・悪い種 {k}/{NS}')
            print(f'  {nm}：{NM[a]}÷main（同じ種どうしの中央〔幅〕） ' + '｜'.join(out))
        v = [R1(a, 'm', SV, d10(d)) for d in DEC]; print(f'  商人の貯蓄÷main .8 倍未満の 10 年：{NM[a]} {sum(not x >= .8 for x in v)} 個（旧の扱いなら{"鳴る" if sum(not x >= .8 for x in v) >= 2 else "鳴らない"}・2 個以上）・' + row(v))
    for m in (2, 3): print(f'  緩めた線（H3 は 1 か月分で切る）：返した後の貯蓄が食の {m} か月分に届かない州の商人 %　' + '｜'.join(f'{NM[a]} ' + row([low(a, d10(d), m=m) for d in DEC], '.2f') for a in 'm' + arms))
    for a in arms: v = [med(div(tot(a, 'sx.used', s, d10(d)), tot(a, 'sx.capT', s, d10(d))) for s in SEEDS) for d in DEC]; c = sum(not x >= .7 for x in v); print(f'  緩めた線（使った割合）：{NM[a]} 使った船の時間÷容量 0.70 未満の 10 年 {c} 個（旧の扱いなら{"鳴る" if c >= 2 else "鳴らない"}・2 個以上）・{row(v)}（main には列が無い）')
    hun = lambda a, ys: div(ALLS(a, 'fd.unmet', ys), ALLS(a, 'fd.popMonths', ys))
    for a in arms: v = [div(hun(a, d10(d)), hun('m', d10(d))) for d in DEC]; print(f'  届かなかった食（人×月あたり・20 種の和どうし）：{NM[a]}÷main ' + row(v) + f'｜1783〜1889 年 {div(hun(a, range(1783, 1890)), hun("m", range(1783, 1890))):.3f}・1890〜1949 年 {div(hun(a, range(1890, 1950)), hun("m", range(1890, 1950))):.3f}')
    print('  飢えの死の 3 つの表の和（国の年の表・州の表・階級の表。合わなければ畳み方か計器を疑う）：' + '・'.join(f'{NM[a]} ' + '／'.join(f'{x:.5g}' for x in FAM3[a]) for a in ('m' + arms)))
def decide(a):
    print(f'\n== {"3" if a == "b" else "4"} {DN[a]}（{NM[a]} {sha[a][:9]}）')
    for t in HIT[a].get('K1', [])[:]: print('  ★ K1：' + t)
    full(a)
    if not (CANB if a == 'b' else CANT): print('  － 走りの表がそろわない＝残りの線は読まない'); return
    T(a, 'K2', max(SEC[a]) > 280, '推定 ' + '→'.join(f'{NM[x]} {st.mean(SEC[x]):.1f}' for x in ('mb' if a == 'b' else 'mbt')) + f' 秒・仕事ごと {" ".join(f"{x:.1f}" for x in SEC[a])}（線 280 超）')
    x = max((mx(a, 'ck.' + k), k) for k in ('left', 'over')); T(a, 'K3', not x[0][0] <= 1e-9, f'海の残りのずれと容量の超えの最大 {x[0][0]:.2g}（{x[1]}・種 {x[0][1]}・{x[0][2]} 年・線 1e-9 超）')
    o, u = ALLS(a, 'sx.one', ALL), ALLS(a, 'sx.full', ALL); T(a, 'K4', not o <= 1e-9 * u, f'片方の国の船が残るのに通らなかった重さ {o:.3g}（通らなかった重さ {u:.3g}・線 1e-9 倍超）')
    x = mx(a, 'pg.drift'); b = pg(a, 'openBuilt') / pg(a, 'open'); T(a, 'K5', pg(a, 'over') > 0 or not x[0] <= 1e-9 or pg(a, 'freeBad') > 0 or not b >= .5, f'潜在量を超えた払い {pg(a, "over"):.0f} 件（線 1 件以上）・お金のずれの最大 {x[0]:.2g}（線 1e-9 超）・式と合わない払い {pg(a, "freeBad"):.0f} 件（線 1 件以上）・建つべき港のうち建った割合 {b:.3f}（線 0.5 未満）')
    fill = lambda s, ys: div(tot(a, 'sh.cap', s, ys), tot(a, 'sh.target', s, ys)); v = [med(fill(s, d10(d)) for s in SEEDS) for d in DEC]; c = sum(not x >= .7 for x in v); T(a, 'K7', c >= 2, f'船腹÷目標 0.7 未満の 10 年 {c} 個（線 2 個以上）・' + row(v))
    F = harm(a, SEEDS); L1 = [harm(a, [s for s in SEEDS if s != x]) for x in SEEDS]; HF = [harm(a, [str(s) for s in r]) for r in JOB.values()]
    for k, nm, lim in (('H1', '商人の破産の率', 1.25), ('H2', '商人の飢えの深さ（人×月あたり）', 1.35), ('H3', '返した後の貯蓄が食の 1 か月分に届かない州の商人 %', None)):
        q = F[k]; T(a, k, q[0], f'{nm}：' + (f'÷main 2 倍超の 10 年 {q[1]} 個（線 2 個以上）・1790〜1949 年の和 {q[2]:.3f} 倍（線 {lim} 超）・' if lim else f'1% 超の 10 年 {q[1]} 個（線 2 個以上）・') + row(q[3], '.2f' if lim else '.3f') + f'｜種の割れ：1 種を外した {NS} 通りで鳴る {sum(x[k][0] for x in L1)}・5 種ずつの 4 組で鳴る {sum(x[k][0] for x in HF)}')
    if a == 'b': return
    for col, nm, lo, hi in (('shipDue', 'W1 引いた額÷実の払い', .9, 1.1), ('shipCut', '線1 実際に細った額÷実の払い', .40, math.inf)):
        bad, v, s, code, txt = w1(col); k = nm.split(' ')[0]
        if bad: print(f'  － {nm}：決められない（{txt[:300]}）'); und(a, k, '片方の表にしか無い額が 1% を超えたか、読めない'); continue
        T(a, nm, any(not lo <= x <= hi for x in v.values()) or (col == 'shipDue' and code == 1), '・'.join(f'{p[0]}〜{p[1]} 年 {x:.4f}（種ごと {min(s[p]):.3f}〜{max(s[p]):.3f}・線の外の種 {sum(not lo <= y <= hi for y in s[p])}/{NS}）' for p, x in v.items()) + f'（線 {lo} 以上' + (f' {hi} 以下' if hi < 9 else '') + '・両方の期）'); print('\n'.join('      ' + l for l in txt.split('\n') if re.match(r'\d{4}〜\d{4}', l)))
    ys = range(1784, 1810); cut = [tot('b', 'lu.m.luxPaid', s, ys) - tot('t', 'lu.m.luxPaid', s, ys) for s in SEEDS]; due = [tot('t', 'lu.m.shipDue', s, ys) for s in SEEDS]; r = div(math.fsum(cut), math.fsum(due)); c = sum(x > 0 for x in cut)
    T(a, '線2 商人の贅沢の払いの減り÷引いた額', not (.14 <= r <= .42 and c >= 16), f'1784〜1809 年の {NS} 種の和 {r:.3f}（線 .14〜.42）・減った種 {c}/{NS}（線 16 以上）・種ごと ' + ' '.join(f'{div(x, y):.2f}' for x, y in zip(cut, due)))
    print('    （線 2 は種 141〜150 で .26 と見た後の線＝再現の確かめ）')
decide('b'); decide('t')
if CANB:
    arms = 'mbt' if CANT else 'mb'; print('\n== 5 並べる数（止めない）\n飢えの死の 10 年ごと（世界・20 種の和・千人）\n10 年\t' + '\t'.join(NM[a] for a in arms) + '\t最後÷最初')
    for d in (1780, *DEC): v = [ALLS(a, 'pf.famineK', d10(d) if d > 1780 else range(1783, 1790)) for a in arms]; print(f'{d}\t' + '\t'.join(f'{x:.4g}' for x in v) + f'\t{div(v[-1], v[0]):.3f}')
    for t, q, ix in (('国', CLS, 2), ('階級', CLS, 3)):
        for lo, hi in ((1783, 1889), (1890, 1949)):
            S = {a: C.Counter() for a in arms}
            for a in arms:
                for k, x in q[a].items():
                    if lo <= k[1] <= hi: S[a][k[ix]] += x
            print(f'飢えの死の{t}ごと {lo}〜{hi} 年（20 種の和・千人・{"→".join(NM[a] for a in arms)}・差の大きい順 15）：' + '・'.join(f'{n} ' + '→'.join(f'{S[a][n]:.4g}' for a in arms) for n in sorted(set().union(*S.values()), key=lambda n: -abs(S[arms[-1]][n] - S['m'][n]))[:15]))
    for who, lo, hi in (('日本', 1835, 1889), ('イギリス', 1850, 1859), ('清', 1840, 1869)):
        for nm, q in (('州', RGN), ('階級', CLS)):
            S = {a: C.Counter() for a in arms}
            for a in arms:
                for k, x in q[a].items():
                    if k[2] == who and lo <= k[1] <= hi: S[a][k[3]] += x
            print(f'{who} {lo}〜{hi} 年の飢えの死の{nm}ごと（同）：' + '・'.join(f'{n} ' + '→'.join(f'{S[a][n]:.4g}' for a in arms) for n in sorted(set().union(*S.values()), key=lambda n: -abs(S[arms[-1]][n] - S['m'][n]))[:12]))
print('\n必ず結びに残す：通っても言えるのは〈船の費用の 4 割以上で、贅沢の枠が実際に細った〉まで。稼ぎの動き・州ごとの割りのずれは測っていない。main は船をほぼただで使う側で、飢えの死 1.32 倍を採った後の木')
CODE = {a: 1 if HIT[a] else 2 if UND[a] else 0 for a in 'bt'}
for a in 'bt': print(f'## {DN[a]}：終了 {CODE[a]}（{("全部の線を通った", "当たった線 " + say(HIT[a]), "決められない")[CODE[a]]}' + (f'・読めない線 {say(UND[a])}' if UND[a] else '') + '）〈AI の推奨・確認待ち〉')
print('## 出す物：' + ('船の線に当たりが在る＝どちらも出さない・元を読む' if CODE['b'] == 1 else '船の線が決められない＝どちらも出さない。してよいのは欠けた仕事を同じ yml で回し直す事だけ' if CODE['b'] else '船の線と贅沢の直しの両方' if CODE['t'] == 0 else '船の線だけ。贅沢の直しは捨て、抜けを名簿に書く。別の狙いの量で出し直さない' if CODE['t'] == 1 else '船の線は通った。贅沢の直しは決められない＝欠けた仕事を同じ yml で回し直すだけ。線と式は変えない。回し直しても 2 なら捨てる') + '〈AI の推奨・確認待ち〉')
sys.stdout.flush(); os._exit({'ship': CODE['b'], 'lux': CODE['t'], None: 10 * CODE['b'] + CODE['t']}[ONLY])
