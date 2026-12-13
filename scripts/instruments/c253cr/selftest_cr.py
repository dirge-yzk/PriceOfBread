# (1851) c252cr：ident_check の〈改行だけの札〉と〈経路の行番号を伏せて比べる〉形の自己試験。盤面は台本の中で作る。
# 使い方：python -I -X utf8 selftest_cr.py [成績表の写しの元]（既定＝measurements/b10_20261213_m1848_ins）
# 突然変異は環境変数 MUT=1（\r を除かない）・2（値の列も伏せる）・3（ファイル名も伏せる）で入れる＝期待どおり赤になる試験を見る。
import sys, os, tempfile, io, contextlib
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.environ.get('IDENT_DIR') or os.path.join(HERE, '..', 'ident'))
import ident_check as ic
MUT = os.environ.get('MUT', '')   # 突然変異の木は mut_run.py が作る（IDENT_DIR で差し替え）
SRC = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, '..', '..', '..', 'measurements', 'b10_20261213_m1848_ins')
D = tempfile.mkdtemp(prefix='c252cr_')
R = []


def put(name, data):
    p = os.path.join(D, name)
    open(p, 'wb').write(data)
    return p


def run(f):
    n0 = len(ic.FAILS); o0 = len(ic.OUT)
    with contextlib.redirect_stdout(io.StringIO()):
        f()
    return len(ic.FAILS) - n0, ic.OUT[o0:]


def check(name, cond):
    R.append((name, cond)); print(('通 ' if cond else '赤 ') + name)


base = open(SRC, 'rb').read().replace(b'\r\n', b'\n')
bp = put('base.txt', base)
# S1 CRLF の写し
crlf = put('crlf.txt', base.replace(b'\n', b'\r\n'))
nf, out = run(lambda: ic.cmp_report('S1', crlf, bp))
check('S1 改行だけは ok・fail 0', nf == 0 and any('改行だけの不一致' in x for x in out) and not any('全行バイト一致' in x for x in out))
# S1b 本文が同じで LF どうしは旧の札
nf, out = run(lambda: ic.cmp_report('S1b', bp, bp))
check('S1b LF どうしは旧の札', nf == 0 and any('全行バイト一致' in x for x in out))
# S2 数字を 1 つ変える（LF と CRLF の両方）
lines = base.split(b'\n')
k = next(i for i, l in enumerate(lines) if any(48 <= c <= 57 for c in l) and not l.startswith(ic.SKIP_PREFIX))
l = bytearray(lines[k]); j = next(i for i, c in enumerate(l) if 48 <= c <= 57); l[j] = 48 + (l[j] - 47) % 10; lines2 = list(lines); lines2[k] = bytes(l)
ch = b'\n'.join(lines2)
for nm, data in (('S2lf', ch), ('S2crlf', ch.replace(b'\n', b'\r\n'))):
    p = put(nm + '.txt', data)
    nf, out = run(lambda: ic.cmp_report(nm, p, bp))
    check(nm + ' 数字 1 つの違いは fail', nf == 1 and not any('改行だけ' in x for x in out))
# 行数が違う CRLF は fail
p = put('short.txt', base.replace(b'\n', b'\r\n')[:-5])
nf, out = run(lambda: ic.cmp_report('S2s', p, bp))
check('S2s 切れた写しは fail', nf == 1)

# S3〜S8 計器の表（写像は使い捨ての git の木で実際に作る＝Foo.cs は 5 行目を書き換え頭に 3 行足した・Bar.cs は同じ・Baz.cs は 5 行目だけ書き換え）
import subprocess, shutil, stat
NLc = chr(10)
G = os.path.join(D, 'g').replace(chr(92), '/')
def gi(*a): subprocess.run(['git', '-C', G] + list(a), check=True, capture_output=True)
def wr(p, text):
    os.makedirs(os.path.dirname(p), exist_ok=True); open(p, 'wb').write(text.encode('utf-8'))
