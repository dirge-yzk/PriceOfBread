# (728) 恒等の判定（測った種で一致）の突き合わせ（読むだけ）。ident.sh check から呼ぶ。使い方は ident.sh の先頭。
#   python -I ident_check.py <ラベル> --root <木> [--work <作業フォルダ>] [--cfg <設定>] [--tree <測った木>] [--save <日付>] [宣言...] [--saveleak]
# 判定の規則：宣言の無い違いは全て〈不一致〉。基準の生が無い・出力が無いなど突き合わせられない所は〈未了〉（恒等とは言わない）。
import sys, os, re, csv, hashlib, shutil, subprocess, datetime, difflib, glob
from collections import Counter
from itertools import zip_longest, chain
from concurrent.futures import ThreadPoolExecutor

sys.stdout.reconfigure(encoding='utf-8')
csv.field_size_limit(1 << 26)

def J(*a):   # パスは / で揃える（bash に渡す物が円記号で壊れない）
    return os.path.normpath(os.path.join(*a)).replace(chr(92), '/')


OUT = []        # 報告の行
FAILS = []      # 不一致の理由
MISSING = []    # 未了の理由


def say(s=''):
    OUT.append(s)
    print(s)


def fail(s):
    FAILS.append(s)
    say('  ✗ 不一致：' + s)


def miss(s):
    MISSING.append(s)
    say('  △ 未了：' + s)


def ok(s):
    say('  ○ ' + s)


def parse_args(argv):
    a = {'label': argv[0], 'removed': [], 'added': [], 'grown': [], 'rows_grown': [], 'removed_cols': [], 'known_extra': [], 'cost_allow': [], 'cost_unit_allow': [], 'rewritten': [], 'report_rows_ok': [],
         'tests_delta': 0, 'saveleak': False, 'save': None, 'work': None, 'cfg': None, 'tree': None, 'root': None}
    i = 1
    while i < len(argv):
        k = argv[i]
        if k == '--saveleak':
            a[k[2:]] = True; i += 1; continue
        v = argv[i + 1]
        if k == '--root': a['root'] = v
        elif k == '--work': a['work'] = v
        elif k == '--cfg': a['cfg'] = v
        elif k == '--tree': a['tree'] = v
        elif k == '--save': a['save'] = v
        elif k == '--removed-tables': a['removed'] = [x for x in v.split(',') if x]
        elif k == '--added-tables': a['added'] = [x for x in v.split(',') if x]
        elif k == '--grown-ok': a['grown'] = [x for x in v.split(',') if x]
        elif k == '--rows-grown-ok': a['rows_grown'] = [x for x in v.split(',') if x]
        elif k == '--removed-cols': a['removed_cols'] = [x for x in v.split(',') if x]   # (786) 表:列（基準にある列を腕で消してよい＝消した計器の列）
        elif k == '--rewritten-tables': a['rewritten'] = [x for x in v.split(',') if x]   # (1303) 表@検算の台本（表の中身が宣言どおり変わった・台本が 0 を返した時だけ基準と違ってよい）
        elif k == '--known-extra': a['known_extra'] = [x for x in v.split(',') if x]
        elif k == '--cost-allow': a['cost_allow'] = [x for x in v.split(',') if x]
        elif k == '--cost-unit-allow': a['cost_unit_allow'] = [tuple(x.rsplit('=', 1)) for x in v.split(',') if '=' in x]   # (2136) 行の名の頭=旧の単価（件数が同じで単価だけ違う行の宣言）
        elif k == '--report-rows-ok': a['report_rows_ok'] = [x for x in v.split(',') if x]   # (2240) 成績表の宣言した見出しの行（見出し＝row_label と同じ作り方・完全一致／見出し@塊＝次の空行の前まで）だけ違ってよい
        elif k == '--tests-delta': a['tests_delta'] = int(v)
        else:
            print('不明な引数', k); sys.exit(2)
        i += 2
    return a


def load_cfg(p):
    c = {}
    for ln in open(p, encoding='utf-8'):
        ln = ln.rstrip('\r\n')
        if not ln or ln.startswith('#') or '=' not in ln:
            continue
        k, v = ln.split('=', 1)
        c[k.strip()] = v.strip()
    return c


def sha(p):
    h = hashlib.sha256()
    with open(p, 'rb') as f:
        for b in iter(lambda: f.read(1 << 22), b''):
            h.update(b)
    return h.hexdigest()


# ---------- 1 成績表（名乗り行を除く全行バイト一致） ----------
SKIP_PREFIX = ('★係数の上書き'.encode('utf-8'), b'SOURCE-HASH')


def report_lines(p):
    return [l for l in open(p, 'rb').read().split(b'\n') if not l.startswith(SKIP_PREFIX)]


def cmp_report(title, new, base, rows_ok=()):
    say(f'[{title}] {os.path.basename(new)} 対 {os.path.basename(base)}')
    if not os.path.exists(new):
        miss(f'{title}：出力が無い {new}'); return
    if not os.path.exists(base):
        miss(f'{title}：基準が無い {base}'); return
    a, b = report_lines(new), report_lines(base)
    if rows_ok:   # (2240) 宣言があるときだけ別の道（宣言が空なら下の今までの判定と印字がそのまま）
        return cmp_report_rows(title, a, b, rows_ok)
    diff = [(i, x, y) for i, (x, y) in enumerate(zip(a, b)) if x != y]
    if not diff and len(a) == len(b):
        ok(f'全行バイト一致（{len(a)} 行・名乗り行を除く）')
        return
    # (1851) c252cr：違いが各行の末の \r だけ（改行の種類）なら別の札で ok。本文が 1 行でも違えば今までどおり fail
    if len(a) == len(b) and all(x.rstrip(b'\r') == y.rstrip(b'\r') for _, x, y in diff):
        ca, cb = sum(x.endswith(b'\r') for x in a), sum(y.endswith(b'\r') for y in b)
        ok(f'改行だけの不一致（違う行 {len(diff)}・CR は腕 {ca} 個・基準 {cb} 個・本文は全行一致・{len(a)} 行・名乗り行を除く）')
        return
    fail(f'{title}：行数 {len(a)} 対 {len(b)}・違う行 {len(diff)}')
    for i, x, y in diff[:6]:
        say(f'      {i + 1}: 新 {x.decode("utf-8", "replace")[:140]}\n         基 {y.decode("utf-8", "replace")[:140]}')


# ---------- 1a (2240) --report-rows-ok：成績表の宣言した見出しの行だけ違ってよい ----------
def parse_rows_ok(items):   # ['見出し', '見出し@塊'] → [(row_label と同じ作り方の見出し, 塊か)]（宣言の字も row_label を通す＝数字は # に伏せる）
    out = []
    for it in items:
        blk = it.endswith('@塊')
        out.append((row_label((it[:-2] if blk else it).encode('utf-8')), blk))
    return out


def extract_rows(lines, decls):   # 宣言の行と塊を抜く。返す物＝（残りの行・{見出し: 抜いた行}）。塊＝見出しの行から次の空行の前まで（空行は残す）
    blocks = {d for d, b in decls if b}
    singles = {d for d, b in decls if not b}
    taken = {d: [] for d, _ in decls}
    rest, i = [], 0
    while i < len(lines):
        l = lines[i]
        lab = row_label(l) if l.strip() else None
        if lab in blocks:
            j = i
            while j < len(lines) and lines[j].strip():
                j += 1
            taken[lab].extend(lines[i:j]); i = j; continue
        if lab in singles:
            taken[lab].append(l); i += 1; continue
        rest.append(l); i += 1
    return rest, taken


def _t(x): return x.decode('utf-8', 'replace')[:140]


def cmp_report_rows(title, a, b, rows_ok):
    decls = parse_rows_ok(rows_ok)
    ra, ta = extract_rows(a, decls)
    rb, tb = extract_rows(b, decls)
    bad = False
    for d, blk in decls:
        if not ta[d] and not tb[d]:
            miss(f'{title}：宣言した見出し〈{d}〉が両側に無い（宣言の字の誤りか）'); bad = True
    nocr = lambda v: [x.rstrip(b'\r') for x in v]   # (2241) 宣言の無い道の (1851) と同じ決まり＝違いが行末の \r だけなら不一致にしない（腕の成績表は CRLF・基準は LF で置くので、これが無いと宣言のある突き合わせは必ず不一致になる）
    diffs = [d for d, _ in decls if nocr(ta[d]) != nocr(tb[d])]
    same = [d for d, _ in decls if nocr(ta[d]) == nocr(tb[d]) and (ta[d] or tb[d])]
    cr_note = ''
    if len(ra) == len(rb) and ra != rb and nocr(ra) == nocr(rb):
        cr_note = f'・改行だけの不一致 {sum(x != y for x, y in zip(ra, rb))} 行（CR は腕 {sum(x.endswith(bytes([13])) for x in ra)} 個・基準 {sum(y.endswith(bytes([13])) for y in rb)} 個）'
        ra, rb = nocr(ra), nocr(rb)
    rest_diff = [(i, x, y) for i, (x, y) in enumerate(zip(ra, rb)) if x != y]
    if rest_diff or len(ra) != len(rb):
        fail(f'{title}：宣言の外の行数 {len(ra)} 対 {len(rb)}・違う行 {len(rest_diff)}')
        for i, x, y in rest_diff[:6]:
            say(f'      {i + 1}: 新 {_t(x)}\n         基 {_t(y)}')
    if diffs:
        say(f'  △ 宣言された例外（--report-rows-ok）{len(diffs)} 見出し：' + '・'.join(diffs))
        for d in diffs:
            say(f'    〈{d}〉新 {len(ta[d])} 行・基 {len(tb[d])} 行')
            for x in ta[d]: say('      新 ' + _t(x))
            for y in tb[d]: say('      基 ' + _t(y))
    if same:
        say(f'  宣言したが違いが無かった見出し {len(same)}：' + '・'.join(same))
    if not (rest_diff or len(ra) != len(rb)) and not bad:
        if diffs:
            ok(f'宣言された例外の行だけ違う（宣言の外 {len(ra)} 行は全行バイト一致{cr_note}・名乗り行を除く）')
        else:
            ok(f'全行バイト一致（{len(a)} 行{cr_note}・名乗り行を除く・宣言した見出しに違いは無かった）')


