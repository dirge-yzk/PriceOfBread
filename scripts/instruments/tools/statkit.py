# (2176) 統計の道具：種ごとの値の表（seedtab）・基線の表（base）・2 組の比べ（cmp・記録）・稀な事の 1 行（rare）・自分の確かめ（selftest）。
# 設計：D:/PoB_work/spare_1205/root1221_statkit.md（版 2）。作者 2026-11-16 の決まり①のとおり、cmp と rare は記録の道具で、比べの結果で終了コードを変えない。
# 終了コード 1 は入力の整合（照合の不一致・事前登録の祖先の関係・タグと組の不一致）と selftest の不合格だけに使う。
# 使い方（python -I -X utf8）:
#   statkit.py seedtab <成績表> <読み手の出力のフォルダ か -> <種の起点> <タグ>     表を標準出力へ（A-4 の照合に 1 つでも合わなければ 1・表は出さない）
#   statkit.py base -o <基線の表の出力> -s <最小の変化の表の出力> [-n <表の頭に書く注>…] <基線の名> <半分の表> [<半分の表>]   （半分の表のタグ M・S11 は基線の名＋組へ付け替える）
#   statkit.py cmp [--repo <git の根>] <事前登録のコミット>:<道> <腕の成績表の道> <腕の半分の表…> -- <基線の半分の表…>
#   statkit.py rare <事象の名> <腕の半分の表…> -- <前の基線の半分の表…>
#   statkit.py pre <事前登録の道> <基線の生のフォルダ>                              腕の前の下見：止める線を基線に当てる
#   statkit.py pre [--repo <git の根>] <事前登録のコミット>:<道> <基線の生のフォルダ> -- <腕の成績表の道> <腕の生のフォルダ>   腕の後の判定（記録・破れても終了コードは 0）
#   statkit.py selftest                                                           既知の盤の値を当てる（外のファイルは measure.sh の入口だけ）
# pre が読む事前登録の行（タブ区切り・ほかの行は読まない）：止める線・量の名・表と列・母集団・悪い向き・線の値［・空でよい］
#   表と列＝<表> <集め方>(<列>)[/<集め方>(<列>)] [<条件>;<条件>…]（分子と分母で条件を変える時は 和(x)[year=1949]/和(x)[year=1913] と集め方の後ろの角括弧に書く）　集め方＝和・平均・中央・最大・最小・件数()　条件＝列=値・!=・>=・<=・>・<・〈列 在り〉（数の無い行を捨てる）
#   母集団＝9 国 か 全ての国（国の列が nation でない表は〈9 国:ownerNation〉の形）　悪い向き＝上（線より上なら破れ）・下・両（絶対値が線より上）　線の値＝数 か 0.9倍（基線の種の平均の倍・平均が正の時だけ）
#   空でよい＝行やファイルの無い種を 0 件と数える（書かなければ、1 種でも 0 件なら止まる）
#   例：止める線\t1850 年の産出\tnation 和(nominalGdpPerYear) year=1850\t全ての国\t下\t0.9倍
#   書けるのは 1 つの表の集計 1 つか 2 つの比まで。p を使う線・比の比・国ごとの比の中央・2 つの表をまたぐ量は、read_raw を通した線の台本で読む。
# 生の表を読む台本は read_raw を通す（python -I は台本のフォルダを探さないので、道を先に足す）：
#   sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'tools')); from statkit import read_raw
# 表（タブ区切り・UTF-8・LF）：タグ・種・値の名・値・出どころ。先頭が # の行は注。種が ALL の行は和だけの値（base の最小の変化の表には入れない）。
import sys, os, re, math, itertools, random, hashlib, subprocess, tempfile, shutil

ALPHA = 0.05      # 水準（統計の物差し）
POWER = 0.80      # 8 割で拾う（統計の物差し）
EPS_EQ = 1e-9


# ---------------------------------------------------------------- t の分布
def _betacf(a, b, x):
    tiny = 1e-300
    qab, qap, qam = a + b, a + 1.0, a - 1.0
    c, d = 1.0, 1.0 - qab * x / qap
    if abs(d) < tiny: d = tiny
    d = 1.0 / d; h = d
    for m in range(1, 400):
        m2 = 2 * m
        aa = m * (b - m) * x / ((qam + m2) * (a + m2))
        d = 1.0 + aa * d
        if abs(d) < tiny: d = tiny
        c = 1.0 + aa / c
        if abs(c) < tiny: c = tiny
        d = 1.0 / d; h *= d * c
        aa = -(a + m) * (qab + m) * x / ((a + m2) * (qap + m2))
        d = 1.0 + aa * d
        if abs(d) < tiny: d = tiny
        c = 1.0 + aa / c
        if abs(c) < tiny: c = tiny
        d = 1.0 / d; dl = d * c; h *= dl
        if abs(dl - 1.0) < 1e-15: break
    return h


def _ibeta(a, b, x):
    if x <= 0.0: return 0.0
    if x >= 1.0: return 1.0
    lb = math.lgamma(a + b) - math.lgamma(a) - math.lgamma(b) + a * math.log(x) + b * math.log(1.0 - x)
    if x < (a + 1.0) / (a + b + 2.0): return math.exp(lb) * _betacf(a, b, x) / a
    return 1.0 - math.exp(lb) * _betacf(b, a, 1.0 - x) / b


def t_cdf(t, df):
    x = df / (df + t * t)
    tail = 0.5 * _ibeta(df / 2.0, 0.5, x)      # 片側の裾
    return 1.0 - tail if t > 0 else tail


def t_upper(p, df):
    """上側の確率 p の点（t の上側 p 点）。二分法。"""
    lo, hi = 0.0, 1e4
    if p > 0.5: return -t_upper(1.0 - p, df)
    for _ in range(300):
        mid = (lo + hi) / 2.0
        if 1.0 - t_cdf(mid, df) > p: lo = mid
        else: hi = mid
    return (lo + hi) / 2.0


def mde(sd, n1, n2, alpha=ALPHA, two_sided=True):
    """見分けられる最小の変化＝(t の上側 α／2 点＋t の上側 20% 点)×標準偏差×√(1/n1＋1/n2)・自由度 n1＋n2−2。"""
    df = n1 + n2 - 2
    ta = t_upper(alpha / 2.0 if two_sided else alpha, df)
    return (ta + t_upper(1.0 - POWER, df)) * sd * math.sqrt(1.0 / n1 + 1.0 / n2)


def zero_upper(n):
    """0 件のときの片側 95% の上限 1−0.05^(1/n)。"""
    return 1.0 - ALPHA ** (1.0 / n)


def rare_min(n_total=20, alpha=ALPHA):
    """10 種対 10 種の並べ替えで、0 でない種が全て片方の組に寄った時の片側 p（m 個＝C(20−m,10−m)÷C(20,10)）が水準を下回る最小の m。"""
    h = n_total // 2
    for m in range(1, h + 1):
        if math.comb(n_total - m, h - m) / math.comb(n_total, h) < alpha: return m
    return h


# ---------------------------------------------------------------- 並べ替えの比べ
def perm_p(a, b, tail, rng_seed=1221, a_level=ALPHA):
    """腕 a と基線 b の平均の差（a−b）の並べ替え p。tail＝'up'（a が大きい側）・'down'・'two'。
    10 種対 10 種は全数の数え上げ（乱数を使わない）・それ以外は乱数の並べ替え（回数は水準から導く・種は固定）。"""
    n1, n2 = len(a), len(b)
    pool = list(a) + list(b); tot = sum(pool); n = n1 + n2
    obs = sum(a) / n1 - sum(b) / n2
    scale = max(1.0, max(abs(x) for x in pool))
    tol = EPS_EQ * scale

    def diff_of(sum_a):
        return sum_a / n1 - (tot - sum_a) / n2

    def hit(d):
        if tail == 'up': return d >= obs - tol
        if tail == 'down': return d <= obs + tol
        return abs(d) >= abs(obs) - tol

    cnt = 0
    if n1 == 10 and n2 == 10 or (n <= 12 and n1 <= 6):
        total = 0
        for c in itertools.combinations(range(n), n1):
            total += 1
            if hit(diff_of(sum(pool[i] for i in c))): cnt += 1
        return cnt / total, total, 'exact'
    iters = int(100 * (1 - a_level) / a_level) + 1
    rng = random.Random(rng_seed)
    idx = list(range(n)); cnt = 0
    for _ in range(iters):
        rng.shuffle(idx)
        if hit(diff_of(sum(pool[i] for i in idx[:n1]))): cnt += 1
    return (cnt + 1) / (iters + 1), iters, 'random'


def mean_sd(v):
    n = len(v); m = sum(v) / n
    sd = math.sqrt(sum((x - m) ** 2 for x in v) / (n - 1)) if n > 1 else 0.0
    return m, sd


def pooled_t(a, b):
    n1, n2 = len(a), len(b)
    m1, s1 = mean_sd(a); m2, s2 = mean_sd(b)
    sp2 = ((n1 - 1) * s1 * s1 + (n2 - 1) * s2 * s2) / (n1 + n2 - 2)
    sp = math.sqrt(sp2)
    t = (m1 - m2) / (sp * math.sqrt(1.0 / n1 + 1.0 / n2)) if sp > 0 else 0.0
    return t, sp


# ---------------------------------------------------------------- 表の読み書き
class CheckError(Exception):
    pass


def read_table(path):
    rows = []
    with open(path, 'rb') as f:
        for ln in f.read().decode('utf-8').split('\n'):
            ln = ln.rstrip('\r')
            if not ln or ln.startswith('#'): continue
            p = ln.split('\t')
            if len(p) < 5: raise CheckError('表の列が 5 つに足りない: %s: %s' % (path, ln[:60]))
            rows.append(p)
    return rows


def table_values(rows):
    """{タグ: {値の名: {種(int): float}}}（種が ALL の行は {値の名: {'ALL': float}}）。"""
    out = {}
    for tag, seed, name, val, _src in rows:
        out.setdefault(tag, {}).setdefault(name, {})[int(seed) if seed != 'ALL' else 'ALL'] = float(val)
    return out


# ---------------------------------------------------------------- 生の表の読み口
def to_num(x):
    """有限の数だけを返す。空・文字・nan・inf は None。"""
    try: v = float(x)
    except ValueError: return None
    return v if math.isfinite(v) else None


OPS = {'>=': lambda a, b: a >= b, '<=': lambda a, b: a <= b, '>': lambda a, b: a > b, '<': lambda a, b: a < b}