os.makedirs(G); gi('init', '-q'); gi('config', 'user.email', 'x@x'); gi('config', 'user.name', 'x')
bl = [f'// base {i}' for i in range(1, 13)]; bl[4] = 'double a = Move(x);'; bl[8] = 'double b = Take(y);'
bz = list(bl); bz[4] = 'TakeGold(a); foo();'
for fn, ln in (('Foo.cs', bl), ('Bar.cs', bl), ('Baz.cs', bz)):
    wr(G + '/PriceOfBread.SimCore/' + fn, NLc.join(ln) + NLc)
gi('add', '.'); gi('commit', '-q', '-m', 'base')
BASE = subprocess.run(['git', '-C', G, 'rev-parse', 'HEAD'], capture_output=True, text=True).stdout.strip()
TREE = os.path.join(D, 't').replace(chr(92), '/')
fl = list(bl); fl[4] = 'double a2 = Other(x);'
wr(TREE + '/PriceOfBread.SimCore/Foo.cs', NLc.join(['// h1', '// h2', '// h3'] + fl) + NLc)
wr(TREE + '/PriceOfBread.SimCore/Bar.cs', NLc.join(bl) + NLc)
zl = list(bz); zl[4] = 'TakeGold(a);'
wr(TREE + '/PriceOfBread.SimCore/Baz.cs', NLc.join(zl) + NLc)
HDc = ['quarter', 'nation', 'outTop1Route', 'inTop1Route', 'outTop1PerQuarter', 'other']
def mk(t, a='Foo.cs:5:give:P', b='Foo.cs:9:take:P', c='Bar.cs:3:give:P', v='10'):   # a＝写せない欄・b＝写せる欄・c＝写像 None（同じファイル）の欄。cearn_s は 2 行・cpop_s は経路の列が 1 つなので 3 行
    if t == 'cpop_s':
        return [['0', 'X', a, 'z', v, '1.5'], ['1', 'Y', b, 'z', '11', '2.5'], ['2', 'Z', c, 'z', '12', '3.5']]
    return [['0', 'X', a, b, v, '1.5'], ['1', 'Y', c, 'Bar.cs:4:take:P', '11', '2.5']]
def tabc(hd, rows): return ('\n'.join('\t'.join(r) for r in [hd] + rows) + '\n').encode('utf-8')
known = {}
cnt = [0]
def cmp_tables(tname, base_rows, new_rows, configured=True, hd=None):
    cnt[0] += 1
    nd, bd = os.path.join(D, f'n{cnt[0]}'), os.path.join(D, f'b{cnt[0]}')
    os.makedirs(nd); os.makedirs(bd)
    h = hd or HDc
    open(os.path.join(bd, tname + '1.tsv'), 'wb').write(tabc(h, base_rows))
    open(os.path.join(nd, tname + '1.tsv'), 'wb').write(tabc(h, new_rows))
    if configured:
        ic.CEARN.update({'base': BASE, 'root': G, 'tree': TREE, 'arm_commit': None, 'maps': {}, 'paths': None})
    else:
        ic.CEARN.update({'base': None, 'root': G, 'tree': None, 'arm_commit': None, 'maps': {}, 'paths': None})   # 基準が無い＝写像が使えない
    ic.COLS_REMOVED.clear() if hasattr(ic, 'COLS_REMOVED') else None
    return run(lambda: ic.cmp_ins(nd, bd, known, [], [], []))