# ---------- 2 .cost（件数の行・推定・種ごとの忠実度） ----------
def parse_cost(p):
    rows, est, fid = {}, None, []
    on = False
    for ln in open(p, encoding='utf-8').read().split('\n'):
        ln = ln.rstrip('\r')
        if ln.startswith('  名前\t件数'):
            on = True; continue
        if ln.startswith('推定の計算量'):
            on = False
            m = re.search(r'推定の計算量（1試合）: ([\d.]+) 秒', ln)
            est = m.group(1) if m else ln
            continue
        if on and ln.startswith('  '):
            f = ln.strip().split('\t')
            rows[f[0]] = '\t'.join(f[1:])
        if re.match(r'^  seed\d+\texact', ln):
            fid.append(ln)
    return rows, est, fid


def cmp_cost(title, new, base, allow, unit_allow=()):
    say(f'[{title}] {os.path.basename(new)} 対 {os.path.basename(base)}')
    if not os.path.exists(new):
        miss(f'{title}：.cost が無い'); return
    if not os.path.exists(base):
        miss(f'{title}：基準の .cost が無い'); return
    ra, ea, fa = parse_cost(new); rb, eb, fb = parse_cost(base)
    bad, excused, unit_ex = [], [], []
    for k in sorted(set(ra) | set(rb)):
        if ra.get(k) != rb.get(k):
            if any(k.startswith(x) for x in allow): excused.append((k, ra.get(k), rb.get(k))); continue
            fn, fo = (ra.get(k) or '').split('\t'), (rb.get(k) or '').split('\t')   # (2136) 件数・単価・秒の 3 列
            if len(fn) == 3 and len(fo) == 3 and fn[0] == fo[0] and any(k.startswith(n) and fo[1] == u for n, u in unit_allow):
                unit_ex.append((k, ra.get(k), rb.get(k)))   # 件数が同じで旧の単価が宣言と合う行だけ
            else: bad.append((k, ra.get(k), rb.get(k)))
    if not ra:
        miss(f'{title}：件数の行が読めない'); return
    if bad:
        fail(f'{title}：件数の行 {len(bad)} 本が違う')
        for k, x, y in bad[:6]:
            say(f'      {k[:60]}\n         新 {x}\n         基 {y}')
    if excused:
        say(f'  △ 宣言された例外（--cost-allow）{len(excused)} 本：' + '・'.join(k[:30] for k, _, _ in excused))
    if unit_ex:
        say(f'  △ 宣言された例外（--cost-unit-allow）{len(unit_ex)} 本：' + '・'.join(f'{k[:30]} 単価 {y.split(chr(9))[1]}→{x.split(chr(9))[1]}' for k, x, y in unit_ex))
    if ea != eb:
        if (excused or unit_ex) and not bad:
            say(f'  △ 推定 新 {ea} 秒 対 基準 {eb} 秒（宣言された例外の分）')
        else:
            fail(f'{title}：推定 新 {ea} 秒 対 基準 {eb} 秒')
    if fa != fb:
        fail(f'{title}：種ごとの忠実度の行が違う')
    if not bad and ea == eb and fa == fb:
        ok(f'件数の行 {len(ra)} 本・推定 {ea} 秒・種ごとの忠実度 {len(fa)} 行が一致' + (f'（例外 {len(excused)} 本を宣言）' if excused else '') + (f'（単価の例外 {len(unit_ex)} 本を宣言）' if unit_ex else ''))


# ---------- 1b (1937) 計器つき 5 種（種 6〜10）の成績表と .cost：10 種の基準とは行ごとに比べられない＝(1241) の型と種ごとの行だけ読む ----------
def row_label(l):   # 行の見出し：先頭の空白を除き数字を # に伏せ、最初の ':' '：' タブまで（60 字以内に無ければ先頭の語）
    t = re.sub(r'\s+', ' ', re.sub(r'[0-9]+', '#', l.decode('utf-8', 'replace').strip()))   # 桁揃えの空白の数は伏せる
    t = re.sub(r'^(?:★赤|緑|黄|赤|合格|未達|✗|○|〇|×|△|⚠) ', '', t)   # (1950) 行の頭の評価の印と語 1 つだけ伏せる（出どころ＝Runner/Program.cs:643・:745 と計器の行頭）＝合否が種の組で分かれても見出しは同じ
    m = re.search(r'[:：\t]', t)
    return (t[:m.start()] if m and m.start() <= 60 else t.split(' ')[0]).strip()   # 区切りの無い行（表の行）は先頭の語だけ＝国名など


# (2319) 〈照合できた国 N ／ 参照表 M〉の行：Runner/Program.cs が、照合できた国の数が参照表の数と違う時だけ出す。種の組で数が変わるので、
#   見出しの集合からは外し、基準の生（INSRAW の nation_s）から腕と同じ種だけで数えた数と比べる。国の合わせ方は HistoricalReference.Evaluate（名が同じで 1914 年に居る）。
MATCHED_RE = re.compile(r'照合できた国\s+(\d+)\s*／\s*参照表\s+(\d+)'.encode('utf-8'))
REF_CS = 'PriceOfBread.SimCore/HistoricalReference.cs'


def ref_table_names(root, commit, tree):   # 基準のコミットの参照表の国名（無ければ測った木の物）。読めなければ None
    src = _git_bytes(root, ['show', f'{commit}:{REF_CS}']) if commit and root else None
    if src is None and tree and os.path.isfile(J(tree, REF_CS)): src = open(J(tree, REF_CS), 'rb').read()
    if src is None: return None
    s = src.decode('utf-8', 'replace'); i = s.find('public static readonly HistoricalEntry[] Table')
    names = re.findall(r'^\s*new\("([^"]+)",\s*"[^"]*"', s[i:], re.M) if i >= 0 else []
    return names or None


def count_matched(insraw, seeds, names):   # 基準の生から、種 seeds の内のどれかで 1914 年に居る参照表の国の数。数えられなければ (None, 理由)
    if not names: return None, '参照表の国名が読めない'
    want, seen = set(names), set()
    for sd in sorted(seeds):
        f = J(insraw, f'nation_s{sd}.tsv')
        if not os.path.isfile(f): return None, f'基準の生に nation_s{sd}.tsv が無い（圧縮か消した後か）'
        with open(f, 'rb') as fh:
            h = fh.readline().rstrip(b'\r\n').split(b'\t')
            if b'year' not in h or b'nation' not in h: return None, f'nation_s{sd}.tsv に year と nation の列が無い'
            iy, inn = h.index(b'year'), h.index(b'nation')
            for l in fh:
                c = l.split(b'\t', max(iy, inn) + 1)
                if len(c) > max(iy, inn) and c[iy] == b'1914':
                    n = c[inn].decode('utf-8', 'replace')
                    if n in want: seen.add(n)
    return len(seen), len(want)


def cmp_matched(title, newl, matched):   # newl から〈照合できた国〉の行を抜いて基準の生の数と突き合わせる。返す物＝残りの行
    rows = [l for l in newl if MATCHED_RE.search(l)]
    rest = [l for l in newl if not MATCHED_RE.search(l)]
    nb, mb = matched
    if nb is None:
        miss(f'{title}：照合できた国の数を基準の生から数えられない（{mb}）'); return rest
    got = [tuple(int(x) for x in MATCHED_RE.search(l).groups()) for l in rows]
    if nb == mb:   # 基準の数が参照表と同じ＝行が無いのが正しい
        if got: fail(f'{title}：基準の生では参照表 {mb} 国が全て居る（行は出ないはず）のに、腕の成績表に〈照合できた国 {got[0][0]} ／ 参照表 {got[0][1]}〉の行が在る')
        else: ok(f'照合できた国の行が無い（基準の生の数 {nb} ＝ 参照表 {mb}）')
    elif not got:
        fail(f'{title}：基準の生では照合できた国 {nb} ／ 参照表 {mb} の行が出るはずなのに、腕の成績表に行が無い')
    elif len(got) > 1 or got[0] != (nb, mb):
        fail(f'{title}：照合できた国の行が腕 {got} 対 基準の生から数えた ({nb}, {mb})')
    else: ok(f'照合できた国 {nb} ／ 参照表 {mb} の行が、基準の生から同じ種で数えた数と一致')
    return rest


def cmp_report_sub(title, new, plain, base, rows_ok=(), matched=None):
    say(f'[{title}] {os.path.basename(new)}（種の数が基準と違う＝行ごとには比べない・基準の成績表と素の成績表に無い行の見出しを探す）')
    if not os.path.exists(new): miss(f'{title}：出力が無い {new}'); return
    if not os.path.exists(base): miss(f'{title}：基準が無い {base}'); return
    known = {row_label(l) for l in report_lines(base) if l.strip()}
    if os.path.exists(plain): known |= {row_label(l) for l in report_lines(plain) if l.strip()}
    newl = report_lines(new)
    if rows_ok:   # (2240) 宣言の見出しの行と塊は新しい行として許す（基準にも素にも新にも無い宣言は未了）
        decls = parse_rows_ok(rows_ok)
        newl, tk = extract_rows(newl, decls)
        for d, _ in decls:
            if not tk[d] and d not in known: miss(f'{title}：宣言した見出し〈{d}〉が新しい成績表にも基準にも無い（宣言の字の誤りか）')
        say(f'  △ 宣言された例外（--report-rows-ok）新しい成績表の宣言の行 {sum(len(v) for v in tk.values())} 本を許す')
    if matched is not None: newl = cmp_matched(title, newl, matched)   # (2319) 呼び手が基準の生の数を渡した時だけ
    extra = [l for l in newl if l.strip() and row_label(l) not in known]
    if extra:
        fail(f'{title}：基準の成績表にも素の成績表にも無い見出しの行 {len(extra)} 本')
        for x in extra[:6]: say('      ' + x.decode('utf-8', 'replace')[:140])
    else:
        ok(f'見出しの集合は基準と素の成績表の内（{len(known)} 見出し）・新しい行 0')