def read_raw(path, key, num=(), text=(), where=(), need=None, empty_ok=False, log=None):
    """計器の生の表（1 行目が列の名・タブ区切り）を読み、行の辞書のリストを返す（num の列は有限の float・text と key の列は文字）。
    where＝(列, 演算子, 値) の並び（=・!=・>=・<=・>・<・in〔値は集合〕・在り〔数の無い行を捨てる〕）。上から順に当て、捨てた行の数を条件ごとに log へ書く（既定は標準エラー）。
    key＝行を 1 つに決める列（省けない。鍵の無い表は None と書く＝重なりは見ない）。need＝引けなければならない鍵（組）の集まり。どちらも渡さなければ、確かめていない事を log の行に出す。
    次は数と例を出して CheckError：無い列・見出しの重なり・列の数の合わない行・同じ鍵の重なり・引けない鍵・非数・対象 0 件（empty_ok の時だけ通す）。"""
    base = os.path.basename(path)

    def stop(what, n, ex): raise CheckError('%s：%s %d 件（例 %s）' % (base, what, n, '・'.join(str(x) for x in ex[:3])))
    if not os.path.isfile(path): raise CheckError('%s：ファイルが無い（%s）' % (base, path))
    num, text, key = list(num), list(text), list(key or ())
    n_all = 0; drop = [0] * len(where); out = []; seen = set(); ragged, dups, nans = [], [], []
    with open(path, encoding='utf-8-sig', newline='\n') as f:
        head = f.readline().rstrip('\r\n').split('\t')
        if head == ['']: raise CheckError('%s：見出しの行が無い（空のファイル）' % base)
        twice = sorted({h for h in head if head.count(h) > 1})
        if twice: stop('見出しの名の重なり', len(twice), twice)
        at = {h: i for i, h in enumerate(head)}
        gone = [c for c in dict.fromkeys(num + text + key + [w[0] for w in where]) if c not in at]
        if gone: stop('無い列', len(gone), gone)
        conds = []
        for c, op, v in where:
            if op in OPS:
                w = to_num(v)
                if w is None: raise CheckError('%s：条件 %s%s%s の値が数でない' % (base, c, op, v))
                conds.append((at[c], op, w))
            elif op in ('=', '!='): conds.append((at[c], op, (str(v), to_num(v))))
            elif op in ('in', '在り'): conds.append((at[c], op, v))
            else: raise CheckError('%s：知らない条件 %s' % (base, op))
        keep_num = [(c, at[c]) for c in num]; keep_text = [(c, at[c]) for c in dict.fromkeys(text + key) if c not in num]; kat = [at[c] for c in key]
        for ln_no, ln in enumerate(f, 2):
            p = ln.rstrip('\r\n').split('\t'); n_all += 1
            if len(p) != len(head): ragged.append('%d 行目は %d 列・見出しは %d 列' % (ln_no, len(p), len(head))); continue
            ok = True
            for i, (j, op, v) in enumerate(conds):
                x = p[j]
                if op == '=' or op == '!=':
                    same = x == v[0] or (v[1] is not None and to_num(x) == v[1])
                    ok = same if op == '=' else not same
                elif op == 'in': ok = x in v
                elif op == '在り': ok = to_num(x) is not None
                else:
                    n = to_num(x)
                    if n is None: nans.append('%d 行目の %s=%s（条件の列）' % (ln_no, head[j], x or '空')); ok = False; break
                    ok = OPS[op](n, v)
                if not ok: drop[i] += 1; break
            if not ok: continue
            k = tuple(p[j] for j in kat)
            if key:
                if k in seen: dups.append(k)
                seen.add(k)
            r = {c: p[j] for c, j in keep_text}
            for c, j in keep_num:
                r[c] = to_num(p[j])
                if r[c] is None: nans.append('%d 行目の %s=%s' % (ln_no, c, p[j] or '空'))
            out.append(r)
    line = '%s：行 %d・使う %d・捨てた %d' % (base, n_all, len(out), sum(drop))
    if where: line += '（' + '・'.join('%s %s %s で %d' % (w[0], w[1], ('%d 個の名' % len(w[2])) if w[1] == 'in' else w[2], d) for w, d in zip(where, drop)) + '）'
    if not key: line += '・鍵なし＝行の重なりは未確認'
    elif need is None: line += '・引けるべき鍵は未確認'
    if log is None: print(line, file=sys.stderr)
    else: log.append((line, n_all, len(out), drop))
    if ragged: stop('列の数の合わない行', len(ragged), ragged)
    if dups: stop('同じ鍵 %s の重なり' % '×'.join(key), len(dups), dups)
    if nans: stop('非数', len(nans), nans)
    if need is not None:
        if not key: raise CheckError('%s：need には key が要る' % base)
        lost = sorted(k for k in {n if isinstance(n, tuple) else (n,) for n in need} if k not in seen)
        if lost: stop('引けない鍵 %s' % '×'.join(key), len(lost), lost)
    if not out and not empty_ok: raise CheckError('%s：対象 0 件（表の行 %d・捨てた %d）' % (base, n_all, sum(drop)))
    return out