def real(nf, out): return nf >= 1 and any('宣言の無い違い' in x for x in out)
ARM = dict(a='Foo.cs:8:give:P', b='Foo.cs:12:take:P')   # 腕：Foo.cs は頭に 3 行・5 行目は書き換え＝基準の 5 は写せず 9→12
for t in ('cearn_s', 'cpop_s'):
    HDt = list(HDc)
    if t == 'cpop_s':
        HDt = ['quarter', 'nation', 'outOtherTop1Route', 'x', 'outTop1PerQuarter', 'other']
    def cmpm(base_kw, arm_kw, **kw):
        return cmp_tables(t, mk(t, **base_kw), mk(t, **arm_kw), hd=HDt, **kw)
    nf, out = cmpm({}, ARM)
    check(f'S3 {t} 写せない行は行番号を伏せて一致＝既知の揺れ', nf == 0 and any('既知の揺れ' in x and t in x for x in out))
    nf, out = cmpm({}, dict(ARM, v='99'))
    check(f'S4 {t} 値の列の違いは宣言の無い違い', real(nf, out))
    nf, out = cmpm({}, dict(ARM, a='Other.cs:8:give:P'))
    check(f'S4 {t} ファイル名の違いは宣言の無い違い', real(nf, out))
    nf, out = cmpm({}, dict(ARM, a='Baz.cs:5:give:P'))   # (1866) c256sc：基準にも腕の木にもある別のファイル・写し先でない書き換えたコードの行＝ファイル名だけが違う（mu6 を赤にする）
    check(f'S4 {t} 別のファイルの写し先でない行は宣言の無い違い', real(nf, out))
    nf, out = cmpm({}, dict(ARM, a='Foo.cs:8:take:P'))
    check(f'S4 {t} 向きの違いは宣言の無い違い', real(nf, out))
    nf, out = cmp_tables(t, mk(t), mk(t, **ARM)[:1], hd=HDt)
    check(f'S4 {t} 行の欠けは宣言の無い違い', real(nf, out))
    nf, out = cmpm({}, dict(ARM, c='Bar.cs:6:give:P'))
    check(f'S5 {t} 写像 None の欄（同じファイル）のずれは不一致', real(nf, out))
    nf, out = cmpm({}, dict(ARM, b='Foo.cs:13:take:P'))
    check(f'S6 {t} 写せた欄の値の違いは不一致', real(nf, out))
    nf, out = cmpm({}, ARM, configured=False)
    check(f'S7 {t} 写像が使えない時は伏せない', real(nf, out))
    nf, out = cmpm(dict(a='Baz.cs:5:settle:P', b='Foo.cs:5:give:P'), dict(a='Baz.cs:5:settle:P', b='Foo.cs:8:give:P'))
    check(f'S8 {t} 同じ字の写せない欄（sameline 不可）は不一致', real(nf, out))
    nf, out = cmpm(dict(a='Baz.cs:5:take:P', b='Foo.cs:5:give:P'), dict(a='Baz.cs:5:take:P', b='Foo.cs:8:give:P'))
    check(f'S8b {t} 同じ字の写せない欄（sameline 可）は既知の揺れ', nf == 0 and any('既知の揺れ' in x for x in out))
    # (1862) c255mk S9：腕の欄の行は、基準の行の写し先でなく・行数の内で・コードの行の時だけ伏せる（腕の Foo.cs＝頭に注 3 行・基準 1〜4 行は 1〜4・6〜12 行は 9〜15＝写し先でないのは 5〜8 行＝5〜7 は注・8 は書き換えたコード・全部で 15 行）
    for lab, av, want in (('P1 写せた別の行（基準の 9 行の写し先）', 'Foo.cs:12:give:P', 'real'), ('P1b 写せた別の行（基準の 7 行の写し先）', 'Foo.cs:10:give:P', 'real'),
                          ('P2 注の行（写し先でない 6 行）', 'Foo.cs:6:give:P', 'real'), ('P3 行数の外', 'Foo.cs:40:give:P', 'real'), ('P3b 0 行', 'Foo.cs:0:give:P', 'real'),
                          ('P4 本当の写し先でない書き換えた行', 'Foo.cs:8:give:P', 'same')):
        nf, out = cmpm({}, dict(ARM, a=av))
        ok = real(nf, out) if want == 'real' else (nf == 0 and any('既知の揺れ' in x and t in x for x in out))
        check(f'S9 {t} {lab}は' + ('不一致' if want == 'real' else '既知の揺れ'), ok)
bad = [n for n, c in R if not c]
print(f'試験 {len(R)} 本・赤 {len(bad)}（MUT={MUT or "なし"}）')
sys.exit(1 if bad else 0)