def seed_fid(rows, seeds):
    return [l for l in rows if re.match(r'^  seed(\d+)\texact', l) and int(re.match(r'^  seed(\d+)', l).group(1)) in seeds]


def cmp_cost_sub(title, new, base, seeds, allow=()):
    say(f'[{title}] {os.path.basename(new)}（件数と推定は種の数が違うので比べない・件数の行の名前の集合と種 {min(seeds)}〜{max(seeds)} の忠実度の行を比べる）')
    if not os.path.exists(new): miss(f'{title}：.cost が無い'); return
    if not os.path.exists(base): miss(f'{title}：基準の .cost が無い'); return
    ra, ea, fa = parse_cost(new); rb, eb, fb = parse_cost(base)
    if not ra: miss(f'{title}：件数の行が読めない'); return
    nu, nb = sorted(set(ra) - set(rb)), sorted(set(rb) - set(ra))
    ex = [k for k in nu + nb if any(k.startswith(x) for x in allow)]   # (1999) 宣言の頭に当たる名は例外（cmp_cost と同じ書き方）
    nu, nb = [k for k in nu if k not in ex], [k for k in nb if k not in ex]
    if nu or nb: fail(f'{title}：件数の行の名前の集合が違う（腕だけ {nu[:4]}・基準だけ {nb[:4]}）')
    if ex: say(f'  △ 宣言された例外（--cost-allow）{len(ex)} 本：' + '・'.join(k[:30] for k in ex))
    fa, fb = seed_fid(fa, seeds), seed_fid(fb, seeds)
    if not fb: miss(f'{title}：基準に種 {sorted(seeds)} の忠実度の行が無い')
    elif fa != fb: fail(f'{title}：種 {min(seeds)}〜{max(seeds)} の忠実度の行が違う')
    if not nu and not nb and fb and fa == fb:
        ok(f'件数の行の名前 {len(ra)} 本が基準と同じ集合・種 {min(seeds)}〜{max(seeds)} の忠実度の行 {len(fa)} 行が一致' + (f'（例外 {len(ex)} 本を宣言）' if ex else ''))


# ---------- 3 計器の表（バイト一致・違う表は列まで） ----------
TABLE_RE = re.compile(r'^(.+?)_s\d+\.tsv$')


def seed_of(f):   # 'clock_s6.tsv' → 6（種の番号）。読めなければ -1
    m = re.search(r'_s(\d+)\.tsv$', f)
    return int(m.group(1)) if m else -1


def table_of(f):   # 'clock_s3.tsv' → 'clock_s'（表の名前＝種の番号の前）
    m = TABLE_RE.match(f)
    return m.group(1) + '_s' if m else f


def parse_known(items):   # 'clock_s:worldTotalPerMonth@kind=C' → {'clock_s': {'worldTotalPerMonth': ('kind', 'C')}}・'@' が無ければ全ての行
    k = {}
    for it in items:
        if not it:
            continue
        if ':' not in it:
            print('既知の揺れは 表:列[@列=値] で書く：', it); sys.exit(2)
        t, c = it.split(':', 1)
        flt = None
        if '@' in c:
            c, f = c.split('@', 1)
            flt = tuple(f.split('=', 1))
        k.setdefault(t, {})[c] = flt
    return k


ROWS_ADDED = {}   # --rows-grown-ok の表：{基準のファイル: 腕で増えた行数}
COLS_REMOVED = {}   # --removed-cols の表：{基準のファイル: 腕で消えた列（宣言どおり）}（(786)）


def cols_diff(pa, pb, kmap, rows_grown=False, removed_cols=()):   # pa＝基準・pb＝腕。返す物＝（既知の揺れの列・宣言の無い違い・腕で増えた列）。rows_grown＝基準の行（共通の列）が腕の行の順序つき部分列であれば、腕で増えた行を許す（(781)）
    with open(pa, encoding='utf-8', newline='') as fa, open(pb, encoding='utf-8', newline='') as fb:
        ra = csv.reader(fa, delimiter='\t'); rb = csv.reader(fb, delimiter='\t')
        ha = next(ra, []); hb = next(rb, [])
        extra = [c for c in hb if c not in ha]
        gone = [c for c in ha if c in removed_cols and c not in hb]   # (786) 宣言された消した列（腕に残っていれば普通に比べる）
        if gone:
            COLS_REMOVED[pa] = gone
        ha_eff = [c for c in ha if c not in gone]
        common = [c for c in ha_eff if c in hb]
        ia = {c: ha.index(c) for c in common}; ib = {c: hb.index(c) for c in common}
        real, kn = set(), set()
        if [c for c in hb if c in ha_eff] != ha_eff:
            real.add('HEADER_ORDER_OR_MISSING')
        if rows_grown:
            rows_b = list(rb); j = 0; added = 0
            cmpc = [c for c in common if c not in kmap]   # 既知の揺れの列は比べない
            for xa in ra:
                while j < len(rows_b) and any((xa[ia[c]] if ia[c] < len(xa) else None) != (rows_b[j][ib[c]] if ib[c] < len(rows_b[j]) else None) for c in cmpc):
                    j += 1; added += 1
                if j >= len(rows_b):
                    real.add('ROWS_NOT_SUBSEQUENCE'); break
                j += 1
            else:
                added += len(rows_b) - j
                ROWS_ADDED[pa] = added
            return sorted(kn), sorted(real), extra
        for xa, xb in zip_longest(ra, rb):
            if xa is None or xb is None:   # 行数が違う（片方が尽きた）
                real.add('ROWS'); break
            if len(xa) != len(ha) or len(xb) != len(hb):   # 欄の数が見出しと違う行
                real.add('FIELDS')
            for c in common:
                va = xa[ia[c]] if ia[c] < len(xa) else None
                vb = xb[ib[c]] if ib[c] < len(xb) else None
                if va == vb:
                    continue
                if c not in kmap:
                    real.add(c); continue
                flt = kmap[c]
                if flt is None:
                    kn.add(c); continue
                fc, fv = flt   # 揺れが許されるのは、その行の fc の値が両側とも fv の行だけ
                if fc in ia and ia[fc] < len(xa) and ib[fc] < len(xb) and xa[ia[fc]] == fv and xb[ib[fc]] == fv:
                    kn.add(f'{c}@{fc}={fv}')
                else:
                    real.add(c)
    return sorted(kn), sorted(real), extra


FLOW_LOC = ('sourceFile', 'sourceLine')   # flow_s の呼び出し位置（Instruments.cs の FlowRows はこの順で並べる＝行を動かすと並びも変わる）


def flow_same_but_location(pa, pb):   # 呼び出し位置を除いた行の多重集合が同じか（並べ替え・行の移動・別ファイルへの移動は通る・2 行を 1 行に合わせたら通らない）
    with open(pa, encoding='utf-8', newline='') as fa, open(pb, encoding='utf-8', newline='') as fb:
        ra = list(csv.reader(fa, delimiter='\t')); rb = list(csv.reader(fb, delimiter='\t'))
    if not ra or not rb or ra[0] != rb[0] or any(c not in ra[0] for c in FLOW_LOC):
        return False
    keep = [i for i, c in enumerate(ra[0]) if c not in FLOW_LOC]
    n = len(ra[0])
    if any(len(x) != n for x in ra[1:] + rb[1:]):
        return False
    key = lambda rows: Counter(tuple(x[i] for i in keep) for x in rows[1:])
    return len(ra) == len(rb) and key(ra) == key(rb)


# (835) c67id：cearn_s の経路の列（outTop1Route・outTop2Route・inTop1Route）は〈ファイル:行:向き:区分〉の名を持つ＝金を動かすファイルに行を足すと、動きが同じでも行番号が変わって表が不一致になる。
#   基準の木のコミット（cfg の BASE_COMMIT＝INSRAW を出した木）と測る木の同じファイルの行の対応（difflib・変わらない行どうし）で基準の表の〈:行〉を写してから比べる（cearn_remap.py〔(828)〕と同じ写像）。
#   他の列はバイトで比べる。写像に無い行（消した・書き換えた行）を指す経路・別の行へ移った経路・経路でない列の違いは不一致のまま。BASE_COMMIT が cfg に無ければ使わない（旧のバイト比べ）。flow_s の規則は別（上）。
CEARN_ROUTE_COLS = ('outTop1Route', 'outTop2Route', 'inTop1Route')
CPOP_ROUTE_COLS = ('outOtherTop1Route',)   # (963) c86sm：cpop_s の経路の列（outOtherTop1Route＝同じ〈ファイル:行:向き:区分〉の名）。cearn_same_but_location の route_cols に渡す（cpop_s の宣言の列は known['cpop_s']）
CEARN = {'root': None, 'base': None, 'tree': None, 'arm_commit': None, 'maps': {}, 'paths': None}   # 測る木は tree の作業ファイル（arm_commit を渡せばその木のコミット＝道具の試験用）
_ROUTE_RE = re.compile(r'^([A-Za-z0-9_]+\.cs):(\d+)(.*)$', re.S)


def _git_bytes(root, args):
    r = subprocess.run(['git', '-C', root] + args, capture_output=True)
    return r.stdout if r.returncode == 0 else None