# ---------------------------------------------------------------- pre（止める線の下見と判定）
NINE = ('清', 'ロシア', 'オスマン', 'フランス', 'イギリス', 'プロイセン', 'オーストリア', '日本', 'アメリカ')   # batch.sh の計器の国の既定と同じ
AGG = {'和': sum, '平均': lambda v: sum(v) / len(v), '最大': max, '最小': min,
       '中央': lambda v: (sorted(v)[(len(v) - 1) // 2] + sorted(v)[len(v) // 2]) / 2.0}


def _conds(text, odd):
    """〈条件;条件…〉を read_raw の where へ。読めない物は odd に積む。"""
    where = []
    for c in [x.strip() for x in (text or '').split(';') if x.strip()]:
        mm = re.match(r'^([^=!<>]+?)\s*(>=|<=|!=|=|>|<)\s*(.+)$', c)
        if mm: where.append(mm.groups())
        elif c.endswith(' 在り'): where.append((c[:-3].strip(), '在り', ''))
        else: odd.append(c)
    return where


def parse_stops(body):
    """事前登録の文から止める線の行を読む。返り値：[(名, 表, [(集め方, 列, 条件)…], 9 国か, 国の列, 向き, 線の値の字, 空でよいか)], 誤り[文], 読まなかった行[文]"""
    stops, bad, skipped = [], [], []
    agg = r'(\S+?)\(([^()]*)\)(?:\[([^\[\]]*)\])?'
    for ln in body.split('\n'):
        ln = ln.rstrip('\r')
        if not ln.startswith('止める線\t'):
            if re.match(r'^[\W\d_]*止める線', ln):     # 行頭の空白・箇条書きの印・空白で区切った行を黙って飛ばさない
                if re.search(r'(?:和|平均|中央|最大|最小|件数)\(', ln): bad.append('行頭が〈止める線〉とタブでない「%s」' % ln.strip()[:60])
                else: skipped.append(ln.strip()[:40])
            continue
        p = [x.strip() for x in ln.split('\t')]
        nm = p[1] if len(p) > 1 else ''
        if len(p) not in (6, 7) or (len(p) == 7 and p[6] not in ('', '空でよい')):
            bad.append('%s：行は〈止める線・量の名・表と列・母集団・悪い向き・線の値［・空でよい］〉のタブ区切り（今 %d 列）＝線の値が無い時も読まない' % (nm or ln[:40], len(p))); continue
        m = re.match(r'^(\S+?)(?:_s)?\s+' + agg + '(?:/' + agg + r')?(?:\s+(\S.*))?$', p[2])
        if not m: bad.append('%s：表と列の形が読めない「%s」' % (nm, p[2])); continue
        odd = []; both = _conds(m.group(8), odd)
        parts = [(m.group(i), m.group(i + 1).strip(), both + _conds(m.group(i + 2), odd)) for i in (2, 5) if m.group(i)]
        odd += [a for a, c, _w in parts if (a not in AGG and a != '件数') or (a == '件数') != (c == '')]
        if odd: bad.append('%s：読めない集め方か条件 %s' % (nm, '・'.join(odd))); continue
        mp = re.match(r'^(9 ?国|全ての国)(?::(\S+))?$', p[3])
        if not mp: bad.append('%s：母集団は〈9 国〉か〈全ての国〉（今「%s」）' % (nm, p[3])); continue
        if p[4] not in ('上', '下', '両'): bad.append('%s：悪い向きは 上・下・両（今「%s」）' % (nm, p[4])); continue
        if to_num(p[5][:-1] if p[5].endswith('倍') else p[5]) is None: bad.append('%s：判定できない＝線の値が数でない「%s」' % (nm, p[5])); continue
        stops.append((nm, m.group(1), parts, mp.group(1) != '全ての国', mp.group(2) or 'nation', p[4], p[5], len(p) == 7 and p[6] == '空でよい'))
    if not stops and not bad: bad.append('止める線の行が 0 本（行頭は〈止める線〉とタブ）')
    return stops, bad, skipped


def folder_seeds(folder):
    """生のフォルダの {表: 種の集まり} と、全ての表の種の和。"""
    by = {}
    for f in (os.listdir(folder) if os.path.isdir(folder) else []):
        m = re.match(r'^(.+)_s(\d+)\.tsv$', f)
        if m: by.setdefault(m.group(1), set()).add(int(m.group(2)))
    return by, set().union(*by.values())


def _ranges(seeds):
    v = sorted(seeds)
    return '%d..%d（%d 種）' % (v[0], v[-1], len(v)) if v else '無し'


def lead_shape(path, ncol):
    """表の形（条件を当てる前）。返り値：(四半期 0 の行, 四半期 1 の行, 四半期 1 から後は国×四半期に 1 行だけの表か)。"""
    cnt = {}
    with open(path, encoding='utf-8-sig', newline='\n') as f:
        head = f.readline().rstrip('\r\n').split('\t'); qi = head.index('quarter'); ni = head.index(ncol) if ncol in head else None
        for ln in f:
            p = ln.rstrip('\r\n').split('\t'); k = (to_num(p[qi]), p[ni] if ni is not None else ''); cnt[k] = cnt.get(k, 0) + 1
    q0, q1 = ({n for q, n in cnt if q == w} for w in (0, 1))
    one = 2 * len(q0 & q1) > len(q0) and all(c == 1 for (q, _n), c in cnt.items() if q != 0)
    return sum(c for (q, _n), c in cnt.items() if q == 0), sum(c for (q, _n), c in cnt.items() if q == 1), one


def stop_values(folder, st, is_arm=False):
    """止める線 1 本の種ごとの値。返り値：({種: 値}, 行の内訳の文, [印])。〈空でよい〉の線だけ、行の無い種とファイルの無い種を 0 と数え、その種を文に出す。"""
    _nm, table, parts, nine, ncol, _d, _l, empty_ok = st
    by, seeds = folder_seeds(folder); mine = by.get(table, set()); lost = sorted(seeds - mine)
    if not mine and not (is_arm and empty_ok): raise CheckError('表 %s_s<種>.tsv が 1 つも無い（%s）' % (table, folder))
    if lost and not empty_ok: raise CheckError('表 %s の無い種 %d 件（例 %s）' % (table, len(lost), lost[:3]))
    path = lambda s: os.path.join(folder, '%s_s%d.tsv' % (table, s))
    head = []
    if mine:
        with open(path(min(mine)), encoding='utf-8-sig') as f: head = f.readline().rstrip('\r\n').split('\t')
    has = ncol in head; hasq = 'quarter' in head
    reads = []     # 条件の同じ集計は 1 回で読む
    for _a, _c, w in parts:
        if w not in reads: reads.append(w)
    tally = [[0, 0, 0] for _ in reads]; off = [0] * len(reads); vals, undef, none, inn, outn, nats, shape = {}, [], [], 0, 0, [set(), set()], None
    for s in sorted(seeds):
        got_rows = []
        for i, w in enumerate(reads):
            rows, log = [], []
            if s in mine:
                rows = read_raw(path(s), None, num=list(dict.fromkeys([c for _a, c, x in parts if c and x == w] + (['quarter'] if hasq else []))), text=[ncol] if has or nine or ncol != 'nation' else [],
                                where=w + ([(ncol, 'in', NINE)] if nine else []), empty_ok=True, log=log)
                _t, n_all, used, drop = log[0]
                for j, x in enumerate((n_all, used, sum(drop))): tally[i][j] += x
                if nine: off[i] += drop[-1]
            for r in rows if has else ():
                o = 0 if r[ncol] in NINE else 1
                nats[o].add(r[ncol]); inn += 1 - o; outn += o
            if hasq:
                d0 = {}
                for r in rows:
                    if r['quarter'] == 0: k = r[ncol] if has else ''; d0[k] = d0.get(k, 0) + 1
                if d0 and shape is None: shape = lead_shape(path(s), ncol)
                if d0 and shape[2] and max(d0.values()) > 1:
                    k = max(d0, key=d0.get); raise CheckError('四半期 0 だけ同じ国の行が重なる（種 %d の %s は %d 行・後の四半期は 1 行ずつ）＝助走の行を重ねて数える。quarter>=1 を足すか、1 行に決まる条件を足す' % (s, k or '行', d0[k]))
            got_rows.append(rows)
        if any(not r for r in got_rows): none.append(s)
        got = []
        for a, c, w in parts:
            rows = got_rows[reads.index(w)]; v = [r[c] for r in rows] if c else rows
            got.append(float(len(v)) if a == '件数' else AGG[a](v) if v or a == '和' else None)
        v = got[0] if len(got) == 1 else (got[0] / got[1] if None not in got and got[1] != 0 else None)
        if v is None or not math.isfinite(v): undef.append(s)
        else: vals[s] = float(v)
    note = '／'.join(('' if len(reads) == 1 else ('分子の' if i == 0 else '分母の')) + '表の行 %d・使う %d・捨てた %d' % tuple(t) for i, t in enumerate(tally))
    if has: note += '（9 国の内 %d 国 %d 行・外 %d 国 %d 行）' % (len(nats[0]), inn, len(nats[1]), outn)
    if none and not empty_ok:
        i = next((i for i, t in enumerate(tally) if t[1] == 0), None)
        if i is not None: raise CheckError('対象 0 件（表の行 %d・母集団 %s）' % (tally[i][0], '9 国＝条件に合う行は 9 国の外に %d 行' % off[i] if nine else '全ての国'))
        raise CheckError('対象 0 件の種 %d/%d（種 %s・%s）＝0 と読まない。0 件が正しいなら〈空でよい〉を書く' % (len(none), len(seeds), ','.join(map(str, none)), note))
    if undef: raise CheckError('値が非数の種 %d/%d（例 種 %s・%s）' % (len(undef), len(seeds), undef[:3], note))
    if none: note += '・0 件と数えた種 %s' % ','.join(map(str, none)) + ('（うちファイルの無い種 %s）' % ','.join(map(str, lost)) if lost else '')
    marks = ['全ての国と書いたが 9 国の外の行が 0'] if has and not nine and outn == 0 else []
    if mine and not has: marks.append('国の列 %s が無い＝母集団は確かめていない' % ncol)
    if shape and shape[0] > 1.5 * shape[1] > 0: marks.append('四半期 0 の行 %d が四半期 1 の %d より多い＝助走の行を重ねて数えていないか' % shape[:2])
    return vals, note, marks


def run_pre(body, base_dir, arm_dir=None, card=None):
    """card＝腕の成績表の文（腕の後の判定で要る）。返り値：(行, 誤りの数)。誤り＝止める線が当てられない物（線の値が無い・対象 0 件・非数）。破れは誤りに数えない。"""
    stops, bad, skipped = parse_stops(body)
    if arm_dir is not None:
        if os.path.realpath(arm_dir) == os.path.realpath(base_dir): raise CheckError('基線の生と腕の生が同じフォルダ: ' + arm_dir)
        sb, sa = folder_seeds(base_dir)[1], folder_seeds(arm_dir)[1]; sc = card_seeds(card)
        if not sb == sa == set(sc): raise CheckError('種の集まりが合わない＝基線の生 %s・腕の生 %s・腕の成績表 %s' % (_ranges(sb), _ranges(sa), _ranges(sc)))
    out = ['# 判定できない：' + b for b in bad]; n_bad = len(bad)
    if skipped: out.append('# 〈止める線〉で始まるが読まなかった行 %d 本（例 %s）' % (len(skipped), ' ｜ '.join(skipped[:3])))
    a = ALPHA / max(1, len(stops))
    if stops: out.append('# 止める線 %d 本・1 本の水準 %.5f（0.05÷本数）・最小の変化は基線と同じ数の種どうしを比べる時・線と比べるのは種の平均（記録の道具＝採否を決めない）' % (len(stops), a))

    def broke(d, m, line): return m > line if d == '上' else m < line if d == '下' else abs(m) > line
    for st in stops:
        nm, d, ltxt = st[0], st[5], st[6]
        try:
            base, note, mark = stop_values(base_dir, st)
            v = [base[s] for s in sorted(base)]; m, sd = mean_sd(v); n = len(v)
            if ltxt.endswith('倍'):
                if m <= 0: raise CheckError('基線の平均が %.6g なので〈%s〉の線を作れない＝線を数で書く' % (m, ltxt))
                line = float(ltxt[:-1]) * m
            else: line = float(ltxt)
            if d == '両' and line < 0: raise CheckError('向きが〈両〉の線は絶対値と比べるので、負の線 %s は当てられない' % ltxt)
            arm = None
            if arm_dir is not None: arm, anote, _o = stop_values(arm_dir, st, True)
        except CheckError as e:
            out.append('%s\t判定できない：%s' % (nm, e)); n_bad += 1; continue
        nz = sum(1 for x in v if x != 0)
        if broke(d, m, line): mark.insert(0, '基線で既に破れている')
        if nz == 0: mark.append('常に 0')
        elif max(v) == min(v): mark.append('一定')
        rare = n >= 4 and 0 < nz < rare_min(n + n % 2)
        if rare: mark.append('稀な事（0 でない種 %d/%d）＝rare で読む' % (nz, n))
        dm = mde(sd, n, n, alpha=a, two_sided=d == '両') if n >= 2 and max(v) != min(v) and not rare else None
        if dm is not None:
            gap = min(abs(line - m), abs(-line - m)) if d == '両' else abs(line - m)
            if gap < dm: mark.append('線までの隔たり %.4g が最小の変化より小さい＝揺れと区別できない' % gap)
        if n < 2: mark.append('種が 1 本＝最小の変化が出せない')
        out.append('%s\t悪い向き=%s\t線 %.6g（%s）\t基線の平均 %.6g・標準偏差 %.4g\t最小の変化 %s\t印：%s' % (nm, d, line, ltxt, m, sd, '-' if dm is None else '%.4g（平均の %s）' % (dm, '%.3g 倍' % (dm / abs(m)) if m else '-'), '・'.join(mark) or 'なし'))
        out.append('  基線の種ごと\t' + ' '.join('%d:%.6g' % (s, base[s]) for s in sorted(base)) + '\t' + note)
        if arm is not None:
            w = [arm[s] for s in sorted(arm)]; ma = sum(w) / len(w)
            if nz and w == v: anote += '・印：腕と基線の値が全ての種で同じ＝腕の生を取り違えていないか'
            out.append('  腕の種ごと\t' + ' '.join('%d:%.6g' % (s, arm[s]) for s in sorted(arm)) + '\t' + anote)
            out.append('  判定\t腕の平均 %.6g・基線との差 %.6g\t線を越えた種 %d/%d\t%s' % (ma, ma - m, sum(1 for x in w if broke(d, x, line)), len(w), '破れ' if broke(d, ma, line) else '線の内'))
    return out, n_bad


# ---------------------------------------------------------------- seedtab
def _read(path):
    with open(path, 'rb') as f:
        return f.read().decode('utf-8')


def _kn(text, pat):
    m = re.search(pat, text, re.M)
    if not m: raise CheckError('成績表に行が無い: ' + pat)
    return int(m.group(1)), int(m.group(2))


def card_seeds(card_text):
    m = re.search(r'seeds (\d+)\.\.(\d+)', (card_text or '').split('\n', 1)[0])
    if not m: raise CheckError('成績表の先頭行に seeds a..b が無い')
    return list(range(int(m.group(1)), int(m.group(2)) + 1))


def parse_card(card_text, cost_text):
    """成績表と .cost から種ごとの値と和の値を読む。返り値：(seed0, seeds, vals{name:{seed:val}}, sums{name:val}, facts)"""
    seeds = card_seeds(card_text); s0, s1 = seeds[0], seeds[-1]
    brk_k, brk_n = _kn(card_text, r'^破綻（未完走）: (\d+)/(\d+)')
    hk, hn = _kn(card_text, r'^ハーネス不合格を含む試合: (\d+)/(\d+)')
    fail = set()
    lines = card_text.split('\n')
    i0 = next((i for i, l in enumerate(lines) if l.startswith('ハーネスの内訳')), None)
    if i0 is not None:
        for l in lines[i0 + 1:]:
            if not l.strip(): break
            if l.strip().startswith('× '):
                for s in re.findall(r'seed(\d+)=', l): fail.add(int(s))
    for l in lines:
        mm = re.match(r'^\s*└ seed=(\d+):', l)
        if mm: fail.add(int(mm.group(1)))
    vals = {'harness_fail': {s: (1.0 if s in fail else 0.0) for s in seeds}}
    # .cost：忠実度の種ごとの値・揺れ・推定
    ex, ne = {}, {}
    for mm in re.finditer(r'^\s*seed(\d+)\texact (\S+)\tnear (\S+)\s*$', cost_text, re.M):
        s = int(mm.group(1))
        ex[s] = float(mm.group(2)); ne[s] = float(mm.group(3))     # NaN は float('nan')
    vals['exact'] = ex; vals['near'] = ne
    mm = re.search(r'^揺れ: (\d+)種の平均 exact (\S+?)（.*?near (\S+?)（', cost_text, re.M)
    if not mm: raise CheckError('.cost に〈揺れ:〉の行が無い')
    sway = (int(mm.group(1)), float(mm.group(2)), float(mm.group(3)))
    ce = re.search(r'^推定の計算量（1試合）: ([\d.]+) 秒', cost_text, re.M)
    sums = {'breakdown_k': float(brk_k), 'breakdown_n': float(brk_n)}
    if ce: sums['cost_est_seconds'] = float(ce.group(1))
    facts = {'harness_k': hk, 'harness_n': hn, 's0': s0, 's1': s1, 'sway': sway, 'card_lines': len([l for l in card_text.encode('utf-8').split(b'\n') if b'SOURCE-HASH' not in l])}
    return s0, seeds, vals, sums, facts


# 読み手の出力のファイルと、それを書く段の名（stages.txt の行頭）。stop906.txt は stop1330 の段が書く。
STAGE_OF = {'wars.txt': 'wars', 'warcount.txt': 'warcount', 'natcount.txt': 'natcount', 'hol_v4.txt': 'hol',
            'popjump.txt': 'popjump', 'gdp_zero10.txt': 'gdpz', 'stop906.txt': 'stop1330'}


def stage_rcs(rd):
    """読み手の出力の stages.txt から {段の名: rc の文字}。無ければ空（古い出力は段の確かめをしない）。"""
    p = os.path.join(rd, 'stages.txt')
    out = {}
    if os.path.isfile(p):
        for ln in _read(p).split('\n'):
            mm = re.match(r'^(\S+) rc=(\S+)', ln)
            if mm: out[mm.group(1)] = mm.group(2)
    return out


def parse_reader(rd, seeds):
    """読み手の出力のフォルダから種ごとの値を読む。欠けたファイルは missing に積む。返り値：(vals, sums, checks[(名, 合うか, 文)], missing)
    段が落ちた（stages.txt の rc が 0 でない・ファイルに Traceback）ファイルと、和の行の無いファイルは読まない＝名を missing に出して値を外す（0 の 209）。"""
    vals, sums, checks, missing = {}, {}, [], []
    rcs = stage_rcs(rd)

    def get(name):
        p = os.path.join(rd, name)
        if not os.path.isfile(p): missing.append(name); return None
        st = STAGE_OF.get(name)
        if st is not None and rcs.get(st, '0') != '0':
            missing.append('%s（段 %s の rc=%s）' % (name, st, rcs[st])); return None
        txt = _read(p)
        if 'Traceback (most recent call last)' in txt:
            missing.append('%s（Traceback）' % name); return None
        return txt

    wt = get('wars.txt'); wc = get('warcount.txt')
    if wt is not None:
        w = {int(a): float(b) for a, b in re.findall(r'^seed (\d+) wars=(\d+)', wt, re.M)}
        keep = True
        mm = re.search(r'^TOTAL .*?wars=(\d+)', wt, re.M)
        if mm: checks.append(('6 戦争の数の和＝wars.txt の TOTAL', int(sum(w.values())) == int(mm.group(1)), '%d / %s' % (sum(w.values()), mm.group(1))))
        else: missing.append('wars.txt の TOTAL の行'); keep = False
        if wc is not None:
            mm = re.search(r'\[腕\].*?W1 戦争の行 (\d+)', wc, re.S)
            if mm: checks.append(('5 戦争の数の和＝warcount の W1（腕）', int(sum(w.values())) == int(mm.group(1)), '%d / %s' % (sum(w.values()), mm.group(1))))
            else: missing.append('warcount.txt の [腕] W1'); keep = False
        if keep: vals['wars'] = w
    sx = get('stop906.txt')
    if sx is not None:
        mm = re.search(r'英の国債の不履行（累計の最大）種ごと \[(.*?)\]・不履行のあった種 (\d+)/(\d+)', sx)
        if mm:
            lst = [float(x) for x in mm.group(1).split(',')]
            vals['uk_default'] = {s: lst[i] for i, s in enumerate(seeds[:len(lst)])}
            checks.append(('8 英の国債の不履行が 0 でない種の数＝stop906 の〈不履行のあった種〉', sum(1 for x in lst if x != 0) == int(mm.group(2)) and len(lst) == int(mm.group(3)), '%d / %s' % (sum(1 for x in lst if x != 0), mm.group(2))))
        else: missing.append('stop906.txt の不履行の行')
    nt = get('natcount.txt')
    if nt is not None:
        d = {}; ssum = None
        for l in nt.split('\n'):
            p = l.split('\t')
            if len(p) >= 5 and p[0].isdigit(): d[int(p[0])] = float(p[4])
            elif len(p) >= 5 and p[0] == 'SUM': ssum = float(p[4])
        if ssum is None: missing.append('natcount.txt の SUM の行')
        else: vals['nation_default'] = d
        if ssum is not None: checks.append(('7 国債の不履行の国の和＝natcount の SUM の defaults_arm', abs(sum(d.values()) - ssum) < 1e-9, '%g / %g' % (sum(d.values()), ssum)))
    hl = get('hol_v4.txt')
    if hl is not None:
        cnt = {s: 0.0 for s in seeds}
        for mm in re.finditer(r'^\s*\[[^\]\n]*・1/10\] s(\d+) ', hl, re.M):
            s = int(mm.group(1))
            if s in cnt: cnt[s] += 1
        mm = re.search(r'^## ピークの1/10 未満: (\d+) 件', hl, re.M)
        if not mm: missing.append('hol_v4.txt の〈ピークの1/10 未満: n 件〉の行')
        else: vals['hollow_1_10'] = cnt
        if mm: checks.append(('9 空洞化の件の和＝hol_v4 の〈ピークの1/10 未満: n 件〉', int(sum(cnt.values())) == int(mm.group(1)), '%d / %s' % (sum(cnt.values()), mm.group(1))))
    pj = get('popjump.txt')
    if pj is not None:
        cnt = {s: 0.0 for s in seeds}; inb = False; hdr = None
        for l in pj.split('\n'):
            if l.startswith('B\t'):
                inb = True; mm = re.search(r'行 (\d+)', l); hdr = int(mm.group(1)) if mm else None; continue
            if re.match(r'^\S', l): inb = False
            if inb:
                mm = re.match(r'^\s+行\t種 (\d+)\t', l)
                if mm and int(mm.group(1)) in cnt: cnt[int(mm.group(1))] += 1
        if hdr is None: missing.append('popjump.txt の B の見出しの〈行 n〉')
        else: vals['pop_jump_rows'] = cnt
        if hdr is not None: checks.append(('10 人口の跳びの行の和＝popjump の B の見出しの〈行 n〉', int(sum(cnt.values())) == hdr, '%d / %d' % (sum(cnt.values()), hdr)))
    gz = get('gdp_zero10.txt')
    if gz is not None:
        mm = re.search(r'区間 (\d+)・国×四半期 (\d+)', gz)
        if mm: sums['gdp_zero_spans'] = float(mm.group(1)); sums['gdp_zero_nation_quarters'] = float(mm.group(2))
    return vals, sums, checks, missing


def build_seedtab(card_path, reader_dir, seed0_arg, tag, card_text=None, cost_text=None):
    """表の行（文字列のリスト）を返す。照合が 1 つでも合わなければ CheckError（緩めない）。"""
    card_text = _read(card_path) if card_text is None else card_text
    if cost_text is None:
        cp = card_path + '.cost'
        cost_text = _read(cp) if os.path.isfile(cp) else ''
    s0, seeds, vals, sums, facts = parse_card(card_text, cost_text)
    bad, notes, cards = [], [], os.path.basename(card_path)
    # 成績表との照合 1〜4
    if s0 != int(seed0_arg): bad.append('1 成績表の先頭行の seeds の起点 %d と引数の種の起点 %s が違う' % (s0, seed0_arg))
    hset = sum(1 for s in seeds if vals['harness_fail'][s] > 0)
    if hset != facts['harness_k']: bad.append('3 種ごとのハーネス不合格の和 %d と成績表の〈ハーネス不合格を含む試合〉の k %d が違う' % (hset, facts['harness_k']))
    if facts['harness_n'] != len(seeds): bad.append('3 ハーネスの分母 %d と種の数 %d が違う' % (facts['harness_n'], len(seeds)))
    n_sway, em, nm = facts['sway']
    exv = [v for s, v in sorted(vals['exact'].items()) if not math.isnan(v)]
    nev = [v for s, v in sorted(vals['near'].items()) if not math.isnan(v)]
    if len(exv) != n_sway or len(nev) != n_sway: bad.append('4 NaN を外した種の数 exact %d・near %d が〈揺れ:〉の N %d と違う' % (len(exv), len(nev), n_sway))
    elif n_sway > 0:
        if abs(sum(exv) / n_sway - em) > 0.1 + 1e-9: bad.append('4 exact の平均 %.4f と〈揺れ:〉の %.1f の差が 0.1 を超える' % (sum(exv) / n_sway, em))
        if abs(sum(nev) / n_sway - nm) > 0.1 + 1e-9: bad.append('4 near の平均 %.4f と〈揺れ:〉の %.1f の差が 0.1 を超える' % (sum(nev) / n_sway, nm))
    if sorted(vals['exact']) != seeds: bad.append('4 .cost の種ごとの忠実度の種 %s が成績表の種と違う' % sorted(vals['exact']))
    checks = []
    missing = []
    if reader_dir != '-':
        r_vals, r_sums, checks, missing = parse_reader(reader_dir, seeds)
        vals.update(r_vals); sums.update(r_sums)
        ap = os.path.join(reader_dir, 'args.txt')
        if os.path.isfile(ap):
            mm = re.search(r'\bSB=(\d+)', _read(ap))
            if mm and int(mm.group(1)) != s0: bad.append('1 読み手の args.txt の SB %s と成績表の起点 %d が違う' % (mm.group(1), s0))
            mm = re.search(r'\bCARD=(\S+)', _read(ap))
            if mm and os.path.isfile(mm.group(1)):
                if hashlib.sha256(open(mm.group(1), 'rb').read()).hexdigest() != hashlib.sha256(card_text.encode('utf-8')).hexdigest():
                    bad.append('2 読み手が当てた成績表（args.txt の CARD）と渡した成績表の sha256 が違う')
                else: notes.append('2 成績表の sha256 が args.txt の CARD と一致')
            else:
                dp = os.path.join(reader_dir, 'card_difflines.txt')
                if os.path.isfile(dp):
                    parts = _read(dp).split()
                    if len(parts) >= 2 and int(parts[1]) != facts['card_lines']: bad.append('2 card_difflines の成績表の行数 %s と渡した成績表の行数 %d が違う' % (parts[1], facts['card_lines']))
                    else: notes.append('2 成績表の行数 %d が card_difflines と一致（CARD の道が無いので行数で照合）' % facts['card_lines'])
                else: missing.append('card_difflines.txt（照合 2）')
        else: missing.append('args.txt（照合 1 の SB と 2）')
        for name, ok, txt in checks:
            if not ok: bad.append('%s が合わない（%s）' % (name, txt))
    if bad: raise CheckError('照合の不一致 %d 件：\n  ' % len(bad) + '\n  '.join(bad))
    out = ['# statkit seedtab タグ=%s 成績表=%s 種=%d..%d' % (tag, cards, seeds[0], seeds[-1])]
    if reader_dir == '-': out.append('# 欠け：読み手の出力が無い（成績表と .cost の値だけ）＝戦争・英の不履行・国債の不履行の国・空洞化・人口の跳び・GDP 0 の続きは入っていない')
    elif missing: out.append('# 欠け：' + '・'.join(missing))
    for n, okk, txt in checks: out.append('# 照合 %s：緑（%s）' % (n, txt))
    for n in notes: out.append('# 照合 %s' % n)
    out.append('# 照合 1・3・4：緑（起点 %d・ハーネス不合格 %d/%d・exact と near の平均は〈揺れ:〉と 0.1 以内で %d 種）' % (s0, facts['harness_k'], facts['harness_n'], n_sway))
    srcs = {'harness_fail': '成績表の〈ハーネスの内訳〉の × の行と〈└ seed=〉の行', 'exact': '.cost の忠実度の種ごとの値', 'near': '.cost の忠実度の種ごとの値',
            'wars': 'wars.txt', 'uk_default': 'stop906.txt', 'nation_default': 'natcount.txt の defaults_arm', 'hollow_1_10': 'hol_v4.txt の 1/10 の行（例外の名簿の行を除く）', 'pop_jump_rows': 'popjump.txt の B の行'}
    for name in ['harness_fail', 'exact', 'near', 'wars', 'uk_default', 'nation_default', 'hollow_1_10', 'pop_jump_rows']:
        if name not in vals: continue
        for s in seeds:
            v = vals[name].get(s)
            if v is None or (isinstance(v, float) and math.isnan(v)): continue
            out.append('\t'.join([tag, str(s), name, repr(float(v)) if name in ('exact', 'near') else '%d' % v if float(v).is_integer() else repr(float(v)), srcs[name]]))
    for name, v in sums.items():
        out.append('\t'.join([tag, 'ALL', name, '%g' % v, '成績表・.cost・読み手の和']))
    return out


# ---------------------------------------------------------------- base
SKIP_VALUES = {'pop_jump_rows'}  # 0/1 や稀な値は自動で稀な事の行へ回る（ここは手で外す物だけ）


def build_base(tab_rows, baseline):
    """20 種の表の行と最小の変化の表の行を返す。"""
    vals = {}
    for tag, seed, name, val, _s in tab_rows:
        if seed == 'ALL': continue
        vals.setdefault(name, {})[int(seed)] = float(val)
    seeds = sorted({s for v in vals.values() for s in v})
    n_seeds = len(seeds)
    m_rare = rare_min(n_seeds if n_seeds % 2 == 0 else n_seeds + 1) if n_seeds >= 4 else n_seeds
    lines = ['# statkit base 基線=%s 種の数=%d（%s）' % (baseline, n_seeds, ','.join(str(s) for s in seeds)),
             '# この表は 1 値で読む時の水準 5%。事前登録に k 個の値を書いた時は水準 5%÷k で、cmp がその水準の最小の変化を自分の頭に印字する',
             '# 式：(t の上側 α／2 点＋t の上側 20%% 点)×標準偏差×√(1/n1＋1/n2)（自由度 n1＋n2−2・標準偏差はこの基線の種だけから・前の基線の値を読まない）。稀な事へ回す下限 m=%d（10 種対 10 種の並べ替えで 0 でない種が全て片方に寄った時の片側 p が水準を下回る最小の数）' % m_rare,
             '値の名\t種の数\t平均\t標準偏差\t最小の変化（10 対 10）\tその割合\t最小の変化（20 対 20）\tその割合\t0 でない種の数']
    for name in sorted(vals):
        v = [vals[name][s] for s in seeds if s in vals[name]]
        n = len(v); nz = sum(1 for x in v if x != 0)
        m, sd = mean_sd(v)
        if set(v) <= {0.0, 1.0} or nz < m_rare:
            lines.append('%s\t%d\t%.6g\t-\t稀な事の行で読む\t-\t稀な事の行で読む\t-\t%d' % (name, n, m, nz)); continue
        d10 = mde(sd, 10, 10); d20 = mde(sd, 20, 20)
        r10 = ('%.4g' % (d10 / abs(m))) if m != 0 else '-'
        r20 = ('%.4g' % (d20 / abs(m))) if m != 0 else '-'
        lines.append('%s\t%d\t%.6g\t%.6g\t%.6g\t%s\t%.6g\t%s\t%d' % (name, n, m, sd, d10, r10, d20, r20, nz))
    return lines


# ---------------------------------------------------------------- cmp
def _git(repo, *args):
    p = subprocess.run(['git', '-C', repo] + list(args), capture_output=True)
    return p.returncode, p.stdout.decode('utf-8', 'replace'), p.stderr.decode('utf-8', 'replace')


def checked_prereg(repo, prereg_ref, card_path):
    """事前登録が腕の成績表より先にコミットされ、その後に書き換わっていない事を確かめる（cmp と pre が使う）。返り値：(事前登録の文, 頭の 1 行, 足した時の成績表の文)。"""
    if ':' not in prereg_ref: raise CheckError('事前登録は <コミット>:<道> の形で渡す')
    pc, pp = prereg_ref.split(':', 1)
    rc, pfull, er = _git(repo, 'rev-parse', '--verify', pc + '^{commit}')
    if rc != 0: raise CheckError('事前登録のコミットが git に無い: ' + pc)
    pfull = pfull.strip()
    rc, body_raw, er = _git(repo, 'show', '%s:%s' % (pfull, pp))
    if rc != 0: raise CheckError('事前登録のファイルがコミットに無い: ' + prereg_ref)
    sha = hashlib.sha256(body_raw.encode('utf-8')).hexdigest()
    rc, logout, er = _git(repo, 'log', '--diff-filter=A', '--format=%H', '--', card_path)
    adds = [x for x in logout.split() if x]
    if not adds: raise CheckError('腕の成績表がまだコミットされていない＝成績表を先にコミットしてから: ' + card_path)
    addc = adds[-1]
    if addc == pfull: raise CheckError('事前登録のコミットと腕の成績表を足したコミットが同じ＝事前登録が先ではない')
    rc, _o, _e = _git(repo, 'merge-base', '--is-ancestor', pfull, addc)
    if rc != 0: raise CheckError('事前登録のコミット %s が腕の成績表を足したコミット %s の祖先でない' % (pfull[:9], addc[:9]))
    rc, _o, _e = _git(repo, 'diff', '--quiet', pfull, addc, '--', pp)
    if rc != 0: raise CheckError('事前登録のファイルが事前登録のコミットから成績表を足したコミットまでの間に変わった')
    rc, card, _e = _git(repo, 'show', '%s:%s' % (addc, card_path))
    if rc != 0: raise CheckError('腕の成績表がコミット %s から読めない（道は git の根から書く）: %s' % (addc[:9], card_path))
    return body_raw, '# 事前登録 %s（sha256 %s）・祖先の関係：緑（%s が %s の祖先）・腕の成績表を足したコミット %s' % (pc + ':' + pp, sha, pfull[:9], addc[:9], addc[:9]), card


def run_cmp(repo, prereg_ref, card_path, arm_tabs, base_tabs, out):
    """入力の整合を確かめ、合えば値ごとの記録の行を out へ書く。合わなければ CheckError。"""
    body_raw, prereg_line, _card = checked_prereg(repo, prereg_ref, card_path)
    prow = []
    for ln in body_raw.split('\n'):
        ln = ln.rstrip('\r')
        if not ln.strip() or ln.startswith('#'): continue
        p = ln.split('\t')
        if len(p) != 4 or p[1] not in ('上', '下', '両'): raise CheckError('事前登録の行は〈値の名・悪い向き（上／下／両）・組・基線の名〉の 4 列のタブ区切り: ' + ln[:60])
        prow.append(p)
    if not prow: raise CheckError('事前登録に行が無い')
    arm, base = {}, {}
    for t in arm_tabs:
        for tag, d in table_values(read_table(t)).items():
            for nm, sv in d.items(): arm.setdefault(tag, {}).setdefault(nm, {}).update(sv)
    for t in base_tabs:
        for tag, d in table_values(read_table(t)).items():
            for nm, sv in d.items(): base.setdefault(tag, {}).setdefault(nm, {}).update(sv)
    k = len(prow); a = ALPHA / k
    out.append('# statkit cmp（記録の道具・採否の門にしない＝作者 2026-11-16 の決まり①）')
    out.append(prereg_line)
    out.append('# 防げない穴：線が手元で腕を先に回して結果を見てから事前登録をコミットし、その後で成績表をコミットする形は祖先の関係では見分けられない＝今の決まり（README の⑥・★(685)）に任せる')
    out.append('# k=%d・1 つの値の水準 a=%.5f（0.05÷k）・悪い向きが上か下の値は片側 p を a で・両の値は両側 p を a で読む・10 種対 10 種は全数の数え上げ・それ以外は乱数の並べ替え（種を固定）' % (k, a))
    for nm, dr, grp, bn in prow:
        groups = grp.split('+')
        arm_vals, base_vals = [], []
        for g in groups:
            if g not in ('M', 'S11'): raise CheckError('事前登録の組は M・S11・M+S11 のどれか: ' + grp)
            if g not in arm: raise CheckError('腕の半分の表のタグに組 %s が無い（タグ %s）' % (g, sorted(arm)))
            bt = bn + g
            if bt not in base: raise CheckError('基線の半分の表のタグに %s が無い（タグ %s）' % (bt, sorted(base)))
            if nm not in arm[g]: raise CheckError('腕の表に値 %s が無い（組 %s）' % (nm, g))
            if nm not in base[bt]: raise CheckError('基線の表に値 %s が無い（%s）' % (nm, bt))
            arm_vals += [v for s, v in sorted(arm[g][nm].items()) if s != 'ALL']
            base_vals += [v for s, v in sorted(base[bt][nm].items()) if s != 'ALL']
    for tg in list(arm):
        if tg not in ('M', 'S11'): raise CheckError('腕の半分の表のタグ %s が組（M・S11）でない' % tg)
    for tg in list(base):
        if not any(tg == r[3] + g for r in prow for g in r[2].split('+')): raise CheckError('基線の半分の表のタグ %s が事前登録の基線の名と組に合わない' % tg)
    for nm, dr, grp, bn in prow:
        arm_vals, base_vals = [], []
        for g in grp.split('+'):
            arm_vals += [v for s, v in sorted(arm[g][nm].items()) if s != 'ALL']
            base_vals += [v for s, v in sorted(base[bn + g][nm].items()) if s != 'ALL']
        n1, n2 = len(arm_vals), len(base_vals)
        m1, _s1 = mean_sd(arm_vals); m0, _s0 = mean_sd(base_vals)
        t, sp = pooled_t(arm_vals, base_vals)
        two = (dr == '両')
        tail = 'two' if two else ('up' if dr == '上' else 'down')
        p, nperm, how = perm_p(arm_vals, base_vals, tail, a_level=a)
        d = mde(sp, n1, n2, alpha=a, two_sided=two)
        if p <= a:
            lab = '記録：動いた（両側・%s）' % ('増' if m1 > m0 else '減') if two else '記録：動いた・悪い向き'
        else:
            p_good, _n, _h = perm_p(arm_vals, base_vals, 'down' if tail == 'up' else 'up', a_level=a) if not two else (1.0, 0, '')
            lab = '記録：動いた・良い向き' if (not two and p_good <= a) else '記録：見分けられない'
        form = '' if (n1, n2) == (10, 10) or (n1, n2) == (20, 20) else '・未試験の形（%d 対 %d）' % (n1, n2)
        out.append('%s\t組=%s\t悪い向き=%s\t腕 %.6g・基線 %.6g・差 %.6g\tp=%.6g（%s %d 通り）\t束ねた t=%.4g\t水準 a=%.5f での最小の変化 %.6g\t%s%s' % (nm, grp, dr, m1, m0, m1 - m0, p, '全数' if how == 'exact' else '乱数', nperm, t, a, d, lab, form))
    return out


# ---------------------------------------------------------------- rare
def run_rare(name, arm_tabs, prev_tabs):
    def count(tabs):
        k = n = 0
        for t in tabs:
            for _tag, d in table_values(read_table(t)).items():
                if name in d:
                    for s, v in d[name].items():
                        if s == 'ALL': continue
                        n += 1; k += 1 if v != 0 else 0
        return k, n

    k, n = count(arm_tabs); k0, n0 = count(prev_tabs)
    if n == 0: raise CheckError('腕の表に値 %s が無い' % name)

    def one(kk, nn):
        if nn == 0: return '-'
        return ('0/%d＝率は %.3f 未満' % (nn, zero_upper(nn))) if kk == 0 else '%d/%d' % (kk, nn)
    return '%s：腕 %s・前の基線 %s' % (name, one(k, n), one(k0, n0))


# ---------------------------------------------------------------- selftest
CARD_OK = """=== バッチ自己対戦 seeds 1..3（各668四半期）===
破綻（未完走）: 0/3
ハーネス不合格を含む試合: 2/3
ハーネスの内訳（合格しなかった検査）:
  △ ある検査：3/3　seed1=実測1
  × 検査甲：1/3　seed1=実測3　seed3=実測2
  × 検査乙：1/3　seed1=実測4

要注意フラグ（1件）:
  ⚠ 破綻の写し：1/3
  └ seed=2: 不明

=== ゲート0 ===
"""
COST_OK = """推定の計算量（1試合）: 100.5 秒
忠実度の種ごとの値（止める規則＝README §1-2）:
  seed1\texact 40.0\tnear 80.0
  seed2\texact 50.0\tnear 90.0
  seed3\texact NaN\tnear NaN
揺れ: 2種の平均 exact 45.0（標準誤差 5.0pt）・near 85.0（標準誤差 5.0pt）＝写し
"""


def _selftest_cases():
    res = []

    def chk(name, got, want, tol=0.5e-5):
        ok = abs(got - want) <= tol + 1e-12
        res.append((name, ok, '%.6f（既知 %.5f）' % (got, want)))

    for df, want in ((9, 2.26216), (18, 2.10092), (19, 2.09302)): chk('t の上側 2.5%% 点 自由度 %d' % df, t_upper(0.025, df), want)
    chk('t の上側 20% 点 自由度 18', t_upper(0.2, 18), 0.86205)
    chk('0 件の上限 20 種', zero_upper(20), 0.13911); chk('0 件の上限 10 種', zero_upper(10), 0.25887)
    chk('見分けられる最小の変化（標準偏差 1・10 対 10）', mde(1.0, 10, 10), 1.32508)
    p, nn, how = perm_p([1, 2, 3], [4, 5, 6], 'two')
    res.append(('並べ替えの比べ（小さい盤）両側 p＝2/20', abs(p - 0.1) < 1e-12 and nn == 20, 'p=%g・%d 通り' % (p, nn)))
    p, nn, how = perm_p(list(range(1, 11)), list(range(11, 21)), 'two')
    res.append(('並べ替えの全数の数え上げ 両側 p＝2/184756', nn == math.comb(20, 10) and abs(p - 2 / 184756) < 1e-15 and how == 'exact', 'p=%.6g・%d 通り' % (p, nn)))
    p, nn, how = perm_p(list(range(1, 11)), list(range(11, 21)), 'down')
    res.append(('並べ替えの全数の数え上げ 片側 p＝1/184756', abs(p - 1 / 184756) < 1e-15, 'p=%.6g' % p))
    res.append(('稀な事へ回す種の数 m＝4（水準 5%）', rare_min(20) == 4, 'm=%d' % rare_min(20)))
    # seedtab の読み：和集合 {1,2,3}（3 種）と成績表の k=2 の食い違いは照合が赤になるのが正しい
    try:
        build_seedtab('embedded_card.txt', '-', 1, 'T', card_text=CARD_OK, cost_text=COST_OK)
        res.append(('seedtab の照合：不合格の和集合 3 種と成績表の k=2 の食い違いで 1', False, '照合が通ってしまった'))
    except CheckError:
        res.append(('seedtab の照合：不合格の和集合 3 種と成績表の k=2 の食い違いで 1', True, '照合が赤'))
    card_ok = CARD_OK.replace('ハーネス不合格を含む試合: 2/3', 'ハーネス不合格を含む試合: 3/3')
    try:
        rows = build_seedtab('embedded_card.txt', '-', 1, 'T', card_text=card_ok, cost_text=COST_OK)
        hf = sorted(int(l.split('\t')[1]) for l in rows if l.split('\t')[2:3] == ['harness_fail'] and l.split('\t')[3] == '1')
        ex = [l.split('\t')[1] for l in rows if l.split('\t')[2:3] == ['exact']]
        res.append(('seedtab の読み（不合格の和集合 [1,2,3]・NaN の種は表に入れない）', hf == [1, 2, 3] and ex == ['1', '2'], 'harness %s・exact の種 %s' % (hf, ex)))
        # 突然変異：成績表は正しく、引数の種の起点だけが違う（照合 1 だけが赤になる盤）
        try:
            build_seedtab('embedded_card.txt', '-', 2, 'T', card_text=card_ok, cost_text=COST_OK)
            res.append(('seedtab の突然変異：引数の種の起点だけを違えて 1', False, '照合が通ってしまった'))
        except CheckError as e:
            res.append(('seedtab の突然変異：引数の種の起点だけを違えて 1', '先頭行の seeds の起点' in str(e), '照合 1 が赤'))
        # 突然変異：照合の数を 1 つ書き換えた写し
        for nm, bad in (('ハーネス不合格の k を書き換えた写し', card_ok.replace('ハーネス不合格を含む試合: 3/3', 'ハーネス不合格を含む試合: 1/3')),
                        ('seeds の起点を書き換えた写し', card_ok.replace('seeds 1..3', 'seeds 2..4')),
                        ('〈揺れ:〉の平均を書き換えた .cost の写し', None)):
            try:
                if bad is None: build_seedtab('embedded_card.txt', '-', 1, 'T', card_text=card_ok, cost_text=COST_OK.replace('exact 45.0（', 'exact 47.0（'))
                else: build_seedtab('embedded_card.txt', '-', 1, 'T', card_text=bad, cost_text=COST_OK)
                res.append(('seedtab の突然変異：' + nm, False, '照合が通ってしまった'))
            except CheckError:
                res.append(('seedtab の突然変異：' + nm + 'で 1', True, '照合が赤'))
    except CheckError as e:
        res.append(('seedtab の読み（緑の盤）', False, str(e)[:80]))
    res += _selftest_reader()
    res += _selftest_git()
    res += _selftest_raw()
    res += _selftest_gate()
    return res


def _rm(path):
    def onerr(fn, p, _e):
        os.chmod(p, 0o700); fn(p)
    if os.path.isdir(path):
        for nm in os.listdir(path):
            full = os.path.join(path, nm)
            if os.path.isdir(full): shutil.rmtree(full, onerror=onerr)
            else:
                os.chmod(full, 0o700); os.remove(full)


def _reader_board(tmp, over=None, card_text=None):
    """読み手の出力の小さい盤（種 1〜3・緑）。照合 2（CARD の sha256）・5〜10 が全て通る形。over＝{ファイル名: 中身 か None（消す）}。
    返り値：(成績表の道, 読み手のフォルダ)。成績表の道の隣に .cost を置くので main の seedtab をそのまま呼べる。"""
    card = CARD_OK.replace('ハーネス不合格を含む試合: 2/3', 'ハーネス不合格を含む試合: 3/3') if card_text is None else card_text
    cp = os.path.join(tmp, 'card.txt'); rd = os.path.join(tmp, 'rd')
    os.makedirs(rd, exist_ok=True)
    open(cp, 'wb').write(card.encode('utf-8')); open(cp + '.cost', 'wb').write(COST_OK.encode('utf-8'))
    files = {
        'args.txt': 'args SB=1 CARD=%s\n' % cp.replace('\\', '/'),
        'wars.txt': 'seed 1 wars=5 blank=0\nseed 2 wars=7 blank=0\nseed 3 wars=3 blank=0\nTOTAL 3 seeds wars=15\n',
        'warcount.txt': '[基線]\n  W1 戦争の行 99\n[腕]\n  W1 戦争の行 15（1 世界あたり 5.0）\n',
        'stop906.txt': '英の国債の不履行（累計の最大）種ごと [0.0, 1.5, 0.0]・不履行のあった種 1/3・中央 0.0\n',
        'natcount.txt': 'seed\tnations_base\tnations_arm\tdefaults_base\tdefaults_arm\n1\t60\t60\t0\t1\n2\t60\t60\t0\t0\n3\t60\t60\t0\t1\nSUM\t180\t180\t0\t2\n',
        'hol_v4.txt': '## 空洞化\n## ピークの1/10 未満: 2 件 {}\n  [英・1/10] s1 ある州\n  [仏・1/10] s3 別の州\n',
        'gdp_zero10.txt': 'arm: 名目 GDP が正でない国の区間 0・国×四半期 0\n',
        'popjump.txt': 'B\t種 3（1〜3）\t行 3\t件（種・国の組）2\n  行\t種 1\tx\n  行\t種 1\ty\n  行\t種 2\tz\n2-base\t種 3（1〜3）\t行 0\n',
    }
    for k, v in (over or {}).items():
        if v is None: files.pop(k, None)
        else: files[k] = v
    for k, v in files.items(): open(os.path.join(rd, k), 'wb').write(v.encode('utf-8'))
    return cp, rd


def _selftest_reader():
    """読み手の照合 2・5〜10 と、落ちた段・和の行の無いファイルの扱い（0 の 208・0 の 209）。突然変異ごとに終了コード 1 と〈欠け〉を確かめる。"""
    import contextlib, io
    res = []
    tmp = tempfile.mkdtemp(prefix='statkit_rd_')

    def run(over=None, card_text=None):
        _rm(tmp)
        cp, rd = _reader_board(tmp, over, card_text)
        err = io.StringIO()
        with contextlib.redirect_stderr(err):
            try: rows = build_seedtab(cp, rd, 1, 'T')
            except CheckError as e: return 1, str(e), []
        return 0, '', rows

    def vals(rows, name): return sorted((int(l.split('\t')[1]), l.split('\t')[3]) for l in rows if l.split('\t')[2:3] == [name])

    def head_missing(rows): return ''.join(l for l in rows if l.startswith('# 欠け'))
    try:
        rc, msg, rows = run()
        res.append(('読み手の緑の盤（照合 2・5〜10）が通り、欠けが無い', rc == 0 and not head_missing(rows) and any('2 成績表の sha256' in l for l in rows) and len([l for l in rows if l.startswith('# 照合')]) >= 7, '行 %d' % len(rows)))
        res.append(('読み手の緑の盤の値（戦争・国債の不履行の国・空洞化・人口の跳び）', vals(rows, 'wars') == [(1, '5'), (2, '7'), (3, '3')] and vals(rows, 'nation_default') == [(1, '1'), (2, '0'), (3, '1')]
                    and vals(rows, 'hollow_1_10') == [(1, '1'), (2, '0'), (3, '1')] and vals(rows, 'pop_jump_rows') == [(1, '2'), (2, '1'), (3, '0')], '値の行を数えた'))
    except Exception as e:
        res.append(('読み手の緑の盤', False, repr(e)[:80]))
    muts = (('2 CARD の中身を替えた（sha256）', {}, '2 読み手が当てた成績表', CARD_OK.replace('seed3=実測2', 'seed3=実測9').replace('ハーネス不合格を含む試合: 2/3', 'ハーネス不合格を含む試合: 3/3')),
            ('5 warcount の W1 を替えた', {'warcount.txt': '[腕]\n  W1 戦争の行 14\n'}, '5 戦争の数の和', None),
            ('6 wars の TOTAL を替えた', {'wars.txt': 'seed 1 wars=5\nseed 2 wars=7\nseed 3 wars=3\nTOTAL 3 seeds wars=16\n'}, '6 戦争の数の和', None),
            ('7 natcount の SUM を替えた', {'natcount.txt': '1\t60\t60\t0\t1\n2\t60\t60\t0\t0\n3\t60\t60\t0\t1\nSUM\t180\t180\t0\t3\n'}, '7 国債', None),
            ('8 stop906 の〈不履行のあった種〉を替えた', {'stop906.txt': '英の国債の不履行（累計の最大）種ごと [0.0, 1.5, 0.0]・不履行のあった種 2/3・中央 0.0\n'}, '8 英の国債', None),
            ('9 hol_v4 の件数を替えた', {'hol_v4.txt': '## ピークの1/10 未満: 3 件 {}\n  [英・1/10] s1 ある州\n  [仏・1/10] s3 別の州\n'}, '9 空洞化', None),
            ('10 popjump の B の見出しを替えた', {'popjump.txt': 'B\t種 3（1〜3）\t行 4\t件\n  行\t種 1\tx\n  行\t種 1\ty\n  行\t種 2\tz\n'}, '10 人口の跳び', None))
    for nm, over, key, ctext in muts:
        # 成績表を替える突然変異（2）は CARD のファイルだけ替える＝渡す成績表は元のまま
        if ctext is not None:
            _rm(tmp); cp, rd = _reader_board(tmp)
            open(os.path.join(tmp, 'other_card.txt'), 'wb').write(ctext.encode('utf-8'))
            a = open(os.path.join(rd, 'args.txt'), 'rb').read().decode('utf-8').replace(cp.replace('\\', '/'), os.path.join(tmp, 'other_card.txt').replace('\\', '/'))
            open(os.path.join(rd, 'args.txt'), 'wb').write(a.encode('utf-8'))
            err = io.StringIO()
            with contextlib.redirect_stderr(err): rc = main(['seedtab', cp, rd, '1', 'T'])
        else:
            _rm(tmp); cp, rd = _reader_board(tmp, over)
            err = io.StringIO()
            with contextlib.redirect_stderr(err): rc = main(['seedtab', cp, rd, '1', 'T'])
        res.append(('読み手の突然変異：' + nm + 'で終了コード 1', rc == 1 and key in err.getvalue(), 'rc=%d' % rc))
    # 0 の 209：落ちた段・和の行の無いファイルは値を使わず〈欠け〉に名を出す（照合の不一致にはしない）
    tb = 'Traceback (most recent call last):\n  File "x.py", line 1\nValueError: x\n'
    cases = (('natcount が Traceback だけ（和の行なし）', {'natcount.txt': tb}, 'natcount.txt', 'nation_default'),
             ('natcount が和の行まで出た後に Traceback（段の rc の記録なし）', {'natcount.txt': '1\t60\t60\t0\t1\n2\t60\t60\t0\t0\n3\t60\t60\t0\t1\nSUM\t180\t180\t0\t2\n' + tb}, '（Traceback）', 'nation_default'),
             ('natcount の SUM の行だけ無い（段は rc=0）', {'natcount.txt': '1\t60\t60\t0\t1\n2\t60\t60\t0\t0\n3\t60\t60\t0\t1\n'}, 'SUM の行', 'nation_default'),
             ('stages.txt で natcount の rc が 0 でない', {'stages.txt': 'wars rc=0 a b\nnatcount rc=1 a b\n'}, '段 natcount の rc=1', 'nation_default'),
             ('stages.txt で stop1330 の rc が 0 でない（stop906 を読まない）', {'stages.txt': 'stop1330 rc=2 a b\n'}, '段 stop1330 の rc=2', 'uk_default'),
             ('hol_v4 の〈n 件〉の行だけ無い', {'hol_v4.txt': '  [英・1/10] s1 ある州\n'}, '〈ピークの1/10 未満: n 件〉', 'hollow_1_10'),
             ('popjump の B の見出しに行 n が無い', {'popjump.txt': 'B\t種 3（1〜3）\n  行\t種 1\tx\n'}, '〈行 n〉', 'pop_jump_rows'),
             ('wars の TOTAL の行だけ無い', {'wars.txt': 'seed 1 wars=5\nseed 2 wars=7\nseed 3 wars=3\n'}, 'TOTAL の行', 'wars'))
    for nm, over, key, vname in cases:
        rc, msg, rows = run(over)
        res.append(('落ちた段・和の行の無いファイル：' + nm + '＝〈欠け〉に名が出て値が外れる', rc == 0 and key in head_missing(rows) and not vals(rows, vname), 'rc=%d・欠け「%s」・%s の行 %d' % (rc, head_missing(rows)[:50], vname, len(vals(rows, vname)))))
    rc, msg, rows = run({'stages.txt': 'natcount rc=0 a b\nwars rc=0 a b\n'})
    res.append(('stages.txt の rc が 0 の段は読む（natcount の値が表に入る）', rc == 0 and not head_missing(rows) and len(vals(rows, 'nation_default')) == 3, 'rc=%d' % rc))
    _rm(tmp); shutil.rmtree(tmp, ignore_errors=True)
    return res


def _selftest_git():
    res = []
    tmp = tempfile.mkdtemp(prefix='statkit_git_')
    try:
        def g(*a):
            return subprocess.run(['git', '-C', tmp, '-c', 'user.name=t', '-c', 'user.email=t@t', '-c', 'commit.gpgsign=false'] + list(a), capture_output=True)

        def board(variant, text='exact\t上\tM\tmB\n', card='card\n'):
            _rm(tmp); os.makedirs(tmp, exist_ok=True)
            g('init', '-q'); g('checkout', '-q', '-b', 'main')
            open(os.path.join(tmp, 'base.txt'), 'w').write('x\n'); g('add', 'base.txt'); g('commit', '-q', '-m', 'base')
            pre = os.path.join(tmp, 'prereg.tsv')
            open(pre, 'w', newline='\n', encoding='utf-8').write(text); g('add', 'prereg.tsv'); g('commit', '-q', '-m', 'prereg')
            prc = g('rev-parse', 'HEAD').stdout.decode().strip()
            if variant == 'notancestor':
                g('checkout', '-q', '-b', 'other', 'HEAD~1')      # 事前登録と同じ中身の別のコミットを別の枝に置く＝祖先の関係だけが食い違う盤
                open(pre, 'w', newline='\n', encoding='utf-8').write(text); g('add', 'prereg.tsv'); g('commit', '-q', '-m', 'prereg copy')
            if variant == 'changed':
                open(pre, 'w', newline='\n', encoding='utf-8').write(text + '# 後から書き換えた\n'); g('add', 'prereg.tsv'); g('commit', '-q', '-m', 'edit')
            open(os.path.join(tmp, 'card.txt'), 'w', newline='\n').write(card); g('add', 'card.txt'); g('commit', '-q', '-m', 'card')
            arm_t = os.path.join(tmp, 'arm.tsv'); base_t = os.path.join(tmp, 'base.tsv')
            tg_arm = 'S11' if variant == 'tagmismatch' else 'M'
            open(arm_t, 'w', newline='\n').write(''.join('%s\t%d\texact\t%g\tx\n' % (tg_arm, i, 40.0 + i) for i in range(1, 11)))
            open(base_t, 'w', newline='\n').write(''.join('mBM\t%d\texact\t%g\tx\n' % (i, 45.0 + i) for i in range(1, 11)))
            return prc, arm_t, base_t

        def tryc(variant):
            prc, arm_t, base_t = board(variant)
            try:
                lines = run_cmp(tmp, prc + ':prereg.tsv', 'card.txt', [arm_t], [base_t], [])
                return 0, lines
            except CheckError as e:
                return 1, [str(e)]
        rc, lines = tryc('good')
        res.append(('cmp の git の盤：正しい盤（事前登録が先）で 0', rc == 0 and any('記録：動いた・良い向き' in l for l in lines), 'rc=%d' % rc))
        for v, nm in (('notancestor', '(a) 事前登録が成績表を足したコミットの祖先でない'), ('changed', '(b) 事前登録のファイルが間に書き換わっている'), ('tagmismatch', '(c) 半分の表のタグが事前登録の基線の名と合わない')):
            rc, _l = tryc(v)
            res.append(('cmp の git の盤：' + nm + 'で 1', rc == 1, 'rc=%d' % rc))
        import contextlib, io
        for v, last, want, key in (('good', 2, 0, '線の内'), ('good', 3, 1, '種の集まり'), ('changed', 2, 1, '間に変わった')):     # pre の腕の後の判定を入口から通す
            prc, _a, _b = board(v, '止める線\t値\tx 和(v)\t全ての国\t上\t9\n', '=== seeds 1..%d ===\n' % last)
            for d, k in (('b', 1), ('a', 2)):
                os.makedirs(os.path.join(tmp, d))
                for s in (1, 2): open(os.path.join(tmp, d, 'x_s%d.tsv' % s), 'w', newline='\n', encoding='utf-8').write('nation\tv\n清\t1\nスペイン\t%d\n' % k)
            o, e = io.TextIOWrapper(io.BytesIO(), encoding='utf-8'), io.StringIO()
            with contextlib.redirect_stdout(o), contextlib.redirect_stderr(e): rc = main(['pre', '--repo', tmp, prc + ':prereg.tsv', os.path.join(tmp, 'b'), '--', 'card.txt', os.path.join(tmp, 'a')])
            txt = o.buffer.getvalue().decode('utf-8') + e.getvalue()
            res.append(('pre の git の盤：%s・成績表の種 1..%d で %d' % ('正しい盤' if v == 'good' else '事前登録を後から書き換えた盤', last, want), rc == want and key in txt, 'rc=%d' % rc))
    finally:
        _rm(tmp); shutil.rmtree(tmp, ignore_errors=True)
    return res


def _selftest_raw():
    """生の表の読み口（read_raw）と下見（pre）。盤＝種 1〜4・四半期 0〜3 の 3 国（日本・清・スペイン〔9 国の外〕）。"""
    import contextlib, io
    res = []
    tmp = tempfile.mkdtemp(prefix='statkit_raw_')

    def put(name, lines): open(os.path.join(tmp, name), 'wb').write(('\n'.join('\t'.join(str(x) for x in r) for r in lines) + '\n').encode('utf-8'))

    def red(name, want, fn):
        try: got = fn(); res.append((name + 'で 1', False, '通ってしまった（%s）' % str(got)[:60]))
        except CheckError as e: res.append((name + 'で 1', all(w in str(e) for w in want), str(e).replace(tmp, '<盤>')[:110]))

    def pre(rows, arm=False, extra=''):
        pr = os.path.join(tmp, 'prereg.txt'); open(pr, 'wb').write(('前書き\n' + '\n'.join('\t'.join(['止める線'] + list(r)) for r in rows) + '\n' + extra + '\n').encode('utf-8'))
        if arm: out, n = run_pre(_read(pr), tmp, arm, 'seeds 1..4'); return (1 if n else 0), '\n'.join(out)
        o = io.TextIOWrapper(io.BytesIO(), encoding='utf-8')
        with contextlib.redirect_stdout(o), contextlib.redirect_stderr(io.StringIO()): rc = main(['pre', pr, tmp])
        return rc, o.buffer.getvalue().decode('utf-8')
    try:
        names = ('日本', '清', 'スペイン')
        for s in range(1, 5):
            put('nat_s%d.tsv' % s, [('quarter', 'nation', 'gdp', 'flat', 'zero')] + [(q, n, 100 * (i + 1) + s, 7, 0) for q in range(4) for i, n in enumerate(names)])
            put('ev_s%d.tsv' % s, [('year', 'nation', 'dead')] + [(1790 + s, 'スペイン', 5)])
            put('none_s%d.tsv' % s, [('year', 'nation')])
        f = os.path.join(tmp, 'nat_s1.tsv'); log = []
        want = [(r['quarter'], r['nation'], r['gdp']) for r in read_raw(f, num=['gdp'], key=['quarter', 'nation'], log=log)]
        res.append(('読み口：緑の盤（12 行・捨てた 0 の 1 行が出る）', len(want) == 12 and '捨てた 0' in log[0][0], log[0][0]))
        # 1 列が増えた表：途中に列が入っても名で同じ値を引く。見出しだけ増えて行が古い（列の数が合わない）なら止まる
        rows = [l.split('\t') for l in _read(f).rstrip('\n').split('\n')]
        put('wide.tsv', [r[:2] + (['new'] if i == 0 else ['9']) + r[2:] for i, r in enumerate(rows)])
        got = [(r['quarter'], r['nation'], r['gdp']) for r in read_raw(os.path.join(tmp, 'wide.tsv'), num=['gdp'], key=['quarter', 'nation'], log=[])]
        res.append(('読み口：列が増えた表でも同じ値（位置で読むと 9 になる盤）', got == want, '%d 行' % len(got)))
        put('ragged.tsv', [rows[0] + ['new']] + rows[1:])
        red('読み口：見出しだけ列が増えた表', ['列の数の合わない行 12 件'], lambda: read_raw(os.path.join(tmp, 'ragged.tsv'), None, num=['gdp'], log=[]))
        red('読み口：無い列', ['無い列 1 件', 'gone'], lambda: read_raw(f, None, num=['gone'], log=[]))
        # 2 小国の行が引けない表：四半期ごとの行が 9 国にしか無い表を、全ての国の鍵で引く（(2215) の形）
        put('uid.tsv', [('quarter', 'nation', 'uid')] + [(q, n, i) for q in range(4) for i, n in enumerate(names) if n != 'スペイン' or q == 0])
        red('読み口：小国の行が引けない表', ['引けない鍵', '3 件', 'スペイン'], lambda: read_raw(os.path.join(tmp, 'uid.tsv'), num=['uid'], key=['quarter', 'nation'], need=[w[:2] for w in want], log=[]))
        # 同じ鍵の重なり（四半期 0 の助走の行・(2231) の形）・非数・正しく空の表
        put('lead.tsv', rows[:4] + rows[1:]); red('読み口：助走の行が同じ鍵で重なる表', ['同じ鍵', '3 件'], lambda: read_raw(os.path.join(tmp, 'lead.tsv'), num=['gdp'], key=['quarter', 'nation'], log=[]))
        put('nan.tsv', rows[:2] + [['1', '清', 'nan', '7', '0'], ['1', '日本', '', '7', '0']])
        red('読み口：非数と空の値', ['非数 2 件'], lambda: read_raw(os.path.join(tmp, 'nan.tsv'), None, num=['gdp'], log=[]))
        log = []; n = len(read_raw(os.path.join(tmp, 'nan.tsv'), None, num=['gdp'], where=[('gdp', '在り', '')], log=log))
        res.append(('読み口：〈在り〉と名乗れば数の無い行を捨て、数を印字する', n == 1 and '捨てた 2' in log[0][0], log[0][0]))
        e = os.path.join(tmp, 'none_s1.tsv')
        red('読み口：行の無い表（空でよいと渡さない）', ['対象 0 件'], lambda: read_raw(e, None, text=['nation'], log=[]))
        res.append(('読み口：行の無い表（空でよいと渡す）は通る', read_raw(e, None, text=['nation'], empty_ok=True, log=[]) == [], '0 行'))
        log = []; read_raw(f, None, num=['gdp'], log=log); read_raw(f, ['quarter', 'nation'], log=log); read_raw(f, ['quarter', 'nation'], need=[('1', '清')], log=log)
        res.append(('読み口：確かめていない事が行に出る（鍵なし・引けるべき鍵なし・両方あり）', ['鍵なし' in log[0][0], '引けるべき鍵は未確認' in log[1][0], '未確認' in log[2][0]] == [True, True, False], log[0][0][-20:]))
        try: read_raw(f, num=['gdp']); ok = False
        except TypeError: ok = True
        res.append(('読み口：鍵を書き忘れると動かない', ok, 'TypeError'))
        # 下見
        good = ('産出', 'nat 和(gdp) quarter=3', '全ての国', '下', '0.9倍')
        rc, out = pre([good])
        res.append(('下見：緑の線（種ごとの値と最小の変化が出て 0）', rc == 0 and '1:603 2:606 3:609 4:612' in out and '最小の変化 -' not in out and '印：なし' in out, 'rc=%d' % rc))
        for nm, row, key in (('非数の線', ('産出', 'nat 和(gdp)', '全ての国', '下', 'nan'), '線の値が数でない'), ('線の値が無い', ('産出', 'nat 和(gdp)', '全ての国', '下', ''), '線の値が数でない'),
                             ('9 国の外でだけ起きる出来事を 9 国で数える線', ('戦死', 'ev 和(dead)', '9 国', '上', '30'), '対象 0 件（表の行 4・母集団 9 国＝条件に合う行は 9 国の外に 4 行'), ('行の無い表の線', ('件', 'none 件数()', '全ての国', '上', '3'), '対象 0 件')):
            rc, out = pre([good, row]); res.append(('下見：' + nm + 'で 1（ほかの線の値は出る）', rc == 1 and key in out and '1:603' in out, 'rc=%d' % rc))
        rc, out = pre([('戦死', 'ev 和(dead)', '全ての国', '上', '30')]); res.append(('下見：同じ出来事を全ての国で数えれば通る', rc == 0 and '1:5 2:5' in out, 'rc=%d' % rc))
        rc, out = pre([('0 から動かす', 'nat 和(zero)', '全ての国', '下', '1'), ('一定の量', 'nat 最大(flat)', '9 国', '上', '9'), ('空の件', 'none 件数()', '全ての国', '上', '3', '空でよい')])
        res.append(('下見：既に破れ・常に 0・一定は印だけで 0', rc == 0 and '基線で既に破れている・常に 0' in out and '印：一定' in out, 'rc=%d' % rc))
        # 四半期 0 だけ 21 行重なる表・行の無い種・ファイルの無い種・分子と分母の年が違う比・負の平均・国の列の無い表・形の崩れた行
        for s in range(1, 5):
            put('boot_s%d.tsv' % s, [('quarter', 'nation', 'v')] + [(0, n, 1) for n in names for _ in range(21)] + [(q, n, 1) for q in (1, 2) for n in names])
            put('gap_s%d.tsv' % s, [('year', 'nation', 'v')] + [(y, '日本', -10 - s) for y in ((1849, 1850) if s < 3 else (1849,))])
            put('own_s%d.tsv' % s, [('quarter', 'owner', 'v')] + [(1, '日本', 2)])
        put('few_s2.tsv', [('year', 'nation', 'v'), (1850, 'スペイン', 3)])
        for nm, row, rc_want, key in (('四半期 0 の値を見る線（助走の行が 21 行重なる表）', ('開幕', 'boot 和(v) quarter=0', '全ての国', '下', '1'), 1, '四半期 0 だけ同じ国の行が重なる（種 1 の 日本 は 21 行'),
                                      ('全ての四半期を足す線（同じ表）', ('全部', 'boot 和(v)', '全ての国', '下', '1'), 1, '四半期 0 だけ同じ国の行が重なる'), ('四半期 0 を外した線（同じ表）', ('後', 'boot 和(v) quarter>=1', '全ての国', '下', '1'), 0, '1:6 2:6'),
                                      ('4 種のうち 2 種に行の無い線', ('値', 'gap 和(v) year=1850', '全ての国', '上', '1'), 1, '対象 0 件の種 2/4（種 3,4'), ('同じ線に〈空でよい〉', ('値', 'gap 和(v) year=1850', '全ての国', '上', '1', '空でよい'), 0, '0 件と数えた種 3,4'),
                                      ('1 種にだけファイルがある線', ('稀', 'few 件数()', '全ての国', '上', '3'), 1, '無い種 3 件'), ('同じ線に〈空でよい〉（ファイル）', ('稀', 'few 件数()', '全ての国', '上', '3', '空でよい'), 0, '1:0 2:1 3:0 4:0'),
                                      ('名の無い表に〈空でよい〉', ('稀', 'fwe 件数()', '全ての国', '上', '3', '空でよい'), 1, '1 つも無い'), ('分子と分母で四半期の違う比', ('比', 'nat 和(gdp)[quarter=3]/件数()[quarter<=1] nation!=清', '全ての国', '下', '1'), 0, '1:100.5 2:101'),
                                      ('分母だけ 0 件の比', ('比', 'nat 和(gdp)[quarter=3]/件数()[quarter=9]', '全ての国', '下', '1'), 1, '対象 0 件（表の行 48'),
                                      ('負の平均に倍の線', ('負', 'gap 和(v) year=1849', '全ての国', '下', '0.9倍'), 1, '線を数で書く'), ('向き〈両〉に負の線', ('負', 'gap 和(v) year=1849', '全ての国', '両', '-5'), 1, '負の線'),
                                      ('国の列の無い表', ('他', 'own 和(v)', '全ての国', '下', '1'), 0, '国の列 nation が無い')):
            rc, out = pre([good, row]); res.append(('下見：%sで %d' % (nm, rc_want), rc == rc_want and key in out, 'rc=%d' % rc))
        for nm, ln, rc_want, key in (('行頭に空白のある止める線', '  止める線\t' + '\t'.join(good), 1, '判定できない：行頭が'), ('空白で区切った止める線', '- 止める線 ' + ' '.join(good), 1, '判定できない：行頭が'), ('文の中の〈止める線〉', ' 止める線（この線は M で読む）', 0, '読まなかった行 1 本')):
            rc, out = pre([good], extra=ln); res.append(('下見：%sで %d' % (nm, rc_want), rc == rc_want and key in out, 'rc=%d' % rc))
        arm = os.path.join(tmp, 'arm'); os.makedirs(arm)
        for s in range(1, 5): put('arm/nat_s%d.tsv' % s, [('quarter', 'nation', 'gdp')] + [(3, n, 100 if s < 4 else 'nan') for n in names[:2 if s < 4 else 3]])
        rc, out = pre([good], arm=arm); res.append(('判定：腕の値が非数なら〈判定できない〉で 1', rc == 1 and '判定できない' in out, 'rc=%d' % rc))
        put('arm/nat_s4.tsv', [('quarter', 'nation', 'gdp'), (3, '日本', 100)])
        rc, out = pre([good], arm=arm); res.append(('判定：破れは記録だけで 0', rc == 0 and out.rstrip().endswith('破れ') and '線を越えた種 4/4' in out, 'rc=%d' % rc))
        body = _read(os.path.join(tmp, 'prereg.txt'))
        red('判定：腕の生に基線のフォルダを渡す', ['同じフォルダ'], lambda: run_pre(body, tmp, os.path.join(tmp, 'arm', '..'), 'seeds 1..4'))
        red('判定：成績表の種と生の種が違う', ['種の集まり', '11..14'], lambda: run_pre(body, tmp, arm, 'seeds 11..14'))
        os.remove(os.path.join(arm, 'nat_s4.tsv')); red('判定：腕の種が基線より少ない', ['種の集まり', '1..3（3 種）'], lambda: run_pre(body, tmp, arm, 'seeds 1..3'))
        for s in range(1, 5): shutil.copy(os.path.join(tmp, 'nat_s%d.tsv' % s), arm)
        rc, out = pre([good, ('稀', 'few 件数()', '全ての国', '上', '3', '空でよい')], arm=arm)
        res.append(('判定：基線の写しを腕に渡すと印が出る・腕で 1 件も起きない稀な事は 0 件で通る', rc == 0 and out.count('腕の生を取り違えていないか') == 1 and '0 件と数えた種 1,2,3,4（うちファイルの無い種 1,2,3,4）' in out, 'rc=%d' % rc))
    finally:
        _rm(tmp); shutil.rmtree(tmp, ignore_errors=True)
    return res


def _selftest_gate():
    """measure.sh の入口：計器を出すのに国の指定が空なら、ビルドの前に 2。通る側は、入口のすぐ後ろの〈種の数が食い違う〉の 1 で見る（ビルドしない）。"""
    ms = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', '..', 'measure.sh')
    sh = next((b for b in (shutil.which('bash'), 'C:/Program Files/Git/bin/bash.exe') if b and 'system32' not in b.lower() and 'windowsapps' not in b.lower() and os.path.isfile(b)), None)
    if sh is None or not os.path.isfile(ms): return [('measure.sh の入口', False, 'bash か measure.sh が無い')]
    res = []
    tmp = tempfile.mkdtemp(prefix='statkit_gate_')
    try:
        for nm, env, want in (('計器あり・国の指定なし', {'POB_INSTRUMENTS': tmp}, 2), ('計器あり・国の指定が空', {'POB_INSTRUMENTS': tmp, 'POB_INSTRUMENTS_NATIONS': ' , '}, 2),
                              ('計器あり・国を挙げた', {'POB_INSTRUMENTS': tmp, 'POB_INSTRUMENTS_NATIONS': '日本'}, 1), ('計器あり・INS_NO_NATIONS=1', {'POB_INSTRUMENTS': tmp, 'INS_NO_NATIONS': '1'}, 1), ('計器なし', {}, 1)):
            e = {k: v for k, v in os.environ.items() if k not in ('POB_INSTRUMENTS', 'POB_INSTRUMENTS_NATIONS', 'INS_NO_NATIONS')}
            e.update(env); e['SEEDS'] = '5'
            p = subprocess.run([sh, ms.replace('\\', '/'), tmp.replace('\\', '/') + '/o.txt', 'selfplay-batch', '10'], capture_output=True, env=e)
            res.append(('measure.sh の入口：%sで %s' % (nm, '止まる（2）' if want == 2 else '通る'), p.returncode == want, 'rc=%d' % p.returncode))
    finally:
        shutil.rmtree(tmp, ignore_errors=True)
    return res


def selftest():
    res = _selftest_cases()
    bad = 0
    for name, ok, txt in res:
        print('%s %s：%s' % ('緑' if ok else '赤', name, txt))
        if not ok: bad += 1
    print('selftest %s（%d 件中 赤 %d）' % ('合格' if bad == 0 else '不合格', len(res), bad))
    return 0 if bad == 0 else 1


# ---------------------------------------------------------------- main
def main(argv):
    if not argv: print(__doc__ if False else 'usage: statkit.py seedtab|base|cmp|pre|rare|selftest'); return 2
    cmd, rest = argv[0], argv[1:]
    try: sys.stdout.reconfigure(newline='\n')   # Windows で LF のまま書く（measurements は LF）
    except Exception: pass
    try:
        if cmd == 'selftest': return selftest()
        if cmd == 'seedtab':
            if len(rest) != 4: print('seedtab <成績表> <読み手の出力のフォルダ か -> <種の起点> <タグ>'); return 2
            lines = build_seedtab(rest[0], rest[1], rest[2], rest[3])
            sys.stdout.buffer.write(('\n'.join(lines) + '\n').encode('utf-8')); return 0
        if cmd == 'base':
            o = s = None; pos = []; notes = []; i = 0
            while i < len(rest):
                if rest[i] == '-o': o = rest[i + 1]; i += 2
                elif rest[i] == '-s': s = rest[i + 1]; i += 2
                elif rest[i] == '-n': notes.append(rest[i + 1]); i += 2
                else: pos.append(rest[i]); i += 1
            if not o or not s or len(pos) < 2 or len(pos) > 3: print('base -o <表> -s <最小の変化の表> <基線の名> <半分の表> [<半分の表>]'); return 2
            baseline = pos[0]; rows = []; heads = []
            for t in pos[1:]:
                for ln in _read(t).split('\n'):
                    if ln.startswith('# 欠け') or ln.startswith('# statkit seedtab'): heads.append(ln)
                rows += read_table(t)
            rows = [([baseline + r[0]] + r[1:]) if r[0] in ('M', 'S11') else r for r in rows]   # 基線の側のタグは〈基線の名＋組〉
            nl = ['# 注：' + x for x in notes]
            tab = ['# statkit base 基線=%s の 20 種の表（半分の表をつないだ物・タグは基線の名＋組）' % baseline] + nl + heads + ['\t'.join(r) for r in rows]
            stat = nl + heads + build_base(rows, baseline)
            open(o, 'wb').write(('\n'.join(tab) + '\n').encode('utf-8')); open(s, 'wb').write(('\n'.join(stat) + '\n').encode('utf-8'))
            return 0
        if cmd == 'cmp':
            repo = None
            if rest and rest[0] == '--repo': repo = rest[1]; rest = rest[2:]
            if repo is None: repo = subprocess.run(['git', 'rev-parse', '--show-toplevel'], capture_output=True).stdout.decode().strip() or '.'
            if '--' not in rest or len(rest) < 5: print('cmp [--repo R] <コミット>:<道> <成績表の道> <腕の半分の表…> -- <基線の半分の表…>'); return 2
            k = rest.index('--'); head, base_tabs = rest[:k], rest[k + 1:]
            out = run_cmp(repo, head[0], head[1], head[2:], base_tabs, [])
            sys.stdout.buffer.write(('\n'.join(out) + '\n').encode('utf-8')); return 0
        if cmd == 'pre':
            repo = None
            if rest and rest[0] == '--repo': repo = rest[1]; rest = rest[2:]
            arm = card = None
            if len(rest) == 2: body = _read(rest[0]); lines = ['# statkit pre（腕の前の下見）事前登録=%s 基線=%s' % (rest[0], rest[1])]
            elif len(rest) == 5 and rest[2] == '--':
                if repo is None: repo = subprocess.run(['git', 'rev-parse', '--show-toplevel'], capture_output=True).stdout.decode().strip() or '.'
                body, head, card = checked_prereg(repo, rest[0], rest[3]); arm = rest[4]
                lines = ['# statkit pre（腕の後の判定）基線=%s 腕=%s' % (rest[1], arm), head]
            else: print('pre <事前登録の道> <基線の生>　か　pre [--repo R] <コミット>:<道> <基線の生> -- <腕の成績表の道> <腕の生>'); return 2
            more, n_bad = run_pre(body, rest[1], arm, card)
            sys.stdout.buffer.write(('\n'.join(lines + more) + '\n').encode('utf-8')); sys.stdout.buffer.flush()
            if n_bad: print('statkit pre：判定できない止める線 %d 本' % n_bad, file=sys.stderr)
            return 1 if n_bad else 0
        if cmd == 'rare':
            if '--' not in rest: print('rare <事象の名> <腕の半分の表…> -- <前の基線の半分の表…>'); return 2
            k = rest.index('--')
            print(run_rare(rest[0], rest[1:k], rest[k + 1:])); return 0
        print('知らない動詞: ' + cmd); return 2
    except CheckError as e:
        print('statkit：入力の整合が合わない＝%s' % e, file=sys.stderr); return 1


if __name__ == '__main__':
    sys.exit(main(sys.argv[1:]))
