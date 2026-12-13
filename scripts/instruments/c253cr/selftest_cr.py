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

# S3・S4 計器の表
HD = ['quarter', 'nation', 'outTop1Route', 'outTop1PerQuarter', 'inTop1Route', 'savings']
def tab(rows): return ('\n'.join('\t'.join(r) for r in [HD] + rows) + '\n').encode('utf-8')
A = [['0', 'X', 'MultiNationSim.cs:1242:give:settle', '10', 'Bank.cs:50:take:market', '5'],
     ['1', 'Y', 'MultiNationSim.cs:1242:give:settle', '11', 'Bank.cs:50:take:market', '6'],
     ['2', 'Z', 'Bank.cs:77:take:market', '12', '-', '7']]
B = [r[:] for r in A]; B[0][2] = 'MultiNationSim.cs:1224:give:settle'; B[1][2] = 'MultiNationSim.cs:1224:give:settle'; B = [B[1], B[0], B[2]]  # 行の順も入れ替える（多重集合）
Cval = [r[:] for r in B]; Cval[0][3] = '99'
Cfile = [r[:] for r in B]; Cfile[0][2] = 'Other.cs:1224:give:settle'
Cdir = [r[:] for r in B]; Cdir[0][2] = 'MultiNationSim.cs:1224:take:settle'
Cfew = B[:2]
known = {}
def cmp_tables(tname, new_rows, hd=None):
    nd, bd = os.path.join(D, 'new_' + tname + str(id(new_rows))), os.path.join(D, 'base_' + tname + str(id(new_rows)))
    os.makedirs(nd); os.makedirs(bd)
    open(os.path.join(bd, tname + '1.tsv'), 'wb').write(tab(A))
    open(os.path.join(nd, tname + '1.tsv'), 'wb').write(tab(new_rows))
    ic.CEARN.update({'base': None, 'root': None, 'tree': None, 'arm_commit': None, 'maps': {}})   # 写せない状態（写像は使えない）
    ic.COLS_REMOVED.clear() if hasattr(ic, 'COLS_REMOVED') else None
    return run(lambda: ic.cmp_ins(nd, bd, known, [], [], []))
for t in ('cearn_s', 'cpop_s'):
    if t == 'cpop_s':
        HD[:] = ['quarter', 'nation', 'outOtherTop1Route', 'outTop1PerQuarter', 'x', 'savings']
    nf, out = cmp_tables(t, B)
    check(f'S3 {t} 行番号だけの違いは既知の揺れ', nf == 0 and any('既知の揺れ' in x and t in x for x in out))
    for nm, rows in (('値の列', Cval), ('ファイル名', Cfile), ('向き', Cdir), ('行の欠け', Cfew)):
        nf, out = cmp_tables(t, rows)
        check(f'S4 {t} {nm}の違いは宣言の無い違い', nf >= 1 and any('宣言の無い違い' in x for x in out))
bad = [n for n, c in R if not c]
print(f'試験 {len(R)} 本・赤 {len(bad)}（MUT={MUT or "なし"}）')
sys.exit(1 if bad else 0)