def _cearn_path(name):   # 経路の名のファイル名 → 基準のコミットの PriceOfBread.SimCore/ の下のパス（同名が 2 本あれば None＝写せない）
    c = CEARN
    if c['paths'] is None:
        out = _git_bytes(c['root'], ['ls-tree', '-r', '--name-only', c['base'], '--', 'PriceOfBread.SimCore']) or b''
        d = {}
        for ln in out.decode('utf-8').splitlines():
            if ln.endswith('.cs'):
                d.setdefault(os.path.basename(ln), []).append(ln)
        c['paths'] = d
    ps = c['paths'].get(name, [])
    return ps[0] if len(ps) == 1 else None


_KEY_SKIP = (b'/*', b'@"', b'"""', b'$"')


def _code_key(s):   # (1116) 合流：行の一致の鍵＝文字列・文字リテラルの外の行末の // 注を除き、末尾の空白を落とした字。
    # 注だけを移す恒等の線（(1113) c107hb）が経路の行の行末の注を消すと、行全体の一致では写せない（ha (1112) の申し送り）。
    # /*・逐語・生・補間の文字列を含む行は字句を 1 行で読み切れない＝正規化しない（保守側＝写せなければ ? のまま）。コードの字が 1 字でも違えば鍵も違う。
    if any(t in s for t in _KEY_SKIP):
        return s
    i, n, q = 0, len(s), None
    while i < n:
        c = s[i:i + 1]
        if q:
            if c == b'\\':
                i += 2
                continue
            if c == q:
                q = None
        elif c in (b'"', b"'"):
            q = c
        elif s[i:i + 2] == b'//':
            return s[:i].rstrip()
        i += 1
    return s.rstrip()


def _cearn_map(name):   # ファイル名 → {基準の行: 測る木の行}（変わらない行だけ）。None＝同じファイル（恒等）。{}＝写せない
    c = CEARN
    if name in c['maps']:
        return c['maps'][name]
    m = {}
    path = _cearn_path(name)
    a = _git_bytes(c['root'], ['show', f"{c['base']}:{path}"]) if path else None
    if a is None:
        c['maps'][name] = m
        return m
    if c['arm_commit']:
        bb = _git_bytes(c['root'], ['show', f"{c['arm_commit']}:{path}"])
    else:
        fp = J(c['tree'], path)
        bb = open(fp, 'rb').read() if os.path.exists(fp) else None
    if bb is None:
        c['maps'][name] = m
        return m
    if a == bb:
        c['maps'][name] = None
        return None
    la = [_code_key(x.rstrip(b'\r')) for x in a.split(b'\n')]   # (1116) 行の一致は行末の注を除いたコードの字（_code_key）
    lb = [_code_key(x.rstrip(b'\r')) for x in bb.split(b'\n')]
    sm = difflib.SequenceMatcher(None, la, lb, autojunk=False)
    for blk in sm.get_matching_blocks():
        for k in range(blk.size):
            m[blk.a + k + 1] = blk.b + k + 1
    pair = {}   # (1527) c170zi：同じ番号の書き換えの行の組 {行: (基準の行の字, 測る木の行の字)}＝書き換えの塊が両側で同じ行数・同じ番号から始まる時だけ（行が動いた塊は組まない＝保守の側）
    for tag, i1, i2, j1, j2 in sm.get_opcodes():
        if tag == 'replace' and i2 - i1 == j2 - j1 and i1 == j1:
            for k in range(i2 - i1):
                pair[i1 + k + 1] = (la[i1 + k], lb[j1 + k])
    c['maps'][(name, 'sameline')] = pair
    c['maps'][name] = m
    return m


def _cearn_remap(s):   # 基準の経路の名の〈:行〉を測る木の行へ。写せない行は末尾に ? を付ける（どの腕の値とも一致しない）
    mo = _ROUTE_RE.match(s)
    if not mo:
        return s
    fn, ln, rest = mo.group(1), int(mo.group(2)), mo.group(3)
    if ln == 0:   # (2299) c358trz：行番号 0＝呼び手が行を渡さない口（Estate.cs:0）は行ではない＝写さず同じ字を返す（写像に 0 が無く ? が付いて表の全部が不一致になっていた）。cearn_s・cpop_s・route_masked_same・_cearn_sameline はこの関数を通る。m2296/cearn_line0.py の宣言は以後要らない（記録が指すので消さない）
        return s
    m = _cearn_map(fn)
    if m is None:
        return s
    if ln not in m:
        return s + '?'
    return f'{fn}:{m[ln]}{rest}'


# (1527) c170zi：経路の 3 つ目の欄（貯蓄の書き手の種類）→ その種類を書きうる入口の呼び（行番号を渡す 6 本＝TakeGold・GiveGold・PaySales・Procure・World.Transfer・Pop.Blend）。
#   基準の生（keep_1523/base_ins の cearn_s1・cpop_s1 の経路 66 種・木 8a4b3b99b）で数えた対応の写し。表に無い種類（settle・rebase・regionOut・regionIn）は許さない。入口を足した時はここへ足す（足すまでは不一致＝保守の側）。
SAMELINE_CALLS = {
    'take': ('Transfer', 'TakeGold', 'PaySales', 'Procure'),
    'give': ('Transfer', 'GiveGold'),
    'giveIncome': ('Transfer', 'PaySales', 'Procure'),
    'carryIn': ('Blend',),
    'carryOut': ('Blend',),
}
_CALL_RE = re.compile(rb'\b(TakeGold|GiveGold|PaySales|Procure|Transfer|Blend)\s*\(')


def _cearn_sameline(s):   # (1527) c170zi：同じ字の経路 s が指す基準の行は写せない（字が変わった）が、測る木の同じ番号の行に同じ動かす呼びが同じ数だけ残っているか
    # (1523) の held_gr の型＝経路の行の中から、動かす呼びでない文だけを消した恒等の直し（CapitalMarket.cs:107 の flightTotal）。経路の名はその行の入口の呼びを指す＝呼びが同じ数だけ残れば同じ呼びを指す。
    # 許すのは：同じ番号の書き換えの組がある・両方の行が字句を 1 行で読み切れる・入口の呼びの多重集合が同じで空でない・経路の種類を書きうる入口がその中にある、の全部が成り立つ時だけ。他は今までどおり不一致。
    c = CEARN
    key = ('sameline?', s)
    if key in c['maps']:
        return c['maps'][key]
    ok = False
    mo = _ROUTE_RE.match(s)
    if mo:
        fn, ln, rest = mo.group(1), int(mo.group(2)), mo.group(3)
        m = _cearn_map(fn)
        pr = (c['maps'].get((fn, 'sameline')) or {}).get(ln) if m is not None and ln not in m else None
        kind = rest.split(':')[1] if rest.startswith(':') and len(rest) > 1 else ''
        if pr and not any(t in x for x in pr for t in _KEY_SKIP):
            ca, cb = sorted(_CALL_RE.findall(pr[0])), sorted(_CALL_RE.findall(pr[1]))
            ok = bool(ca) and ca == cb and any(x.decode('ascii') in SAMELINE_CALLS.get(kind, ()) for x in ca)
    c['maps'][key] = ok
    return ok


_ROUTE_NUM_RE = re.compile(r'^([A-Za-z0-9_]+\.cs):\d+')


def _mask_route(v):   # (1851) 〈ファイル名.cs:行〉の行番号だけを伏せる（向き・区分・他の字はそのまま）
    return _ROUTE_NUM_RE.sub(r'\1:#', v)


def _cearn_arm_info(name):   # (1862) c255mk：腕の木のファイルの（行の字のリスト, 基準の行の写し先の集合）。読めない・写像が None（同じファイル）なら None（腕の行は伏せない）
    c = CEARN
    key = (name, 'arminfo')
    if key in c['maps']:
        return c['maps'][key]
    info = None
    m = _cearn_map(name)
    path = _cearn_path(name)
    if m and path:
        if c['arm_commit']:
            bb = _git_bytes(c['root'], ['show', f"{c['arm_commit']}:{path}"])
        else:
            fp = J(c['tree'], path)
            bb = open(fp, 'rb').read() if os.path.exists(fp) else None
        if bb is not None:
            info = ([x.rstrip(b'\r').strip() for x in bb.split(b'\n')], set(m.values()))
    c['maps'][key] = info
    return info


def _arm_maskable(v):   # (1862) c255mk：腕の経路の欄 v の行番号を伏せてよいか＝腕の木のその行が (a) どの基準の行の写し先でもない (b) ファイルの行数の内 (c) 空行・注だけの行でない。経路の形でない欄は伏せる数字が無い＝True
    mo = _ROUTE_RE.match(v)
    if not mo:
        return True
    info = _cearn_arm_info(mo.group(1))
    if info is None:
        return False
    lines, image = info
    ln = int(mo.group(2))
    if ln in image or not 1 <= ln <= len(lines) - (1 if lines and lines[-1] == b'' else 0):
        return False
    t = lines[ln - 1]
    return bool(t) and not t.startswith(b'//')


def route_masked_same(pa, pb, route_cols):   # (1855) c253cr：pa＝基準・pb＝腕。基準の経路の欄のうち _cearn_remap が「?」を付ける欄（写像があるのに写せない行）だけ行番号を伏せて行の多重集合を比べる。
    # 写像が None（同じファイル）の欄・写せた欄は伏せず、写した値と腕の値がバイトで一致を要す。経路の外の列・見出しもバイトで一致。写像が使えない（基準か測る木が未設定）時は False。
    # (1527) の守り＝基準の写せない欄と同じ字の腕の欄がある時は、_cearn_sameline が認める欄だけ許す（伏せた腕の欄がその字なら False）。
    if not CEARN['base'] or not CEARN['root'] or not (CEARN['tree'] or CEARN['arm_commit']):
        return False
    try:
        with open(pa, encoding='utf-8', newline='') as fa, open(pb, encoding='utf-8', newline='') as fb:
            ra, rb = csv.reader(fa, delimiter='\t'), csv.reader(fb, delimiter='\t')
            ha, hb = next(ra, None), next(rb, None)
            if not ha or ha != hb:
                return False
            rc = [i for i, c in enumerate(ha) if c in route_cols]
            if not rc:
                return False
            n = len(ha)
            masks = set()
            strict = set()   # 写せず、同じ字の腕の欄を許さない基準の欄
            cnt = Counter()
            for r in ra:
                if len(r) != n:
                    return False
                pm = []
                for i in rc:
                    v = r[i]
                    m2 = _cearn_remap(v)
                    if m2 == v + '?':
                        pm.append(i)
                        if not _cearn_sameline(v):
                            strict.add(v)
                        r[i] = _mask_route(v)
                    else:
                        r[i] = m2
                pt = tuple(pm)
                masks.add(pt)
                cnt[(pt, hashlib.blake2b('\t'.join(r).encode('utf-8'), digest_size=16).digest())] += 1
            if not any(masks):
                return False   # 伏せる欄が 1 つも無い＝この比べの出番ではない
            order = sorted(masks)
            for r in rb:
                if len(r) != n:
                    return False
                hit = False
                for pt in order:
                    q = list(r)
                    for i in pt:
                        if q[i] in strict or not _arm_maskable(q[i]):   # (1862) 腕の側は写し先でない・行数の内・コードの行だけ伏せる
                            break
                        q[i] = _mask_route(q[i])
                    else:
                        k = (pt, hashlib.blake2b('\t'.join(q).encode('utf-8'), digest_size=16).digest())
                        if cnt[k] > 0:
                            cnt[k] -= 1
                            hit = True
                            break
                if not hit:
                    return False
            return not any(cnt.values())
    except (OSError, UnicodeDecodeError, csv.Error):
        return False


def cearn_same_but_location(pa, pb, allow_grown=False, route_cols=CEARN_ROUTE_COLS):   # 経路の列の〈:行〉を写せば全行が一致するか（経路の外の列はバイトで一致が要る）。(一致か, 写して一致した欄の数, 腕で末尾に増えた列)
    # (852) allow_grown＝--grown-ok に cearn_s がある＝腕の見出しが基準の見出しを頭に含み末尾に列が増えた形も、基準の列（頭の n 列）を同じ規則で比べる（増えた列は比べない＝宣言の増減に数える）。
    #   列の追加と金を動かすファイルの行の移動が同じ木に入ると、旧の形は見出しの不一致で写像を走らせず〈宣言の無い違い〉にしていた（(848) c69eh §9 の道具の限界）。
    # (934) CEARN['known']＝cearn_s の宣言の列（--known-extra と KNOWN・parse_known の形 {列: None か (条件の列, 値)}・cmp_ins が入れる）。経路の外の列でも、宣言の列は値の違いを許す（cols_diff と同じ規則）。空か未設定＝今までと同じ（全ての列がバイトで一致）。呼び出しの引数にしないのは、試験が差し替える関数の形（c70gt）を保つため。
    #   宣言の列だけが違い経路が動かない表は、今までどおり False を返して cols_diff の道へ落とす（判定の文言と内訳の区分を変えない）。
    if not CEARN['base'] or not CEARN['root'] or not (CEARN['tree'] or CEARN['arm_commit']):
        return False, 0, []
    kmap = CEARN.get('known') or {}
    with open(pa, encoding='utf-8', newline='') as fa, open(pb, encoding='utf-8', newline='') as fb:   # (963) 行を並べて読む（cpop_s は 350MB 級＝2 本を list にしない）
        ra, rb = csv.reader(fa, delimiter='\t'), csv.reader(fb, delimiter='\t')
        gone = CEARN.get('gone') or ()   # (2375) --removed-cols の宣言の列＝基準の側から抜いてから写す（呼び出しの引数にしない理由は上の (934) と同じ）
        CEARN['stripped'] = []
        if gone:
            hb = next(rb, None)
            if hb is None:
                return False, 0, []
            rb = chain([hb], rb)
            ra = _strip_gone(ra, hb, gone)
        try:
            return _cearn_same_rows(ra, rb, allow_grown, route_cols, kmap)
        except _GoneNotEmpty:
            return False, 0, []


class _GoneNotEmpty(Exception):
    pass


_GONE_EMPTY = ('0', '-0', '', 'NaN', 'nan')   # (2375) 消えた列の基準の値がこれだけの時だけ抜いてよい（m2371/cearn_shift.py と同じ条件）


def _strip_gone(ra, hb, gone):   # (2375) 基準の行 ra から、宣言された列（gone）のうち腕の見出し hb に無い物だけを抜いて渡す。値が 0・空・NaN 以外なら _GoneNotEmpty。欄の数が見出しと違う行は抜かずに渡す（呼び先の欄数の確かめが落とす）
    ha = next(ra, None)
    if not ha:
        return
    idx = [i for i, c in enumerate(ha) if c in gone and c not in hb]
    CEARN['stripped'] = [ha[i] for i in idx]
    if not idx:
        yield ha
        yield from ra
        return
    s = set(idx)
    yield [c for i, c in enumerate(ha) if i not in s]
    for r in ra:
        if len(r) != len(ha):
            yield r
            continue
        if any(r[i] not in _GONE_EMPTY for i in idx):
            raise _GoneNotEmpty()
        yield [x for i, x in enumerate(r) if i not in s]


def _cearn_same_rows(ra, rb, allow_grown, route_cols, kmap):
    CEARN['sameline'] = 0   # (1527) 同じ字のまま許した〈同じ行の中の直し〉の欄の数（呼び手が札へ併記する）
    nsl = 0
    CEARN['actual'] = []   # (963) 宣言の列のうち実際に値が違った列（呼び出しの後に cmp_ins が札へ併記する）
    act = set()
    h0, hb = next(ra, None), next(rb, None)
    if not h0 or not hb:
        return False, 0, []
    h = h0
    n = len(h)
    if hb == h:
        extra = []
    elif allow_grown and len(hb) > n and hb[:n] == h:
        extra = hb[n:]
    else:
        return False, 0, []
    nb = len(hb)
    rc = [i for i, c in enumerate(h) if c in route_cols]
    if not rc:
        return False, 0, []
    moved = 0
    kdiff = False
    for xa, xb in zip_longest(ra, rb):
        if xa is None or xb is None:   # 行の数が違う
            return False, 0, []
        if len(xa) != n or len(xb) != nb:
            return False, 0, []
        for i in range(n):
            if i in rc:
                if xa[i] == xb[i]:
                    if _cearn_remap(xa[i]) != xa[i]:   # 同じ字でも基準の行が動いた（または消えた）行を指す＝別の呼び出しの行を指している
                        if not _cearn_sameline(xa[i]):   # (1527) c170zi：字が変わった行でも、同じ番号の行に同じ動かす呼びが同じ数だけ残る時だけ許す
                            return False, 0, []
                        nsl += 1
                    continue
                if _cearn_remap(xa[i]) != xb[i]:
                    return False, 0, []
                moved += 1
            elif xa[i] != xb[i]:
                flt = kmap.get(h[i], False)
                if flt is False:
                    return False, 0, []
                if flt is not None:   # 条件つきの宣言＝その行の条件の列の値が両側とも指定の値のときだけ許す（cols_diff と同じ）
                    fc, fv = flt
                    if fc not in h:
                        return False, 0, []
                    j = h.index(fc)
                    if xa[j] != fv or xb[j] != fv:
                        return False, 0, []
                kdiff = True
                act.add(h[i])
    if kdiff and moved == 0:
        return False, 0, []
    CEARN['sameline'] = nsl
    CEARN['actual'] = sorted(act)
    return True, moved, extra


def _gone_note():   # (2375) 直前の写しで基準の側から抜いた（宣言された消えた列・値が全て 0 か空か NaN）列があれば札に併記する（無ければ空）
    g = CEARN.get('stripped') or []
    return '（消えた列 ' + ','.join(g) + ' は全て 0 か空）' if g else ''


def _actual():   # (963) 直前の cearn_same_but_location で実際に違った宣言の列（無ければ空）。(1527) 同じ行の中の直しを許した欄があればその数も併記する（無ければ今までの札と同じ字）
    a = CEARN.get('actual') or []
    n = CEARN.get('sameline') or 0
    return ('（実際に違った列 ' + ','.join(a) + '）' if a else '') + (f'（同じ行の中の直しを許した {n} 欄）' if n else '')


def _decl(known, t):   # (949) 既知の揺れの札に、その表の宣言の列の名を併記する（宣言が無ければ空＝今までの札と同じ）
    return '（宣言の列 ' + ','.join(sorted(known[t])) + '）' if known.get(t) else ''


def sha1(p):
    h = hashlib.sha1()
    with open(p, 'rb') as f:
        for b in iter(lambda: f.read(1 << 22), b''):
            h.update(b)
    return h.hexdigest()


def pruned_ok(new, base, fa, have):
    """(1054) prune.py（PRUNE=1）が判定の後に消した表のうち、manifest の生の sha1・大きさが基準の同名の表と一致する物の名。manifest が無ければ空（今までと同じ）。"""
    mp = J(os.path.dirname(os.path.dirname(os.path.abspath(new))), 'prune_manifest.tsv')
    if not os.path.isfile(mp): return []
    ok = []
    for l in open(mp, encoding='utf-8'):
        x = l.rstrip('\n').split('\t')
        if l.startswith('#') or len(x) < 8 or not x[7].startswith('消す') or x[0] in have or x[0] not in fa: continue
        bp = J(base, x[0])
        if os.path.getsize(bp) == int(x[1]) and sha1(bp) == x[2]: ok.append(x[0])
    if ok: say(f'  刈り済みの表 {len(ok)} 本は manifest の生の sha1 と基準が一致（バイト一致に数える）')
    return ok


def _rw_abs(x, tree, root):   # (1303) 表@台本 の台本のパスを、測った木（無ければ根）の下の物へ
    t, s = x.split('@', 1) if '@' in x else (x, '')
    if s and not os.path.isabs(s) and not re.match(r'^[a-zA-Z]:', s):
        s = J(tree, s) if os.path.isfile(J(tree, s)) else J(root, s)
    return t + '@' + s


def run_rewritten(script, pa, pb):
    """(1303) 検算の台本を基準の生と腕の生で走らせる。返す物＝（rc, 台本の最初の出力の行）。台本が無い・起動できない＝rc 99。"""
    if not os.path.isfile(script): return 99, '台本が無い ' + script
    try:
        r = subprocess.run([sys.executable, '-X', 'utf8', '-I', script, pa, pb], capture_output=True, text=True, encoding='utf-8', timeout=900)
    except Exception as e:
        return 99, '起動できない ' + str(e)[:80]
    ls = [x for x in r.stdout.splitlines() if x.strip()]
    return r.returncode, (ls[0] if ls else '')


def cmp_ins(new, base, known, removed, added, grown, rows_grown=(), removed_cols=(), only=None, bypass=(), rewritten=(), seeds=None):
    say(f'[計器の表] 腕 {new}  対  基準 {base}' + (f'  ※段 1＝集合 {len(only)} 表だけ' if only is not None else ''))
    if not os.path.isdir(new):
        miss('計器の出力フォルダが無い'); return
    if not os.path.isdir(base):
        miss(f'基準の生が無い（{base}）＝計器の表は突き合わせられない'); return
    fa = sorted(x for x in os.listdir(base) if os.path.isfile(J(base, x)))
    fb = sorted(x for x in os.listdir(new) if os.path.isfile(J(new, x)))
    if seeds is not None:   # (1937) 新しい形：計器つきは種 6〜10＝基準の生（10 種）の同じ種のファイルだけと比べる・腕が別の種のファイルを出していたら不一致
        stray = [x for x in fb if seed_of(x) not in seeds]
        if stray: fail(f'計器の表：種 {sorted(seeds)} の外のファイルが {len(stray)} 本出ている（{stray[:3]}）')
        fa = [x for x in fa if seed_of(x) in seeds]; fb = [x for x in fb if seed_of(x) in seeds]
        if not fa: miss(f'基準の生に種 {sorted(seeds)} のファイルが 1 本も無い（空の比べで恒等にしない）')
        say(f'  種 {min(seeds)}〜{max(seeds)} だけ比べる（基準 {len(fa)} 本・腕 {len(fb)} 本）')
    if only is not None:   # (1061) 段 1：集合の中の表だけを比べる（基準の側も腕の側も）・集合の外のファイルは 0 本のはず（Open を通らない表 bypass を除く）
        outside = [x for x in fb if table_of(x) not in only and table_of(x) not in bypass]
        if outside: fail(f'段 1：選ばない表のファイルが {len(outside)} 本出ている（{outside[:3]}）')
        else: ok(f'段 1：選ばない表のファイルは 0 本（Open を通らない表 {len(bypass)} 種は除く）')
        fa = [x for x in fa if table_of(x) in only]; fb = [x for x in fb if table_of(x) in only]
        if not fa: miss('段 1：基準の生に集合の表が 1 本も無い（空の比べで恒等にしない）')
    PR = pruned_ok(new, base, fa, set(fb))   # (1054) 刈り済みの表（manifest の生の sha1 が基準の生と一致した物）は〈バイト一致〉に数える
    fb = sorted(fb + PR)
    sb, sa = set(fb), set(fa)

    def pair(f):
        pa, pb = J(base, f), J(new, f)
        if f in PR: return f, 'same'
        if os.path.getsize(pa) == os.path.getsize(pb) and sha(pa) == sha(pb):
            return f, 'same'
        return f, 'diff'
    both = [f for f in fa if f in sb]
    with ThreadPoolExecutor(8) as ex:
        res = list(ex.map(pair, both))
    same = sum(1 for _, s in res if s == 'same')
    diffs = [f for f, s in res if s == 'diff']
    missing = [f for f in fa if f not in sb]
    only = [f for f in fb if f not in sa]
    pref = lambda f, L: any(f.startswith(x) for x in L)
    CEARN['known'] = known.get('cearn_s', {})   # (934)
    bad_missing = [f for f in missing if not pref(f, removed)]
    bad_only = [f for f in only if not pref(f, added)]
    known_hit, grown_hit, real, rows_hit, cols_hit = [], [], [], [], []
    RW = dict(x.split('@', 1) for x in rewritten if '@' in x)   # (1303) 表の名前（arrears_s）→ 台本のパス
    rw_hit = []
    for f in diffs:
        if not f.endswith('.tsv'):
            real.append((f, ['NONTSV'])); continue
        t = table_of(f)
        if t in RW:   # (1303) --rewritten-tables：台本が 0 を返した時だけ基準と違ってよい（他の表・宣言の無い時は通らない）
            rc, msg = run_rewritten(RW[t], J(base, f), J(new, f))
            if rc == 0:
                rw_hit.append((f, msg)); continue
            real.append((f, [f'検算の台本が非 0（rc={rc}）：{msg}'])); continue
        if t == 'flow_s' and flow_same_but_location(J(base, f), J(new, f)):
            known_hit.append((f, ['呼び出し位置だけ' + _decl(known, 'flow_s')])); continue
        rcs = [x.split(':', 1)[1] for x in removed_cols if ':' in x and f.startswith(x.split(':', 1)[0])]
        if t == 'cearn_s':
            CEARN['gone'] = rcs   # (2375) 消した列の宣言と経路の写しを重ねる
            try:
                okc, nmv, ext = cearn_same_but_location(J(base, f), J(new, f), allow_grown=pref(f, grown))
            finally:
                CEARN['gone'] = ()
            if okc and not ext:
                known_hit.append((f, [f'経路の行番号だけ（写して一致 {nmv} 欄）' + _decl(known, 'cearn_s') + _gone_note() + _actual()])); continue
            if okc and ext:   # (852) 基準の列は経路を写して一致・末尾に増えた列は --grown-ok の宣言（宣言の増減と既知の揺れの両方に名乗る）
                grown_hit.append((f, ext)); known_hit.append((f, [f'経路の行番号だけ（写して一致 {nmv} 欄・列が増えた表）' + _decl(known, 'cearn_s') + _gone_note() + _actual()])); continue
            if route_masked_same(J(base, f), J(new, f), CEARN_ROUTE_COLS):   # (1851) 写せない行は行番号を伏せて比べる
                known_hit.append((f, ['既知の揺れ（行番号を伏せて一致）' + _decl(known, 'cearn_s')])); continue
        if t == 'cpop_s':   # (963) cpop_s も経路の行番号の移動を写す（宣言の列は known['cpop_s']・cearn_s の宣言とは別）
            CEARN['known'] = known.get('cpop_s', {})
            CEARN['gone'] = rcs   # (2375)
            try:
                okc, nmv, ext = cearn_same_but_location(J(base, f), J(new, f), allow_grown=pref(f, grown), route_cols=CPOP_ROUTE_COLS)
            finally:
                CEARN['known'] = known.get('cearn_s', {})
                CEARN['gone'] = ()
            if okc and not ext:
                known_hit.append((f, [f'経路の行番号だけ（写して一致 {nmv} 欄）' + _decl(known, 'cpop_s') + _gone_note() + _actual()])); continue
            if okc and ext:
                grown_hit.append((f, ext)); known_hit.append((f, [f'経路の行番号だけ（写して一致 {nmv} 欄・列が増えた表）' + _decl(known, 'cpop_s') + _gone_note() + _actual()])); continue
            if route_masked_same(J(base, f), J(new, f), CPOP_ROUTE_COLS):   # (1851)
                known_hit.append((f, ['既知の揺れ（行番号を伏せて一致）' + _decl(known, 'cpop_s')])); continue
        kn, d, extra = cols_diff(J(base, f), J(new, f), known.get(t, {}), rows_grown=pref(f, rows_grown), removed_cols=rcs)
        if J(base, f) in COLS_REMOVED and not d and not extra and not kn and not (pref(f, rows_grown) and ROWS_ADDED.get(J(base, f), 0) > 0):
            cols_hit.append((f, COLS_REMOVED[J(base, f)])); continue
        if pref(f, rows_grown) and not d and J(base, f) in ROWS_ADDED and ROWS_ADDED[J(base, f)] > 0:
            rows_hit.append((f, ROWS_ADDED[J(base, f)]))
            if not extra and not kn:
                continue
        if extra:
            if pref(f, grown):
                grown_hit.append((f, extra))
            else:
                real.append((f, ['列が増えた:' + ','.join(extra)]))
        if d:
            real.append((f, d))
        elif kn:
            known_hit.append((f, kn))
        elif not extra:
            real.append((f, ['BYTES_ONLY']))
    # 既知の揺れだけが違う表は known_hit、それ以外が real。増えた列で real に入った表は上で入れ済み
    # (853) 表示の内訳：共通の表を 1 つの区分にだけ数える（優先＝宣言の無い違い・列が増えた・行が増えた・列が消えた・既知の揺れ）。判定（bad_missing・bad_only・real）には触れない。
    gf, rf, cf, kf = ({f for f, _ in x} for x in (grown_hit, rows_hit, cols_hit, known_hit))
    realf = {f for f, _ in real}
    rwf = {f for f, _ in rw_hit}
    part = Counter('real' if f in realf else 'grown' if f in gf else 'rows' if f in rf else 'cols' if f in cf else 'known' if f in kf else 'rw' if f in rwf else 'other' for f in diffs)
    say(f'  基準 {len(fa)} 本・腕 {len(fb)} 本・バイト一致 {same} 本')
    if missing:
        say(f'  基準にあって腕に無い {len(missing)} 本（うち宣言 {len(missing) - len(bad_missing)}）')
    if only:
        say(f'  腕にだけある {len(only)} 本（うち宣言 {len(only) - len(bad_only)}）')
    if grown_hit:
        say(f'  列が増えた表（--grown-ok の宣言）{len(grown_hit)} 本：' + '・'.join(f'{f}+{len(e)}列' for f, e in grown_hit[:6]))
    if rows_hit:
        say(f'  行が増えた表（--rows-grown-ok の宣言・基準の行は順序つき部分列として全て残る）{len(rows_hit)} 本・増えた行 {sum(n for _, n in rows_hit)}：' + '・'.join(f'{table_of(f)}+{n}' for f, n in rows_hit[:6]))
    if rw_hit:   # (1303)
        say(f'  表の中身が宣言どおり変わった表（--rewritten-tables・検算の台本が 0）{len(rw_hit)} 本：' + '・'.join(f'{f}［{m}］' for f, m in rw_hit[:3]))
    if cols_hit:
        say(f'  列が消えた表（--removed-cols の宣言・残りの列は全行バイト一致）{len(cols_hit)} 本：' + '・'.join(sorted(set(table_of(f) + ':' + ','.join(c) for f, c in cols_hit))))
    if known_hit:
        by = {}
        for f, d in known_hit:
            if f in gf or f in rf or f in cf or f in realf:
                continue   # (853) 列が増えた表・行が増えた表・列が消えた表として数え済み（二重に数えない）／(860) 宣言の無い違いの表（real）も数え済み（part は real を先に数える）
            by.setdefault(table_of(f) + ':' + ','.join(d), []).append(f)
        say(f'  既知の揺れの列だけが違う表 {part["known"]} 本：' + '・'.join(f'{k}×{len(v)}' for k, v in sorted(by.items())))
    if bad_missing:
        fail(f'計器の表：基準にあって腕に無い {len(bad_missing)} 本 {bad_missing[:5]}')
    if bad_only:
        fail(f'計器の表：腕にだけある {len(bad_only)} 本 {bad_only[:5]}')
    if real:
        fail(f'計器の表：宣言の無い違い {len(real)} 本')
        for f, d in real[:10]:
            say(f'      {f}	{d[:6]}')
    if not (bad_missing or bad_only or real):
        ok(f'計器の表は恒等（バイト一致 {same}・既知の揺れ {part["known"]}・宣言された増減 {len(missing) - len(bad_missing) + len(only) - len(bad_only) + part["grown"] + part["rows"] + part["cols"]}）' + (f'・検算の台本で通った表 {part["rw"]}' if part['rw'] else ''))
    # (853) 内訳の和＝共通の表の数（表示だけ・合わなければ注意の行を出す）
    tot = same + sum(part.values())
    say(f'  内訳：共通の表 {len(both)} 本＝バイト一致 {same}＋既知の揺れ {part["known"]}＋列が増えた {part["grown"]}＋行が増えた {part["rows"]}＋列が消えた {part["cols"]}＋検算の台本で通った表 {part["rw"]}＋宣言の無い違い {part["real"]}＋その他 {part["other"]}（和 {tot}）・1 表は優先順〔宣言の無い違い→列が増えた→行が増えた→列が消えた→既知の揺れ→検算の台本〕の最初の区分にだけ数える'
        + ('' if tot == len(both) else '　※和が合わない'))


# ---------- 4 注視の表（タグの行以外） ----------
def mon_lines(p):
    return [l for l in open(p, 'rb').read().split(b'\n')
            if not (l.startswith(b'MONHEAD') and '読み手 an_mon.py'.encode('utf-8') in l)]


def cmp_mon(new, base):
    say(f'[注視の表] {os.path.basename(new)} 対 {os.path.basename(base)}（タグの行を除く）')
    if not os.path.exists(new):
        miss('注視の表が無い'); return
    if not os.path.exists(base):
        miss(f'基準の注視の表が無い {base}'); return
    a, b = mon_lines(new), mon_lines(base)
    diff = [(i, x, y) for i, (x, y) in enumerate(zip(a, b)) if x != y]
    if not diff and len(a) == len(b):
        ok(f'タグの行以外が一致（{len(a)} 行）'); return
    fail(f'注視の表：行数 {len(a)} 対 {len(b)}・違う行 {len(diff)}')
    for i, x, y in diff[:5]:
        say(f'      {i + 1}: 新 {x.decode("utf-8", "replace")[:140]}\n         基 {y.decode("utf-8", "replace")[:140]}')


# ---------- 5 テストの数 ----------
def count_listed(p):   # --list-tests の出力の、テスト名の行（先頭が空白 4 つ）の数
    if not os.path.exists(p):
        return -1
    return sum(1 for l in open(p, encoding='utf-8', errors='replace') if re.match(r'^ {4}\S', l))


def cmp_tests(W, cfg, delta):
    say('[テストの数] --list-tests')
    nf, fu = count_listed(J(W, 'tests_list_nonfull.txt')), count_listed(J(W, 'tests_list_full.txt'))
    bn, bf = int(cfg['TESTS_NONFULL']), int(cfg['TESTS_FULL'])
    if nf <= 0 or fu < 0:
        miss('テストの数の出力が無いか読めない'); return
    if nf == bn + delta and fu == bf:
        ok(f'Category!=FullLength {nf}（基準 {bn}' + (f'{delta:+d} を宣言' if delta else '') + f'）・FullLength {fu}（基準 {bf}）')
    else:
        fail(f'テストの数：Category!=FullLength {nf}（基準 {bn}・宣言 {delta:+d}）・FullLength {fu}（基準 {bf}）')
    # (1426) 2 本に分けた形（重い組 H と残り R）の --list-tests：H と R の名は重ならず、和が Tests の Category!=FullLength と一致する（出力が無い木＝分けない形の古い run は読み飛ばす）
    # (spd1201) 名は H と R の 2 つに限らない（filters.sh の SPLIT_NAMES＝既定 H1 H2 I1 I2 T1 T2 R）＝T 以外の tests_list_split_*.txt を全て部分として読む
    #   重なり＝2 つ以上の部分に出る名（1 つの部分の中の同じ名は数えない＝旧の set の交わりと同じ考え）。和＝部分の行の数の和が T の行の数と一致。
    names = {}
    for pth in sorted(glob.glob(J(W, 'tests_list_split_*.txt'))):
        k = os.path.basename(pth)[len('tests_list_split_'):-len('.txt')]
        names[k] = [l.strip() for l in open(pth, encoding='utf-8', errors='replace') if re.match(r'^ {4}\S', l)]
    parts = {k: v for k, v in names.items() if k != 'T'}
    if 'T' in names and len(parts) >= 2:
        t_ = names['T']
        where = Counter(n for v in parts.values() for n in set(v))
        both = sum(1 for c in where.values() if c > 1)
        total = sum(len(v) for v in parts.values())
        empty = sorted(k for k, v in parts.items() if not v)
        desc = '＋'.join(f'{k} {len(v)}' for k, v in sorted(parts.items()))
        if not empty and both == 0 and total == len(t_):
            ok(f'分けた形：{desc}＝{total}（Tests の Category!=FullLength {len(t_)}・重なり 0）')
        else:
            fail(f'分けた形：{desc}＝{total}≠{len(t_)} か空の組 {empty} か重なり {both}＝filters.sh の split_filter を確かめる（scripts/instruments/suite/filters.sh）')


# ---------- 6 savetest と leakhunt ----------
def cmp_saveleak(W):
    say('[savetest と leakhunt]')
    s, l = J(W, 'savetest.txt'), J(W, 'leakhunt.txt')
    if not (os.path.exists(s) and os.path.exists(l)):
        miss('savetest か leakhunt の出力が無い'); return
    ts, tl = open(s, encoding='utf-8', errors='replace').read(), open(l, encoding='utf-8', errors='replace').read()
    # (1380) 最終行が 'savetest OK' で始まる時だけ OK（途中の行に OK が混ざっても通さない）。'値の違い' が 0 でない行があれば不一致。
    tl_lines = [x for x in ts.splitlines() if x.strip()]
    last = tl_lines[-1] if tl_lines else ''
    bad_vals = [x for x in tl_lines if '値の違い' in x and not re.search(r'値の違い 0・', x)]
    if last.startswith('savetest OK') and not bad_vals:
        ok('savetest OK')
    else:
        fail('savetest 不一致（最終行が savetest OK で始まらないか、値の違いが 0 でない）：' + last[:60])
    if '保存則違反なし' in tl and '人口 0四半期' in tl and '基礎貨幣 0四半期' in tl:
        ok('leakhunt 完走・保存則違反なし・世界の台帳の説明できない増減 0')
    else:
        fail('leakhunt が保存則違反なしで終わっていない')


# (2275) B64 --ng の口（run_ng）は消した：決め打ちの out_ib_10/ins が今の腕の名（ib_5_s6）と合わず必ず〈未了〉になり、10 種の基準と 5 種の腕は比べられない。NG の比べは合流が ng.sh で見る。


def sh_out(args, cwd=None):
    try:
        return subprocess.run(args, capture_output=True, text=True, encoding='utf-8', errors='replace', cwd=cwd).stdout.strip()
    except Exception:
        return '?'


def first_line(p, key):
    try:
        for l in open(p, encoding='utf-8'):
            if l.startswith(key):
                return l.strip()
    except OSError:
        pass
    return '（無い）'


def norm(p):   # MSYS の /d/… も Windows の D:\… も D:/… に揃える
    p = p.replace(chr(92), '/')
    return (p[1].upper() + ':/' + p[3:]) if re.match(r'^/[a-zA-Z]/', p) else p


STAGE = 2   # (1061) 判定の段（main が marks/stage.txt から決める）


def main():
    a = parse_args(sys.argv[1:])
    root = norm(a['root'])
    cfgp = a['cfg'] or J(root, 'scripts', 'instruments', 'ident', 'ident.cfg')
    cfg = load_cfg(cfgp)
    W = norm(a['work'] or f'/d/PoB_work/ident_{a["label"]}')
    arms_p = J(W, 'marks', 'arms.txt')
    arms = open(arms_p, encoding='utf-8').read().split() if os.path.exists(arms_p) else ['a', 'b', 't']
    known = parse_known(cfg.get('KNOWN', '').split(',') + a['known_extra'])
    base = lambda k: cfg[k] if os.path.isabs(cfg[k]) or re.match(r'^[a-zA-Z]:', cfg[k]) else J(root, cfg[k])
    say(f'=== 恒等の判定（測った種で一致） {a["label"]}（{datetime.datetime.now():%F %T}）===')
    tree = norm(a['tree'] or root)
    CEARN.update(root=root, base=cfg.get('BASE_COMMIT') or None, tree=tree)   # (835) cearn_s の経路の列の規則（BASE_COMMIT が無ければ使わない）
    say(f'測った木：{tree}（HEAD {sh_out(["git", "-C", tree, "rev-parse", "--short", "HEAD"])}・未コミット {len(sh_out(["git", "-C", tree, "status", "--porcelain"]).splitlines())} 本）')
    say(f'基準の設定：{cfgp}')
    say('宣言：' + (' '.join(f'{k}={v}' for k, v in a.items() if k in ('removed', 'added', 'grown', 'rows_grown', 'removed_cols', 'known_extra', 'cost_allow', 'cost_unit_allow', 'rewritten', 'report_rows_ok') and v) + (f' tests_delta={a["tests_delta"]}' if a['tests_delta'] else '') or 'なし'))
    for ar in ('a', 'b', 't', 's'):
        if ar in arms:
            dp = J(W, 'marks', ar + '.done')
            mk = open(dp, encoding='utf-8').read().strip() if os.path.exists(dp) else ''
            say(f'腕 {ar}：{mk or "印なし（走っていないか途中）"}')
            if not mk:
                miss(f'腕 {ar} の完了の印が無い（走っていないか途中）')
            elif not re.match(r'^rc=(0|1|2) ' if ar in ('a', 'b') else r'^rc=0 ', mk):
                # (867) 注だけの直し（判定の規則と上の受け入れの正規表現は変えない）。batch.sh の終了コード（(860) 以後）：0＝成績表が出て最後の行に〈判定:〉がある（ハーネス不合格でも 0）・2＝INS=1 で計器の国が空・3＝腕が満杯で走っていない（ARMFULL）・4＝BATCHFAIL（ビルドの失敗か成績表が無い／途中で切れた）。
                # 受け入れの 1 は旧の木（(860) の前の batch.sh はハーネス不合格を 1 で返した）の基準を読む場合と、ident.sh の prep の失敗（&& で run まで行かず印に rc が書かれない）のための物。prep の失敗は出力の欠けで下の突き合わせの未了に落ちる。3 と 4 は受け入れない。
                # (880) 注だけの追記（判定の行・正規表現・メッセージの文字列は 1 字も変えない）：受け入れの 2（INS=1 で計器の国が空）を印の段で落とさないのは、その走りは計器の表が出ず、下の計器の表の突き合わせ（基準にある表が腕に無い）で不一致に落ちるから。受け入れの組 0|1|2 は今の batch.sh の終了コード 0・2・3・4 のうち 0 と 2 を受け 3 と 4 を受けない（1 は上の旧の木の場合だけ）。
                miss(f'腕 {ar} の終了コードが測れた走りの物でない（{mk}）＝腕が満杯の 3・ビルドや measure.sh の失敗')
    abp = J(W, 'marks', 'armb.txt')   # (1937) 腕 b の形（ident.sh が書く＝種の数・起点・出力名）。無ければ今までの 10 種
    BN, BS, BTAG = (open(abp, encoding='utf-8').read().split() if os.path.exists(abp) else ['10', '1', 'ib_10'])
    SUBSEEDS = set(range(int(BS), int(BS) + int(BN))) if (BS, BN) != ('1', '10') else None   # 種を減らした形（新しい形）か
    pa, pb = J(W, 'b5_ia_5.txt'), J(W, f'b{BN}_{BTAG}.txt')
    global STAGE
    stp = J(W, 'marks', 'stage.txt')   # (1061) ident.sh start が stage.py で決めた段（無ければ段 2＝全表）
    STAGE = 1 if os.path.exists(stp) and open(stp, encoding='utf-8').read().splitlines()[0].strip() == '段=1' else 2
    if STAGE == 1 and not cfg.get('SMALL'): miss('段 1 の集合 SMALL が cfg に無い')
    say(f'判定の段：段 {STAGE}（' + ('素の 5 種の全行＋.cost の件数の行＋計器つき 10 種の小さい表の集合 ' + str(len([x for x in cfg.get("SMALL", "").split(",") if x])) + ' 表' if STAGE == 1 else '全表') + '）')
    # 測った木と出力の SOURCE-HASH を突き合わせる（ident.sh start が測る木から数えた値＝measure.sh の src_manifest と同じ数え方）
    thp = J(W, 'marks', 'tree_hash.txt')
    th = open(thp, encoding='utf-8').read().strip() if os.path.exists(thp) else ''
    if not th:
        miss('測る木の SOURCE-HASH の印（marks/tree_hash.txt）が無い')
    for ar, p in (('a', pa), ('b', pb)):
        if ar in arms:
            h = first_line(p + '.manifest', 'SOURCE-HASH').replace('SOURCE-HASH:', '').strip()
            if th and h != th:
                miss(f'腕 {ar} のマニフェストの SOURCE-HASH {h} が測る木の {th} と違う＝この木を測った出力ではない')
    say(f'測る木の SOURCE-HASH：{th or "（無い）"}')
    say()
    if 'a' in arms:
        say('SOURCE-HASH（素の 5 種）' + first_line(pa + '.manifest', 'SOURCE-HASH'))
        cmp_report('素の 5 種', pa, base('B5'), a['report_rows_ok'])
        cmp_cost('素の 5 種の .cost', pa + '.cost', base('B5') + '.cost', a['cost_allow'], a['cost_unit_allow'])
    if STAGE == 2 and 'b' not in arms:   # (1434) 腕 b が無い＝計器の表を見ていない（--no-ins の走りが〈恒等〉と出さない）
        miss('段 2 で腕 b〔計器つき 10 種〕の出力が無い＝計器の表を見ていない')
    if 'b' in arms:
        say(f'SOURCE-HASH（計器つき {BN} 種・種 {BS}〜{int(BS) + int(BN) - 1}）' + first_line(pb + '.manifest', 'SOURCE-HASH'))
        if SUBSEEDS is None:
            cmp_report('計器つき 10 種', pb, base('B10INS'), a['report_rows_ok'])
            cmp_cost('計器つき 10 種の .cost', pb + '.cost', base('B10INS') + '.cost', a['cost_allow'], a['cost_unit_allow'])
        else:
            _nm = ref_table_names(root, cfg.get('BASE_COMMIT'), tree)
            cmp_report_sub(f'計器つき {BN} 種', pb, pa, base('B10INS'), a['report_rows_ok'], matched=count_matched(cfg['INSRAW'], SUBSEEDS, _nm))
            cmp_cost_sub(f'計器つき {BN} 種の .cost', pb + '.cost', base('B10INS') + '.cost', SUBSEEDS, a['cost_allow'])
        cmp_ins(J(W, f'out_{BTAG}', 'ins'), cfg['INSRAW'], known, a['removed'], a['added'], a['grown'], a['rows_grown'], a['removed_cols'],
                only=set(x for x in cfg.get('SMALL', '').split(',') if x) if STAGE == 1 else None, bypass=tuple(x for x in cfg.get('BYPASS', '').split(',') if x),
                rewritten=tuple(_rw_abs(x, tree, root) for x in a['rewritten']), seeds=SUBSEEDS)
        if SUBSEEDS is None: cmp_mon(J(W, f'mon_{BTAG}.txt'), base('MON'))
        else: say('[注視の表] 種を減らした形では比べない（基準の注視の表は 10 種から作る物＝計器の表が種 6〜10 でバイト一致なら読み手の入力は同じ）')
    if 't' in arms:
        cmp_tests(W, cfg, a['tests_delta'])
    if 's' in arms or a['saveleak']:
        cmp_saveleak(W)
    say()
    verdict = '不一致' if FAILS else ('未了' if MISSING else '恒等')
    if FAILS:
        say(f'不一致の理由 {len(FAILS)} 件：')
        for f in FAILS:
            say('  - ' + f)
    if MISSING:
        say(f'未了 {len(MISSING)} 件：')
        for m in MISSING:
            say('  - ' + m)
    if STAGE == 1:
        say('段 1 は集合の外の計器の表を見ていない' + ('＝不一致は --stage2 を付けて全表の段 2 を回して読む' if verdict != '恒等' else ''))
    say('試験の腕は件数だけ（--list-tests）＝赤の有無は見ていない・赤の有無は ㉘ とフルスイートで見る（(1206)）')
    say(f'判定: {verdict}' + ('（段 1）' if STAGE == 1 else ''))
    if a['save']:
        d, mdir = a['save'], J(root, 'measurements')
        lab = a['label']
        for src, dst in ((pa, f'b5_{d}_{lab}'), (pb, f'b{BN}_{d}_{lab}_ins' + ('' if SUBSEEDS is None else f'_s{BS}'))):
            for suf in ('', '.manifest', '.cost'):
                if os.path.exists(src + suf):
                    shutil.copyfile(src + suf, J(mdir, dst + suf))
        mp = J(W, f'mon_{BTAG}.txt')
        if os.path.exists(mp):
            shutil.copyfile(mp, J(mdir, f'mon_{d}_{lab}.txt'))
        with open(J(mdir, f'ident_{d}_{lab}.txt'), 'wb') as o:
            o.write(('\n'.join(OUT) + '\n').encode('utf-8'))
        print(f'成績表・マニフェスト・.cost・注視の表・この報告を {mdir} に残した（{d}_{lab}）')
    sys.exit({'恒等': 0, '不一致': 1, '未了': 2}[verdict])


if __name__ == "__main__":
    main()
